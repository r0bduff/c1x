# ST-01: Power tool wall inputs, generator and golden cases

| Field | Value |
|---|---|
| Epic | EP-Power-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Depends on | Gate PW-G1; EP-Plan-Engine CR-21, CR-22, CR-23 (0.5); EP-Plan-Engine CR-29, CR-30, CR-32, EP-Builds-and-Guide ST-06 (0.6) |
| Design refs | [decisions.md](decisions.md) PW-D1 to PW-D25; [golden-cases.json](golden-cases.json); concept model `power-wall.js` (copied to `prototypes/power-wall-model/` when this epic is filed) |

## Intent
To put the power tool and battery wall on the engine with its inputs, checks and every part, so the user can size a wall rack to their drills, batteries and studs and see exactly what they will cut, because the model, cut list, shopping list and build guide all come from this one result.

## Definition of done
This story is complete when configuring any valid power tool wall returns every part with its letter, size, position, cuts and explode offset, plus its summary, and every golden case matches exactly.

## Verified when
1. In UAT (with unreleased plans shown), `GET /api/v1/plans/drill-battery-wall` lists the inputs in Req 4, and the live site still answers 404 for it.
2. Configuring the default returns a rack 30 3/4" wide and 21 1/4" tall, 6 drills, 2 chargers, 7 spare packs and 2 studs used.
3. Configuring every input at its minimum returns `invalid` with the fewer than 2 studs error.

## Requirements
1. **Folder.** All code in `Plans.Core/Plans/PowerWall/` (e.g. `PowerWallV1`, `PowerWallInputs`, `PowerWallGeometry`, `PowerWallGenerator`), plus one registration line in `AddPlans()` and the tests. One geometry helper holds every formula in PW-D4, PW-D6, PW-D7, PW-D10, PW-D13 and PW-D14, so validation and generation never disagree.
2. **Identity** (PW-D23): id `drill-battery-wall`, version 1, name "Power tool and battery wall", status `Live`, access `Paid`, price $10, category "Storage", area `GarageAndHome`, skill `BeginnerPlus`, time "One day", position 2, summary as CR-24 sets it (see Question 16 in the epic). It replaces the announced entry for the same id. It stays hidden on the live site by CR-20 and CR-24.
3. **Stock:** `plywood-3-4`. Read its real thickness `t` and its sheet length from the stock spec, never hard-coded (PW-D5).
4. **Inputs** (PW-D12). Plan inputs:

   | Key | Group | Label | Type | Min | Max | Step | Default | Help |
   |---|---|---|---|---|---|---|---|---|
   | `slots` | Rack | Tools | integer | 2 | 12 | 1 | 6 | One U-slot per drill or driver. |
   | `slotPitch` | Rack | Slot spacing | inches | 4 | 8 | 1/4 | 5 | Centre to centre. Match your widest tool. |
   | `depth` | Rack | Depth | inches | 8 | 14 | 1/4 | 10 | Front edge to the wall side of the backer. |
   | `cubbyHeight` | Rack | Cubby height | inches | 6 | 12 | 1/4 | 9 | Top of the slotted bottom to the underside of the charger shelf. |
   | `chargerGap` | Rack | Charger gap | inches | 5 | 12 | 1/4 | 7 | Top of the charger shelf to the underside of the top shelf. |
   | `kit` | Gear | Battery kit | choice | | | | `red` | Sets the spare pack shelf's size. Pick the kit closest to your packs. |
   | `chargers` | Gear | Chargers | integer | 1 | 3 | 1 | 2 | |

   `kit` options: `red` "Red 18V kit", `yellow` "Yellow 20V kit", `teal` "Teal 18V kit". Their pack sizes are PW-D8's (where they live is Question 8). Plus the shared wall inputs from EP-Plan-Engine CR-32: stud spacing (default 16), first stud distance, declared with key `firstStud` and default 4 (PW-D10), and the optional free wall length.
5. **Validation** returns every message in PW-D11 that applies, in that order, as data. An error stops generation (PE-D14).
6. **Cut parts** (role `cut`, stock `plywood-3-4`, thickness `t`, axes per PW-D17). Min corner is the part's minimum in world inches (PW-D4 symbols; `yl` is the lower shelf underside, PW-D7):

   | Id | Part number | Letter | Name | Length × width | Min corner (X, Y, Z) | Cuts | Explode (X, Y, Z) |
   |---|---|---|---|---|---|---|---|
   | `bottom` | BT-01 | A | Slotted bottom | `innerW` × `(D − t)` | `(t, y0, 2t)` | S slots from the front edge: centre `k·P + c/2` from the left end, width `sw`, length `sl` | (0, −5, 12) |
   | `shelf-2`, `shelf-1` | SH-01 | B | Shelf | `innerW` × `(D − t)` | charger `(t, y0 + t + C, 2t)`; top `(t, y0 + 2t + C + G, 2t)` | none | charger (0, 3, 12); top (0, 9, 12) |
   | `backer` | BK-01 | C | Backer | `innerW` × `H` | `(t, y0, t)` | none | (0, 0, 7) |
   | `side-left` | SD-01 | D | Side, left | `H` × `D` | `(0, y0, t)` | clip the top front corner, `2 1/4` down the front edge and `D/2` along the top; 1 1/2 hole, centre `2t + C + G/2` up from the bottom and `D/2` from the back | (−9, 0, 12) |
   | `side-right` | SD-02 | E | Side, right | `H` × `D` | `(W − t, y0, t)` | the same clip, no hole | (9, 0, 12) |
   | `divider-k` (k 1 … S − 1) | DV-01 | F | Divider | `(D − t)` × `C` | `(k·P, y0 + t, 2t)` | none | (0, 0, 18) |
   | `unit-cleat` | CL-01 | G | Cleat | `W` × `cw` | `(0, top − 0.5 − cw, 0)` | 45 degree bevel along the bottom edge, long point on the wall side (PW-D6) | (0, 3, 3.5) |
   | `wall-cleat` | CL-01 | G | Cleat | `W` × `cw` | `(0, top − 0.5 − 2·cw + t, 0)` | the same bevel along the top edge, sloping down toward the wall | (0, 0, 0) |
   | `spacer` | SP-01 | H | Bottom spacer | `W` × `cw` | `(0, y0, 0)` | none | (0, −1, 3.5) |
   | `low-back` | LB-01 | J | Lower shelf back | `W` × 4 | `(0, yl − 4, 0)` | none | (0, −2, 0) |
   | `low-shelf` | LS-01 | K | Lower shelf | `W` × `(pL + 1.75)` | `(0, yl, 0)` | none | (0, 2, 4) |
   | `low-bracket-0`, `-1` | BR-01 | L | Shelf bracket | `(pL + 1.75 − t − 0.5)` × 3.5 | `(1, yl − 3.5, t)` and `(W − 1 − t, yl − 3.5, t)` | a clip across the whole face, removing the front bottom half, leaving a right triangle with its square corner at the back top | (0, −1, 6) |

   `top = y0 + H`. Both cleats are one part number: identical blanks with the same bevel, placed one flipped, using the bevel face option EP-Plan-Engine CR-29 provides.
7. **Hardware parts** (role `Hardware`, CR-30): `low-screw-i-1` and `low-screw-i-2`, part number HW-01, two at each used stud `x` (PW-D27), steel cylinders along Z, min `(x − 0.2, yl − 1.2, t)` and `(x − 0.2, yl − 3.2, t)`, size 0.4 × 0.4 × 0.06, explode (0, −2, 0).
8. **Reference parts** (role `reference`, PW-D9). Each object's boxes share one group, part number, stock and step. Accent pieces take the kit's look; the rest are the plain body look.
   - **Drill** `drill-k` (k 0 … S − 1), DR-01, stock `drill-stand-in`, explode (0, 7, 16). With `cx = t + k·P + c/2` and `sz = t + D − sl + sw/2`: head box `(cx − 1.25, y0 + t, sz − 1.5)` 2.5 × 2.75 × 3.9 (accent); collar cylinder along Z `(cx − 0.95, y0 + t + 0.4, sz + 2.4)` 1.9 × 1.9 × 0.5; chuck cylinder along Z `(cx − 0.65, y0 + t + 0.7, sz + 2.9)` 1.3 × 1.3 × 1.6; grip box `(cx − 0.625, y0 − 4.5, sz − 0.75)` 1.25 × `(5 + t)` × 1.5; foot box `(cx − 1.4, y0 − 5.1, sz − 1.6)` 2.8 × 0.6 × 3.6 (accent); pack box `(cx − pW/2, y0 − 5.1 − pH, sz − 1.6)` `pW × 0.7pH × pL`; pack cap box 0.05 in from the pack's min, on top of it, `(pW − 0.1) × 0.3pH × (pL − 0.1)` (accent).
   - **Charger** `charger-i`, CH-01, stock `charger-stand-in`, explode (0, 3, 18): box 4.25 × 2.6 × 6 at `(t + g + i(4.25 + g), y0 + 2t + C, t + D − 6.75)`, `g = (innerW − n·4.25)/(n + 1)`, `n` per PW-D13.
   - **Battery pack** BP-01, stock the kit's pack (e.g. `pack-red`), two boxes: body `pW × 0.62pH × pL`, cap 0.05 in from the body's min, on top of it, `(pW − 0.1) × 0.38pH × (pL − 0.1)` (accent). On each charger, `charger-pack-i`, centred across the charger, on its top, its back `(6 − pL)/2` in front of the charger's back, explode (0, 3, 18). On the lower shelf, `spare-pack-k` (PW-D14), centres `pad + k·q + q/2` with `q = pW + 1` and `pad = (W − n·q)/2`, standing on the shelf at Y `yl + t`, Z `t + 0.5`, explode (0, 3, 6).
   - **Power strip** `power-strip`, PS-01, box `min(innerW − 1, 16)` × 1.5 × 2.25 at `(t + 0.5, y0 + 2t + C, 2t + 0.25)`, explode (0, 3, 18).
   - **Bit case** `case-0`, `case-1`, BC-01, box `w` × 2.25 × 6.5, `w = min(9, (innerW − 1.5)/2)`, at `(t + 0.5 + i(w + 0.5), y0 + 3t + C + G, 2t + 1)`, explode (0, 6, 18).
9. **Steps.** Each part's step is the step that adds it in ST-02 Req 1's table (step numbers and titles only). Phases, captions, checks, cautions, fasteners, the anchoring flag and views are ST-02's.
10. **Summary:** `overallWidth` "Wide" (in, headline) `W`; `toolCount` "Tools" (count, headline) `S`; `overallHeight` "Tall" (in) `H`; `overallDepth` "Deep" (in) `D + t`; `chargerCount` "Chargers" (count); `sparePackCount` "Spare packs" (count); `studCount` "Studs" (count); `plywoodArea` "Plywood" (sq ft): the sum of every cut part's length × width, divided by 144, rounded up. No load limit (PW-D20).
11. **Showcase builds** (EP-Plan-Engine CR-10): "4 tools" (PW-GC-02's inputs), "6 tools" (PW-GC-01, default), "8 tools" (PW-GC-03).
12. **Letters** declared once for every part number (PW-D16); the shared letter check (CR-22) runs in the tests.
13. Not in this story: step words, hardware lines and quantities, the anchoring flag and step views (ST-02); cutting diagrams and sheet counts (EP-Cut-Optimizer); any `web/` change; the wall and studs as parts (PW-D24).

## Assumptions
- EP-Plan-Engine CR-21, CR-22 and CR-23 (0.5) are merged, with `plywood-3-4` seeded.
- EP-Plan-Engine CR-29 gives a `Bevel` cut that can say which face keeps the long point, so both cleats are one part number. If it can't, stop and ask.
- EP-Plan-Engine CR-30 gives `Cylinder` and the `Hardware` role and look; CR-32 gives the shared stud inputs, the fewer than 2 studs check and the wall-hung notice; EP-Builds-and-Guide ST-06 gives each part an explode offset.
- The checker accepts a clip across a whole face (the brackets). If it doesn't, stop and ask.
- Gate PW-G1 passed: Robert answered the epic's blocking questions and confirmed the golden cases, recomputed if the panel thickness changed.

## Acceptance criteria
1. **ST-01.AC1** Given UAT settings with unreleased plans shown, when the plans list is read, then `drill-battery-wall` v1 is listed as paid, $10, with the identity in Req 2; given the live settings, then its detail and configure answer the same 404 as an unknown id.
2. **ST-01.AC2** Given the plan's description, then its inputs match Req 4 (keys, groups, labels, types, ranges, steps, defaults, help, kit options) and include the shared wall inputs.
3. **ST-01.AC3** Given each golden case, when configured, then the validation messages match `expected.validation` (severity, code, inputKey, in order) and the outcome matches `expected.outcome`.
4. **ST-01.AC4** Given each `ok` golden case, then `overallWidth`, `overallHeight`, `overallDepth`, `toolCount`, `chargerCount`, `sparePackCount` and `plywoodArea` equal the expected values, and `studCount` equals the length of `studsUsed`.
5. **ST-01.AC5** Given each `ok` golden case, when the cut parts are grouped by part number, then each group's letter, stock, quantity, length, width and thickness equal `expected.cutList`, with no other groups.
6. **ST-01.AC6** Given each `ok` golden case, then reference objects counted once per group equal `expected.reference`, and hardware parts equal `expected.hardwareParts`.
7. **ST-01.AC7** Given each `ok` golden case, then the heights in `expected.heights`, the slot centres in `expected.slotCentresFromBottomLeftEnd` and the cord hole's height `expected.cordHoleFromSideBottom` match the parts' positions and cuts exactly.
8. **ST-01.AC8** Given each `ok` golden case, then the extent of the cut and hardware parts equals `expected.extent`.
9. **ST-01.AC9** Given each `ok` golden case, then the result passes `PlanResultChecker`, judging the cleats and the slotted bottom on their finished outlines: the two cleats meet only along the bevel, and each drill grip passes through its slot without touching the bottom.
10. **ST-01.AC10** Given PW-GC-01 (6 tools) and PW-GC-03 (8 tools), then every part id in the first is also in the second.
11. **ST-01.AC11** Given PW-GC-07 (smallest) and PW-GC-06 (widest), then every part number has the same letter in both, and the shared letter check passes.
12. **ST-01.AC12** Given PW-GC-01, then each part's explode offset equals Req 6, 7 and 8.
13. **ST-01.AC13** Given PW-GC-05, then `PANEL_TOO_LONG` is returned using the sheet length read from the stock spec, and no part is generated.
14. **ST-01.AC14** Given the shared wall inputs with stud spacing 24 and the default rack (30 3/4" wide, first stud 4), then the studs used are at 4 and 28 and the build is valid.

## Questions
(none yet; the epic's questions are answered at Gate PW-G1)

## Implementation notes
(filled in by the build agent)

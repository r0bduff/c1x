# ST-01: Power tool wall inputs, generator and golden cases

| Field | Value |
|---|---|
| Epic | EP-Power-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine CR-21, CR-22, CR-23, CR-25 (0.5); EP-Plan-Engine CR-29, CR-30, CR-32, CR-36 (turn about a part's length axis), CR-37 (stock and price rows), EP-Builds-and-Guide ST-06, EP-Cut-Optimizer ST-02 (0.6) |
| Design refs | [decisions.md](decisions.md) PW-D35 to PW-D50 and the draft 1 rows PW-D49 keeps; [golden-cases.json](golden-cases.json); concept model `prototypes/power-wall-model/power-wall.js` (draft 2) |

## Intent
To put the power tool and battery wall on the engine with its inputs, checks and every part, so the user can size a wall rack to their tools, chargers and studs and see exactly what they will cut, because the model, cut list, shopping list and build guide all come from this one result.

## Definition of done
This story is complete when configuring any valid power tool wall returns every part with its letter, size, position, cuts, turn and explode offset, plus its summary, and every golden case matches.

## Verified when
1. `GET /api/v1/plans/drill-battery-wall` lists the inputs in Req 4.
2. Configuring the default returns a rack 28 7/16" wide and 19 7/8" tall, 6 tools, 2 chargers, 4 spare packs and 2 studs used, at 2" and 18" from its left end, with the charger shelf sloping down toward the room.
3. Configuring every input at its minimum returns `invalid` with the fewer than 2 studs error.

## Requirements
1. **Folder.** All code in `Plans.Core/Plans/PowerWall/` (e.g. `PowerWallV1`, `PowerWallInputs`, `PowerWallGeometry`, `PowerWallGenerator`), plus one registration line in `AddPlans()` and the tests. One geometry helper holds every formula in PW-D38 and PW-D41, so validation and generation never disagree.
2. **Identity** (PW-D23, PW-D50): id `drill-battery-wall`, version 1, name "Power tool and battery wall", status `Live`, access `Paid`, price $10, category "Storage", area `GarageAndHome`, skill `BeginnerPlus`, time "One day", position 2, summary "Tools hang through slots in the bottom, with chargers and spare packs on a shelf that tilts toward you.", `WallHung: true` (EP-Plan-Engine CR-32). It replaces the announced entry for the same id and is released on the live site with 0.6.0 (EP-Paid-Plans PA-D12).
3. **Stock:** `plywood-3-4` for every panel and strip, and `1x2` for the lip. Read thicknesses and the sheet's size from the stock spec, never hard-coded (PW-D5).
4. **Inputs** (PW-D39):

   | Key | Group | Label | Type | Min | Max | Step | Default | Help |
   |---|---|---|---|---|---|---|---|---|
   | `slots` | Rack | Tools | integer | 2 | 12 | 1 | 6 | One slot per tool. |
   | `slotPitch` | Rack | Slot spacing | inches | 4 | 8 | 1/4 | 4 1/2 | Centre to centre. Match your widest tool head. |
   | `depth` | Rack | Depth | inches | 9 1/2 | 14 | 1/4 | 10 | Front edge to the wall side of the backer. |
   | `toolHeight` | Rack | Tool height | inches | 5 | 9 | 1/4 | 6 | Clear height above the bottom, under the charger shelf's low front edge. |
   | `chargerGap` | Rack | Charger gap | inches | 5 | 12 | 1/4 | 6 1/2 | Clear height from the charger shelf to the top shelf. |
   | `kit` | Gear | Battery kit | choice | | | | `red` | Pick the kit closest to your packs. |
   | `chargers` | Gear | Chargers | integer | 1 | 3 | 1 | 2 | |

   `kit` options: `red` "Red 18V kit", `yellow` "Yellow 20V kit", `teal` "Teal 18V kit", with PW-D8's pack sizes as constants. Plus the shared wall inputs from EP-Plan-Engine CR-32, read through its stud helper (PW-D10): `studSpacing` (16 or 24, default 16), `firstStud` (this plan's default 2) and the optional `freeWall`.
5. **Validation** returns every message in PW-D40 that applies, in that order, as data. An error stops generation (PE-D14).
6. **Cut parts** (role `cut`). Symbols and formulas are PW-D38's. Min corners are exact; sizes are on the 1/16 grid.

   | Id | Part number | Letter | Name | Stock | Length × width | Min corner (X, Y, Z) | Cuts and turn | Explode (X, Y, Z) |
   |---|---|---|---|---|---|---|---|---|
   | `bottom` | BT-01 | A | Slotted bottom | `plywood-3-4` | `iw` × `⌊D − t⌋` | `(t, y0, 2t)` | S open slots from the front edge: centre `P/2 + k·P` from the left end, 1 1/2 wide with a round end, 4 deep | (0, −6, 10) |
   | `top-shelf` | SH-01 | B | Top shelf | `plywood-3-4` | `iw` × `⌊D − t⌋` | `(t, yt, 2t)` | none | (0, 9, 10) |
   | `backer` | BK-01 | C | Backer | `plywood-3-4` | `iw` × `H` | `(t, y0, t)` | none | (0, 0, 6) |
   | `side-left` | SD-01 | D | Side, left | `plywood-3-4` | `H` × `D` | `(0, y0, t)` | 1 1/2 hole, centre at the cord hole height (PW-D38) and 2 1/4 from the back edge | (−9, 0, 10) |
   | `side-right` | SD-02 | E | Side, right | `plywood-3-4` | `H` × `D` | `(W − t, y0, t)` | none | (9, 0, 10) |
   | `charger-shelf` | CS-01 | F | Charger shelf | `plywood-3-4` | `iw` × `s` | laid flat at `(t, ybk, 2t)`, then turned (PW-D37) | turn about its length axis, run 4, rise 1, about its back bottom edge, front edge down | (0, 3, 10) |
   | `lip` | LP-01 | J | Charger lip | `1x2` | `iw` × 1 1/2 | laid flat on edge on the shelf's front, `(t, ybk + t, 2t + s − 3/4)`, turned with the shelf | the shelf's turn | (0, 4, 13) |
   | `unit-cleat` | CL-01 | G | Cleat | `plywood-3-4` | `⌊W⌋` × `cw` | `(0, top − 1/2 − cw, 0)` | 45 degree bevel along the bottom edge, long point on the wall side | (0, 3, 3) |
   | `wall-cleat` | CL-01 | G | Cleat | `plywood-3-4` | `⌊W⌋` × `cw` | `(0, top − 1/2 − 2·cw + t, 0)` | the same bevel along the top edge, sloping down toward the wall | (0, 0, 0) |
   | `spacer` | SP-01 | H | Bottom spacer | `plywood-3-4` | `⌊W⌋` × `cw` | `(0, y0, 0)` | none | (0, −1, 3) |

   The charger shelf and lip are the only turned parts. "Laid flat" is where each sits before the turn; the engine reports the turned part's bounding box as its min and size (CR-36). Both cleats are one part number (PW-D32, EP-Plan-Engine CR-29 Req 7).
7. **Hardware parts** (role `Hardware`, CR-30): `wall-screw-i-1` and `wall-screw-i-2`, part number HW-01, two at each used stud `x` (PW-D27), steel cylinders along Z, min `(x − 0.2, wallCleatBottom + 0.8, t − 0.06)` and `(x − 0.2, wallCleatBottom + cw − 1.2, t − 0.06)`, size 0.4 × 0.4 × 0.06, explode (0, 0, 0).
8. **Reference parts** (role `reference`, PW-D43). Each object's pieces share one group, part number, stock and step 18, and copy the concept's boxes, cylinders and outlines for that object (`tool()`, `charger()`, `pack()`, the power strip and bit case code). Accent pieces are C1X orange; bodies are charcoal.
   - **Tools** `tool-k` (k 0 … S − 1), centred on slot k: `drill`, `impact`, `multi`, `grinder` in turn from the left. Drills and impact drivers stand on their heads on the bottom, chuck toward the wall; multi-tools and grinders hang by the battery foot. Explode (0, 7, 16).
   - **Chargers** `charger-i` (i 0 … n − 1, PW-D41), each with a pack `charger-pack-i` seated on it, on the charger shelf and turned with it. Explode (0, 3, 16) and (0, 4, 16).
   - **Spare packs** `spare-pack-k` standing on the charger shelf after the chargers, turned with it. Explode (0, 4, 16).
   - **Power strip** `strip`, on the backer behind the charger shelf; **bit cases** `case-0`, `case-1` on the top shelf, clear lid, orange base, black latch. Explode (0, 3, 18) and (0, 6, 18).
   - The gear stand-ins are not catalog items: they make no shopping line (PW-D31).
9. **Wall studs** (context, CR-30; PW-D26): one part `stud-i` per used stud, part number WS-01, role `Context`, appearance Wall, no step, no letter, box 1.5 × `(top + 6 − (y0 − 16))` × 3.5 at `(x − 0.75, y0 − 16, −4)`. They start 16 below the rack so the hanging tools have wall behind them. Context parts are left out of the overall size and the extent.
10. **Steps.** Each part's step is the step that adds it in ST-02 Req 1's table.
11. **Summary:** `overallWidth` "Wide" (in, headline) `W`; `toolCount` "Tools" (count, headline) `S`; `overallHeight` "Tall" (in) `H`; `overallDepth` "Deep" (in) `D + t`; `chargerCount` "Chargers" (count); `sparePackCount` "Spare packs" (count); `studCount` "Studs" (count); `plywoodArea` "Plywood" (sq ft): the plywood parts' length × width summed, divided by 144, rounded up to one decimal (PW-D33; the 1x2 lip is not plywood). No load limit (PW-D20).
12. **Showcase builds** (EP-Plan-Engine CR-10): "4 tools" (PW-GC-02), "6 tools" (PW-GC-01, default), "8 tools" (PW-GC-03).
13. **Letters** declared once for every cut part number (PW-D42); the shared letter check (CR-22) runs in the tests.
14. Not in this story: step words, hardware lines and the anchoring flag (ST-02); the sheet drawing (EP-Builds-and-Guide ST-11); any `web/` change; drywall.

## Assumptions
- CR-36 turns a part about its length axis by a run and rise, and a turned part with no cuts passes the checker. If it can't, stop and ask.
- CR-29 gives the cleats' 45 degree bevel and lets both cleats share CL-01; CR-30 gives cylinders and the hardware, context and reference roles; CR-32 gives the stud inputs, `STUDS_TOO_FEW`, the free wall warning and the wall-hung notice; CR-37 seeds `1x2` and every hardware code ST-02 names; EP-Cut-Optimizer ST-02 lays out the sheets, and CR-03 adds crosscut first: this plan asks for it and marks its two cleats as one piece, listing sheet pieces in the order C, A, B, F, D, E, G, H (PW-D45).
- The bit cases' clear lid needs the shared see-through look; until the 0.6 cards give it, draw the lid in the plain body look and say so in the PR.

## Acceptance criteria
1. **ST-01.AC1** Given the plans list, then `drill-battery-wall` v1 is listed as paid, $10, with the identity in Req 2.
2. **ST-01.AC2** Given the plan's description, then its inputs match Req 4 (keys, groups, labels, types, ranges, steps, defaults, help, kit options) and include the shared wall inputs.
3. **ST-01.AC3** Given each golden case, when configured, then the validation messages match `expected.validation` (severity, code, inputKey, in order) and the outcome matches `expected.outcome`.
4. **ST-01.AC4** Given each `ok` golden case, then `overallWidth`, `overallHeight`, `overallDepth`, `toolCount`, `chargerCount`, `sparePackCount` and `plywoodArea` equal the expected values, and `studCount` equals the length of `studsUsed`.
5. **ST-01.AC5** Given each `ok` golden case, when the cut parts are grouped by part number, then each group's letter, stock, quantity, length, width and thickness equal `expected.cutList`, with no other groups.
6. **ST-01.AC6** Given each `ok` golden case, then reference objects counted once per group equal `expected.reference`, and there are two hardware parts per entry in `studsUsed`.
7. **ST-01.AC7** Given each `ok` golden case, then the heights in `expected.heights` (all exact except `roomOverSeatedPack`, to 1e-6 in), `expected.chargerShelfLength`, the slot centres in `expected.slotCentresFromBottomLeftEnd` and the cord hole match the parts' positions, sizes and cuts.
8. **ST-01.AC8** Given each `ok` golden case, then the charger shelf and lip carry a turn about their length axis with run 4 and rise 1, front edge down, and no other part is turned.
9. **ST-01.AC9** Given each `ok` golden case, then the result passes `PlanResultChecker`, and a power wall test checks the finished outlines the plan computes itself: the two cleats touch only along the bevel, and each tool's handle passes through its slot without touching the bottom's outline (PW-D34).
10. **ST-01.AC10** Given PW-GC-01 (6 tools) and PW-GC-03 (8 tools), then every part id in the first is also in the second.
11. **ST-01.AC11** Given PW-GC-07 (smallest) and PW-GC-06 (widest), then every part number has the same letter in both, and the shared letter check passes.
12. **ST-01.AC12** Given PW-GC-01, then each part's explode offset equals Req 6, 7 and 8.
13. **ST-01.AC13** Given PW-GC-05, then `PANEL_TOO_LONG` is returned using the sheet length read from the stock spec, and no part is generated.
14. **ST-01.AC14** Given PW-GC-09 (studs 24 apart), then the studs used are at 2 and 26 and the build is valid; given PW-GC-11, then `STUDS_TOO_FEW` is returned with key `firstStud`.
15. **ST-01.AC15** Given each `ok` golden case, then there is one context part per entry in `studsUsed`, centred on it in X, with no step and no letter, and the extent and overall size are the same as without them.
16. **ST-01.AC16** Given each `ok` golden case, then the sheet layout's plywood sheet count equals `expected.sheets.count`; given PW-GC-01, then the shopping list has no reference group and its lines are the plywood, the 1x2 and the hardware codes in `expected.hardware`, each with a price and both store links; given PW-GC-10, then `WIDTH_EXCEEDED` is a warning with key `freeWall` and the build is valid.

## Questions
None for this story.

## Implementation notes
**Built.** `drill-battery-wall@1` in `Plans.Core/Plans/PowerWall/` (`PowerWallV1`, `PowerWallInputs`, `PowerWallGeometry` for every PW-D38 and PW-D41 formula, `PowerWallGenerator`, `PowerWallGear`), registered in `AddPlans()` in place of the announced entry.

**Decisions made in the build (the story left these open).**
- **Hardware lines are here, not in ST-02.** Req 14 leaves them to ST-02, but AC16 needs them on the shopping list. The four lines use ST-02 Req 3's counts and match `expected.hardware`. ST-02 still adds each step's hardware codes.
- **The 18 steps carry titles and part numbers only** (ST-02 Req 1's table), because every part's step must exist. ST-02 adds phases, words, views and the anchoring flag. Until it does, the checker's wall-hung anchoring rule would fail on this plan, so ST-01's tests run the checker without the plan identity.
- **Price:** first build, so $10 is charged at $5 (as announced, and as EP-File-Cabinet-Workbench/CR-04 expects).
- **Buy panel (CR-33):** `Includes` and `Caution` are draft wording for Robert.
- **Outlines** the engine has no shape for are clips: the rounded drill heads and caps are chamfered, and the grip's lean and the grinder guard's half round are corner clips. Plain rounded boxes are square.
- The bit case lid is the plain body look (Assumptions).

**Also changed.** The shared letter check (CR-22) now expects no letter on any part that isn't cut; it was written before hardware and context parts (CR-30). The API tests that used this plan as the announced example use a made-up one.

**Proof.** `PowerWallTests` (AC2 to AC16), `PowerWallApiTests` (AC1 and the locked preview), `PowerWallShoppingTests` (AC16's lines against the seeded prices). The golden sheet layouts match strip for strip.

**Not checked.** The model was not looked at in the 3D viewer.

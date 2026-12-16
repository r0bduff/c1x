# ST-01: File cabinet workbench inputs, parts and golden cases

| Field | Value |
|---|---|
| Epic | EP-File-Cabinet-Workbench |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Size | L |
| Depends on | EP-Plan-Engine CR-10, CR-20, CR-22, CR-23, CR-24, CR-26, CR-30, CR-31, EP-Builds-and-Guide ST-06; EP-Cut-Optimizer ST-02; the shared 0.6.0 materials seed card (the `4x4` and `1x2` rows and the hardware rows with prices); the epic's calls of 2026-12-15 (FC-D25) and the dev review answers (FC-D26 to FC-D37) |
| Design refs | [decisions.md](decisions.md) FC-D1 to FC-D19, FC-D26 to FC-D28, FC-D33, FC-D34, FC-D36; [golden-cases.json](golden-cases.json); EP-Tote-Wall ST-01 and ST-02 (the shape this follows) |

## Intent
To put the file cabinet workbench on the engine with its inputs, checks and every part, so the user can size a plywood box around the desk cabinets they already own and see the whole bench, because the cut list, sheet count, 3D model and build steps (ST-02) are all derived from these parts.

## Definition of done
This story is complete when the system registers `file-cabinet-workbench` v1, describes its inputs, blocks builds that can't be cut, and returns every part with its letter, stock, position and explode offset, matching every golden case exactly.

## Verified when
1. On UAT (`Plans:ShowUnreleased` on), the plans list shows "File cabinet workbench" with `released: false`; on the live settings it answers 404 like an unknown plan.
2. Configuring with no inputs returns two units of three cabinets with the saw station: a counter 125 long, 24 3/4 deep and 36 1/2 high on the page (36 15/32 exactly; golden case FC-GC-01, at 23/32 plywood).
3. In the 3D model, each cabinet sits in its own bay with a little room each side and above, strips stand at the front and the back of each gap, and the miter saw's table lands level with the counter.

## Requirements
1. **Folder.** The plan lives in its own folder, `Plans.Core/Plans/FileCabinetWorkbench/`. Nothing workbench specific goes anywhere else except its registration line and tests.
2. **Identity** per FC-D1. Registering the generator removes the announced `file-cabinet-workbench` identity (CR-20 Req 3); update `AnnouncedPlansApiTests`, which lists it today.
3. **Stock.** Parts use `plywood-3-4` (23/32) and `hardboard-1-4` (CR-23), `2x4`, `4x4` and `1x2`. The `4x4` row (kind `board`, actual 3 1/2 x 3 1/2, display name "4x4", 8 ft) and the `1x2` row (kind `board`, actual 3/4 x 1 1/2, display name "1x2", 8 ft), with their prices and store links, come from the shared 0.6.0 materials seed card (FC-D17); this story adds no seed row. Every thickness, width and longest length is read from the stock, never hard-coded (FC-D4).
4. **Inputs** (labels and help are drafts Robert may edit; defaults and ranges are FC-D25's):

   | Key | Group | Type | Label | Default | Range, step | Shown when | Help |
   |---|---|---|---|---|---|---|---|
   | `cabinetWidth` | Your cabinets | number, in | Cabinet width | 14.75 | 12 to 18, 1/16 | always | Measure one cabinet at its widest point. |
   | `cabinetDepth` | Your cabinets | number, in | Cabinet depth | 24 | 18 to 30, 1/16 | always | Back to front, without the drawer pulls. |
   | `cabinetHeight` | Your cabinets | number, in | Cabinet height | 27.5 | 24 to 30, 1/16 | always | Floor to the top of the cabinet. |
   | `cabinetsPerUnit` | Your cabinets | count | Cabinets per unit | 3 | 1 to 4, 1 | always | |
   | `layout` | Layout | choice | Layout | `two-units-saw` | `one-unit` "One unit", `two-units` "Two units side by side", `two-units-saw` "Two units with a miter saw station" | always | |
   | `stationWidth` | Saw station | number, in | Station width | 30 | 24 to 36, 1/16 | `layout=two-units-saw` | Clear space between the units for the saw, with the shop vac below. |
   | `sawDrop` | Saw station | number, in | Saw drop | 3.75 | 2 to 6, 1/16 | `layout=two-units-saw` | Measure your saw from the bottom of its base to the top of its table. |

5. **Validation** returns, in this order, every message that applies, as data (PE-D14), sizes from the formulas in FC-D7 and FC-D10:
   1. `SHEET_PART_TOO_BIG` error when any sheet part's face doesn't fit its sheet either way round (FC-D9, CR-23 Req 5). The message names the part by its letter and name. Input key: `cabinetDepth` when the part's depth is what doesn't fit; otherwise `stationWidth` for the saw shelf and its hardboard, `cabinetHeight` for a side or strip, `cabinetsPerUnit` for a bottom, top or hardboard top.
   2. `BOARD_TOO_LONG` error when a board part is longer than the longest length of its stock. Input key: `stationWidth` for the saw shelf band, `cabinetDepth` for a cross piece or cleat, otherwise `cabinetsPerUnit`.
   3. `SAW_SHELF_TOO_LOW` error, `two-units-saw` only, when a cleat's bottom (`shelf Y − R`) would be below the side's bottom (`bT`). Input key `sawDrop`.

   When an error fires, no parts are generated. If Robert's ranges make a check impossible to reach, keep it and prove it with a unit test on the check itself.
6. **Geometry** in one internal helper (e.g. `FileCabinetWorkbenchGeometry`) used by both validation and generation, per FC-D7, FC-D8 and FC-D10, with FC-D26's rounding: `W = up16((n + 1)·P + n·sw)`, side height `hs = up16(P + ch + a)`, strip length `ls = down16(hs − P)`, side top `sT = bT + hs`, `H = sT + P + Hb` (exact, not rounded). Rounding uses one helper with the PE-D5 grid of 1/16; never round a thickness or a position.
7. **Cut parts**, role `cut`, letters FC-D15, part numbers FC-D16. Sheet parts follow FC-D18 for which face side is length. `x0` is the unit's left end; `xa = W`, `xb = W + G`; `shY` = saw shelf Y (FC-D10); `ss` = saw shelf surface.

   | Letter | Part, number | Stock | Per | Size (length × width × thickness, or face) | Min corner (X, Y, Z) | Explode (X, Y, Z) |
   |---|---|---|---|---|---|---|
   | A | Box side `S-01` | plywood-3-4 | unit × 2 | face `hs` along Y by `cd` along Z, `P` along X | left `(x0, bT, 0)`, right `(x0 + W − P, bT, 0)` | left (−10, 2, 0), right (10, 2, 0) |
   | B | Box bottom `B-01` | plywood-3-4 | unit | face `(W − 2P)` along X by `cd` along Z, `P` along Y | `(x0 + P, bT, 0)` | (0, 2, 0) |
   | C | Box top `T-01` | plywood-3-4 | unit | face `W` along X by `cd` along Z, `P` along Y | `(x0, sT, 0)` | (0, 10, 0) |
   | D | Strip between cabinets `P-01` | plywood-3-4 | unit × 2(n − 1): a front and a back strip at each gap (FC-D27) | face `ls` along Y by `s` along Z, `P` along X | front `(strip X, bT + P, cd − s)`, back `(strip X, bT + P, 0)` | front (0, 0, 10), back (0, 0, −10) |
   | E | Saw shelf `L-01` | plywood-3-4 | station | face `G` along X by `cd` along Z, `P` along Y | `(xa, shY, 0)` | (0, 8, 0) |
   | F | Hardboard top `H-01` | hardboard-1-4 | unit | face `W` by `cd`, `Hb` along Y | `(x0, sT + P, 0)` | (0, 16, 0) |
   | G | Saw shelf hardboard `H-02` | hardboard-1-4 | station | face `G` by `cd`, `Hb` along Y | `(xa, shY + P, 0)` | (0, 12, 0) |
   | H | Base rail `R-01` | 2x4 | unit × 2 | `W` along X × `R` along Y × `t2` along Z | back `(x0, F, 0)`, front `(x0, F, cd − t2)` | back (0, −3, −8), front (0, −3, 8) |
   | J | Cross piece `X-01` | 2x4 | unit × (n + 1) | `cd − 2·t2` along Z × `R` along Y × `t2` along X | left `(x0, F, t2)`; under strip k `(strip k X + P/2 − t2/2, F, t2)`; right `(x0 + W − t2, F, t2)` | (0, −3, 0) |
   | K | Saw shelf cleat `C-01` | 2x4 | station × 2 | `cd` along Z × `R` along Y × `t2` along X | left `(xa, shY − R, 0)`, right `(xb − t2, shY − R, 0)` | left (−4, 0, 0), right (4, 0, 0) |
   | L | Foot `F-01` | 4x4 | unit × 4, or × 6 when `W` > 36 | `F` × `F` × `F`, length along Y | X at `x0`, `x0 + W/2 − F/2` (middle pair only), `x0 + W − F`; Z at 0 and `cd − F`; Y 0 | (0, −6, 0) |
   | M | Front band `N-01` | 1x2 | unit | `W` along X × `bw` along Y × `bt` along Z | `(x0, H − bw, cd)` | (0, 13, 8) |
   | N | Saw shelf band `N-02` | 1x2 | station | `G` along X × `bw` along Y × `bt` along Z | `(xa, ss − bw, cd)` | (0, 10, 8) |

   Saw station parts exist only for `two-units-saw`. If two kinds come out identical, FC-D16 applies.
8. **Reference parts**, role `reference`, no letter, each a `Group` of boxes (EP-Plan-Engine CR-30: `Box` unless a row says `Cylinder`; the concept's rounded boxes are plain boxes):
   - **Cabinet `Q-01`**, stock `file-cabinet`, one per cabinet, at X per FC-D7, Y `bT + P`, Z 0; explode (0, 0, 0). Boxes, with `fh` = drawer front height (5 3/4, 5 3/4, then the file drawer `ch − 2 − 11 1/2 − 1/2`), fronts from the top: the first front's top is 1 1/4 below the cabinet top, and each next front's top is 1/4 below the one above it:
     - body: `cw × ch × (cd − 0.15)` at the cabinet's min;
     - three drawer fronts: `(cw − 0.8) × fh × 0.15`, X + 0.4, Z `cd − 0.15`;
     - three pulls: `pw × 0.55 × 0.6` with `pw = min(5, 0.34·cw)`, centered on the cabinet, top 1.05 below the front's top, Z `cd`;
     - lock: `Cylinder` along Z, `0.75 × 0.75 × 0.35`, at X `cw − 2.1`, Y `ch − 1.25`, Z `cd − 0.15` from the cabinet's min, so its top is 1/2 below the cabinet top and clear of the front band (FC-D33);
     - on every cabinet: the file drawer's box, `(cw − 1.8) × (fh − 1.6) × (cd − 1.65)` at X + 0.9, Y front bottom + 0.6, Z 1.5, so every cabinet is the same object and keeps one part number (FC-D33).
   - **Miter saw `M-01`**, stock `miter-saw`, `two-units-saw` only; explode (0, 10, 0). With `cx = xa + G/2`, `zs = max(0, cd − 18.5)` (never behind the build, FC-D33), `zc = zs + 10`, `lift = sd − 3.75` (FC-D11): base `20 × (sd − 0.5) × 17` at `(cx − 10, ss, zs)`; table `Cylinder` along Y `13 × 0.5 × 13` at `(cx − 6.5, ss + sd − 0.5, zc − 6.5)`; fence `22 × 3.25 × 0.75` at `(cx − 11, ss + sd − 0.5, zc − 7.75)`; post `3.5 × 12 × 2.25` at `(cx − 1.75, ss + 3.25 + lift, zs)`; arm `2.5 × 2 × 9.5` at `(cx − 1.25, ss + 13.25 + lift, zs + 2.25)`; blade `Cylinder` along X `0.12 × 10 × 10` at `(cx − 0.06, ss + 4.5 + lift, zs + 6.25)`; guard `Cylinder` along X `2.5 × 5.5 × 5.5` at `(cx − 1.25, ss + 8.25 + lift, zs + 5.75)`; motor `Cylinder` along X `4.5 × 4 × 4` at `(cx + 1.25, ss + 11.5 + lift, zs + 4.25)`; handle `2 × 3 × 1.5` at `(cx − 1, ss + 15.25 + lift, zs + 8.5)`. So the table's top is always at `ss + sd = H`.
   - **Shop vac `V-01`**, stock `shop-vac`, `two-units-saw` only; explode (0, 0, 14). With `zc = cd/2 + 1`: drum `Cylinder` along Y `15 × 17 × 15` at `(cx − 7.5, 0, zc − 7.5)`; head `Cylinder` along Y `15.5 × 5.5 × 15.5` at `(cx − 7.75, 17, zc − 7.75)`; handle `6 × 1.5 × 1.5` at `(cx − 3, 22.5, zc − 0.75)`.
9. **Ids**, stable across resizes (units `u1`, `u2`; 1-based): `u1-side-left`, `u1-side-right`, `u1-bottom`, `u1-top`, `u1-strip-front-1` …, `u1-strip-back-1` …, `u1-hardboard`, `u1-rail-back`, `u1-rail-front`, `u1-cross-left`, `u1-cross-1` … (under strip k), `u1-cross-right`, `u1-foot-left-back`, `u1-foot-mid-back`, `u1-foot-right-front` (and so on), `u1-band`, `u1-cabinet-1` … (its boxes `u1-cabinet-1-body`, `-front-1` … `-front-3`, `-pull-1` …, `-lock`, `-drawer`); `station-cleat-left`, `station-cleat-right`, `station-shelf`, `station-hardboard`, `station-band`; `saw-base` … `saw-handle`; `vac-drum`, `vac-head`, `vac-handle`.
10. **Drawer slide** per FC-D14 (EP-Plan-Engine CR-31): one slide `drawer`, axis Z, open distance `0.62·cd`; only the first unit's first cabinet's file drawer front, pull and box name it, though every cabinet has the same boxes. The model is generated closed.
11. **Explode offsets** per the tables above (EP-Builds-and-Guide ST-06).
12. **Steps (temporary).** Until ST-02, the plan returns the concept's broad steps, titles only, no phases (CR-21 Req 10): "Build the base" (feet, rails, cross pieces), "Fit the bottom and sides" (bottom, sides, strips), "Slide in the cabinets", "Screw down the top", "Add the hardboard and band", then for `two-units-saw` "Build the saw shelf" (cleats, shelf, its hardboard and band) and "Set the saw and vac". No hardware yet.
13. **Summary:** `overallLength` (in, headline, "Long"), `cabinetCount` (count, headline, "Cabinets"), `counterHeight` (in, "High"), `overallDepth` (in, "Deep"), `unitWidth` (in, "Each box"). Labels are drafts.
14. **Golden cases.** Tests load [golden-cases.json](golden-cases.json); never copy values into test code. ST-01's tests check each case's outcome, summary, cut list, reference counts and notices; `steps` past the temporary seven, `hardware` and `stepDetails` belong to ST-02.
15. **Common sizes and showcase builds** per FC-D34: `CommonSizes` (CR-26) "2 cabinets" `{layout: one-unit, cabinetsPerUnit: 2}`, "3 cabinets" `{layout: one-unit, cabinetsPerUnit: 3}`, "6 cabinets" `{layout: two-units, cabinetsPerUnit: 3}`, "6 cabinets and a saw" `{layout: two-units-saw, cabinetsPerUnit: 3}`, in that order; each sets only those two inputs. `Showcase` (CR-10): "One unit" (FC-GC-02's inputs), "Two units" (FC-GC-01's inputs with `layout` `two-units`), "Saw station" (FC-GC-01's inputs).
16. Not in this story: hardware, phases, captions, step views (ST-02); sheet and board counts (EP-Cut-Optimizer computes them); any `web/` change.

## Assumptions
- EP-Plan-Engine CR-10, CR-20, CR-22, CR-23, CR-24 and CR-26 are released (0.5 and earlier); EP-Plan-Engine CR-30, CR-31, EP-Builds-and-Guide ST-06 and EP-Cut-Optimizer ST-02 (all 0.6) are merged into `release/0.6.0`.
- The golden cases are computed at 23/32 plywood with FC-D26's rounding (2026-12-16). They are proposed until Robert confirms them at review.
- The shared 0.6.0 materials seed card is merged first, so `4x4`, `1x2` and every hardware code ST-02 uses has a price row.
- The default build is the epic's default inputs, which Robert confirms with his own cabinet sizes.

## Acceptance criteria
1. **ST-01.AC1** Given `Plans:ShowUnreleased` on, when the plans list is read, then `file-cabinet-workbench` v1 is listed, paid at $15, area workshop, with `released: false`; given it off, then list, detail and configure answer as for an unknown id, and no announced identity for it remains.
2. **ST-01.AC2** Given the plan detail, then its inputs are exactly requirement 4's keys, groups, types, labels, defaults, ranges, steps and visibility, and the schema passes the EP-Plan-Engine ST-04 self-check at startup.
3. **ST-01.AC3** Given each golden case, when configured, then `outcome`, `unitWidth`, `overallLength`, `overallDepth`, `counterHeight`, `cabinetCount` and (when present) `sawShelfSurface` equal the expected values exactly.
4. **ST-01.AC4** Given each golden case, then grouping `cut` parts by part number gives exactly `expected.cutList` (letter, part number, name, stock, quantity, length, width, thickness), and grouping `reference` parts by group gives `expected.reference`.
5. **ST-01.AC5** Given each golden case, then the result passes `PlanResultChecker`, including the CR-22 letter check and the CR-23 sheet check, and every plywood and hardboard part's thickness equals its stock's real thickness.
6. **ST-01.AC6** Given FC-GC-01, then no two cut parts overlap; no cut part overlaps a reference part; each cabinet's body is 1/16 in from its bay's left edge and at least 1/16 from its right edge, at most 1/8 in the last bay (a bay runs between the faces of the sides and strips), and at least 1/4 and under 5/16 below the box top; every strip's top is at most 1/32 below the box top; every foot stands on Y 0; the front band's top is level with the hardboard's top; and the saw table's top is at `counterHeight` within 1/16.
7. **ST-01.AC7** Given FC-GC-01 with `sawDrop` changed to 5, then the saw table's top is still at `counterHeight` within 1/16 and the cleats move down by 1 1/4.
8. **ST-01.AC8** Given FC-GC-02 (one unit), then there are no `u2-`, `station-`, `saw-` or `vac-` parts, and every part id is also in FC-GC-01; given FC-GC-03 (two cabinets), then every part id is also in FC-GC-02.
9. **ST-01.AC9** Given FC-GC-03 (box 31 15/16 wide), then each unit has 4 feet; given FC-GC-02 (box 47 1/2 wide), then 6.
10. **ST-01.AC10** Given FC-GC-04 (box 49 3/4 wide), then the outcome is `ok` with no validation messages, and the box top passes the sheet check with its length along the sheet's 96 side.
11. **ST-01.AC11** Given every cut part in every golden case, then its explode offset equals requirement 7's row; given every reference part, then requirement 8's.
12. **ST-01.AC12** Given FC-GC-01, then every cabinet has a `-drawer` box and all six share part number `Q-01`, exactly the first unit's first cabinet's file drawer front, pull and box name the slide `drawer`, axis Z, open distance `0.62 × cabinetDepth`, and the lock's top is 1/2 below its cabinet's top; given every golden case, then no other part names a slide or pivot and no reference part has a Z below 0.
13. **ST-01.AC13** Given a layout other than `two-units-saw`, when configured with `stationWidth` and `sawDrop` sent, then neither appears in the normalized inputs.
14. **ST-01.AC14** Given each validation check called directly with sizes outside the input ranges (a box top too big for a sheet, a 1x2 band longer than the longest `1x2`, a cleat below the side's bottom), then it returns `SHEET_PART_TOO_BIG`, `BOARD_TOO_LONG` or `SAW_SHELF_TOO_LOW` with requirement 5's input key, in requirement 5's order, and no parts; given FC-GC-05 and FC-GC-06 (every input at its minimum and maximum), then the outcome is `ok` with no validation messages (FC-D36).
15. **ST-01.AC15** Given the seeded reference data, then `4x4` and `1x2` are present with kind `board`, requirement 3's sizes and an 8 ft length, and the plan reads them from the stock.
16. **ST-01.AC16** Given FC-GC-01, then the steps are requirement 12's seven titles in order and every part's step exists; given FC-GC-02, the first five.
17. **ST-01.AC17** Given every golden case, then every cut part's length and width is a whole number of sixteenths.
18. **ST-01.AC18** Given FC-GC-07, then the notices are exactly its `expected.notices` (cabinet width clamped to 18, saw drop clamped to 2) and the build is FC-GC-01's at those values.
19. **ST-01.AC19** Given the plan detail, then `commonSizes` and `showcase` are requirement 15's, in order, and each configures with no validation error.

## Questions
None. Robert may still overturn any Claude's call in decisions.md at review.

## Implementation notes
(filled in by the build agent)

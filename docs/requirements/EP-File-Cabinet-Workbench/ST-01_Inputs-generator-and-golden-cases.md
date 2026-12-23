# ST-01: File cabinet workbench inputs, parts and golden cases

| Field | Value |
|---|---|
| Epic | EP-File-Cabinet-Workbench |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Size | L |
| Depends on | EP-Plan-Engine CR-10, CR-20, CR-22, CR-23, CR-24, CR-26, CR-30, CR-31, EP-Builds-and-Guide ST-06; EP-Cut-Optimizer ST-02; EP-Plan-Engine CR-37 (the `4x4` and `1x2` rows and the hardware rows with prices); EP-Paid-Plans ST-01 (the paid lock, so the plan can be released live, PA-D12); the epic's calls of 2026-12-15 (FC-D25) and the dev review answers (FC-D26 to FC-D37) |
| Design refs | [decisions.md](decisions.md) FC-D1 to FC-D19, FC-D26 to FC-D28, FC-D33, FC-D34, FC-D36, FC-D38 to FC-D52; [golden-cases.json](golden-cases.json); EP-Tote-Wall ST-01 and ST-02 (the shape this follows) |

## Intent
To put the file cabinet workbench on the engine with its inputs, checks and every part, so the user can size a plywood box around the desk cabinets they already own and see the whole bench, because the cut list, sheet count, 3D model and build steps (ST-02) are all derived from these parts.

## Definition of done
This story is complete when the system registers `file-cabinet-workbench` v1, describes its inputs, blocks builds that can't be cut, and returns every part with its letter, stock, position and explode offset, matching every golden case exactly.

## Verified when
1. The plan is live and paid, so it is released in production with 0.6.0 (EP-Paid-Plans PA-D12): with `Plans:ShowUnreleased` off or on, the plans list shows "File cabinet workbench" with `released: true`, and the paid lock (EP-Paid-Plans ST-01) shapes what an unpaid device gets.
2. Configuring with no inputs returns two units of three 15 × 19 × 27 1/2 cabinets with the miter saw station: a counter 128 long, 24 11/16 deep and 37 1/16 high (37 1/32 exactly, rounded up to the 1/16 per FC-D51; golden case FC-GC-01, at 23/32 plywood).
3. In the 3D model, each cabinet sits in its own bay with a little room each side and above, strips stand at the front and the back of each gap, the base stands 3 in back from the box front, and the miter saw's table lands level with the counter.

## Requirements
1. **Folder.** The plan lives in its own folder, `Plans.Core/Plans/FileCabinetWorkbench/`. Nothing workbench specific goes anywhere else except its registration line and tests.
2. **Identity** per FC-D1. Registering the generator removes the announced `file-cabinet-workbench` identity (CR-20 Req 3); update `AnnouncedPlansApiTests`, which lists it today.
3. **Stock.** Parts use `birch-plywood-3-4` (3/4 birch plywood, 23/32, FC-D43), `mdf-3-4` (3/4), `laminate` (1/16), `2x4`, `4x4` and `1x2`. The `birch-plywood-3-4`, `mdf-3-4`, `laminate`, `4x4` and `1x2` rows come from EP-Plan-Engine CR-37 (FC-D17); this story adds no seed row. Every thickness, width and longest length is read from the stock, never hard-coded (FC-D4).
4. **Inputs** (labels and help are drafts Robert may edit; defaults and ranges are FC-D25's):

   | Key | Group | Type | Label | Default | Range, step | Shown when | Help |
   |---|---|---|---|---|---|---|---|
   | `cabinetWidth` | Your cabinets | number, in | Cabinet width | 15 | 12 to 18, 1/16 | always | Measure one cabinet at its widest point. |
   | `cabinetDepth` | Your cabinets | number, in | Cabinet depth | 19 | 18 to 30, 1/16 | always | Back to front, without the drawer pulls. |
   | `cabinetHeight` | Your cabinets | number, in | Cabinet height | 27.5 | 24 to 30, 1/16 | always | Floor to the top of the cabinet. |
   | `cabinetsPerUnit` | Your cabinets | count | Cabinets per unit | 3 | 1 to 7, 1 | always | As many as fit an 8 ft sheet: the plan tells you when yours are too many (FC-D47). |
   | `layout` | Layout | choice | Layout | `two-units-saw` | `one-unit` "One box", `two-units-saw` "Two boxes with a miter saw station" (FC-D49: no saw, one continuous box) | always | |
   | `baseHeight` | Base | number, in | Base height | 7 | 3.5 to 10, 1/4 | always | How high the base lifts the boxes. At 3 1/2 the 2x4 frame sits on the floor and needs no feet. |
   | `stationWidth` | Miter saw station | number, in | Station width | 30 | 24 to 36, 1/16 | `layout=two-units-saw` | Clear space between the units for the saw, with the shop vac below. |
   | `sawDrop` | Miter saw station | number, in | Saw drop | 3.75 | 2 to 6, 1/16 | `layout=two-units-saw` | Measure your saw from the bottom of its base to the top of its table. |

5. **Validation** returns, in this order, every message that applies, as data (PE-D14), one message per code and input key naming every part it covers by letter and name (the golden cases list the letters as `parts`), sizes from the formulas in FC-D7, FC-D10, FC-D43 and FC-D44: The base rails of this plan are limited to 8 ft (96 in) for `BOARD_TOO_LONG`, even though the shared 2x4 stock goes longer; the longest-stock check stays too (FC-D54).
   1. `SHEET_PART_TOO_BIG` error when any sheet part's face doesn't fit its sheet either way round (FC-D9, CR-23 Req 5). The message names the part by its letter and name. Input key: `cabinetDepth` when the part's depth is what doesn't fit; otherwise `stationWidth` for the saw shelf and its laminate, `cabinetHeight` for a side or strip, `cabinetsPerUnit` for a bottom, top, MDF top or laminate top.
   2. `BOARD_TOO_LONG` error when a board part is longer than the longest length of its stock. Input key: `stationWidth` for the saw shelf band, `cabinetDepth` for a cross piece, cleat or end trim, otherwise `cabinetsPerUnit`.
   3. `SAW_SHELF_TOO_LOW` error, `two-units-saw` only, when a cleat's bottom (`shelf Y − R`) would be below the side's bottom (`bT`). Input key `sawDrop`.

   When an error fires, no parts are generated. If Robert's ranges make a check impossible to reach, keep it and prove it with a unit test on the check itself.
6. **Geometry** in one internal helper (e.g. `FileCabinetWorkbenchGeometry`) used by both validation and generation, per FC-D7, FC-D8 and FC-D10, with FC-D26's rounding: box depth `D = max(cd, 23 15/16)` (FC-D43), base height `bT = baseHeight` and base depth `Bd = D − K` with toe kick `K = 3` (FC-D44), `W = up16((n + 1)·P + n·sw)`, side height `hs = up16(P + ch + a)`, strip length `ls = down16(hs − P)`, side top `sT = bT + hs`, `H = sT + P + Tm + Tl` (exact, not rounded; the summary rounds it up, requirement 13), unit start `x0` and overall length per FC-D7, and the counter length `Lt = W + 2·bt` with `split = Lt > 96` and `half = up16(Lt / 2)` (FC-D49). Rounding uses one helper with the PE-D5 grid of 1/16; never round a thickness or a position.
7. **Cut parts**, role `cut`, letters FC-D15, part numbers FC-D16. Sheet parts follow FC-D18 for which face side is length. `x0` is the unit's box's left end (FC-D7: `bt` for the first unit); `xa = bt + W`, `xb = bt + W + G`; `tY = sT + P + Tm` (the MDF's top, which the trim's top meets); `shY = bT + cline` with `cline = down16(hs + P − sd)` = the saw shelf's bottom and the cleats' top (FC-D10, FC-D43); `ss = shY + Tm + Tl` = the saw shelf surface. Every `D` below is the box depth, not the cabinet depth `cd`.

   | Letter | Part, number | Stock | Per | Size (length × width × thickness, or face) | Min corner (X, Y, Z) | Explode (X, Y, Z) |
   |---|---|---|---|---|---|---|
   | A | Box side `S-01` | birch-plywood-3-4 | unit × 2 | face `hs` along Y by `D` along Z, `P` along X | left `(x0, bT, 0)`, right `(x0 + W − P, bT, 0)` | left (−10, 2, 0), right (10, 2, 0) |
   | B | Box bottom `B-01` | birch-plywood-3-4 | unit | face `(W − 2P)` along X by `D` along Z, `P` along Y | `(x0 + P, bT, 0)` | (0, 2, 0) |
   | C | Box top `T-01` | birch-plywood-3-4 | unit | face `W` along X by `D` along Z, `P` along Y | `(x0, sT, 0)` | (0, 10, 0) |
   | D | Strip between cabinets `P-01` | birch-plywood-3-4 | unit × 2(n − 1): a front and a back strip at each gap (FC-D27) | face `ls` along Y by `s` along Z, `P` along X | front `(strip X, bT + P, D − s)` (flush with the box front, FC-D55), back `(strip X, bT + P, 0)` | front (0, 0, 10), back (0, 0, −10) |
   | E | Saw shelf `L-01` | mdf-3-4 | station | face `G` along X by `D` along Z, `Tm` along Y, cut from the MDF sheet's offcut (FC-D43) | `(xa, shY, 0)` | (0, 8, 0) |
   | F | Laminate top `LA-01` | laminate. The halves are listed and modelled at finished length, so they differ when `Lt` does not halve to 1/16: left `up16(Lt / 2)`, right `Lt` less the left (FC-D54) | unit; × 2 when `split` | face `Lt` along X by `D + bt` along Z, `Tl` along Y (covers the MDF and the trim, FC-D38). When `split`, two halves named "Laminate top, half": the left `half` long from `x0 − bt`, the right from there to `x0 + W + bt` (FC-D49) | `(x0 − bt, tY, 0)`; right half `(x0 − bt + half, tY, 0)` | (0, 18, 0); halves (−4, 18, 0) and (4, 18, 0) |
   | G | Saw shelf laminate `LA-02` | laminate | station | face `G` by `D + bt`, `Tl` along Y (covers the shelf and its band) | `(xa, shY + Tm, 0)` | (0, 12, 0) |
   | H | Base rail `R-01` | 2x4 | unit × 2 | `W` along X × `R` along Y × `t2` along Z | back `(x0, bT − R, 0)`, front `(x0, bT − R, Bd − t2)`: the frame stops `K` short of the box front (FC-D44) | back (0, −3, −8), front (0, −3, 8) |
   | J | Cross piece `X-01` | 2x4 | unit × (n + 1) | `Bd − 2·t2` along Z × `R` along Y × `t2` along X | left `(x0, bT − R, t2)`; under strip k `(strip k X + P/2 − t2/2, bT − R, t2)`; right `(x0 + W − t2, bT − R, t2)` | (0, −3, 0) |
   | K | Saw shelf cleat `C-01` | 2x4 | station × 2 | `D` along Z × `R` along Y × `t2` along X | left `(xa, shY − R, 0)`, right `(xb − t2, shY − R, 0)` | left (−4, 0, 0), right (4, 0, 0) |
   | L | Foot `F-01` | 4x4 | unit × 4, or unit × 6 when `W > 72` (FC-D52); none when `bT = R` (FC-D44) | `bT` along Y × `F` × `F` (FC-D40) | in the frame's four inside corners: X at `x0 + t2` and `x0 + W − t2 − F`; Z at `t2` and `Bd − t2 − F`; Y 0. When `W > 72`, a middle pair at X `xc + t2`, where `xc` is cross piece `n div 2`'s X (strip `n div 2`'s X `+ P/2 − t2/2`), same Z (ids `-foot-mid-back`, `-foot-mid-front`) | (0, −6, 0) |
   | M | Front trim `N-01` | 1x2. Halves at finished length, as F (FC-D54) | unit; × 2 when `split` | `Lt` along X × `bw` along Y × `bt` along Z, both ends mitered 45 degrees (a 45 degree bevel on each mitered end, listed as "Bevel", CR-29; not a clip, FC-D55), long points at the outer face. When `split`, two halves named "Front trim, half", split as F, each mitered at its outer end and square where they meet (FC-D49) | `(x0 − bt, tY − bw, D)`; right half `(x0 − bt + half, tY − bw, D)` | (0, 13, 8); halves (−4, 13, 8) and (4, 13, 8) |
   | N | Saw shelf band `N-02` | 1x2 | station | `G` along X × `bw` along Y × `bt` along Z, square ends | `(xa, shY + Tm − bw, D)` | (0, 10, 8) |
   | Q | MDF top `MD-01` | mdf-3-4 | unit | face `W` along X by `D` along Z, `Tm` along Y | `(x0, sT + P, 0)` | (0, 15, 0) |
   | T | End trim `N-03` | 1x2 | unit × 2 | `D + bt` along Z × `bw` along Y × `bt` along X, front end mitered 45 degrees (as M), back end square | left `(x0 − bt, tY − bw, 0)`, right `(x0 + W, tY − bw, 0)` | left (−8, 13, 0), right (8, 13, 0) |

   Miter saw station parts exist only for `two-units-saw`. If two kinds come out identical, FC-D16 applies (M and T never do: their cuts differ from N's).
8. **Reference parts**, role `reference`, no letter, each a `Group` of boxes (EP-Plan-Engine CR-30: `Box` unless a row says `Cylinder`; the concept's rounded boxes are plain boxes):
   - **Cabinet `Q-01`**, stock `file-cabinet`, one per cabinet, at X per FC-D7, Y `bT + P`, Z `D − cd` (front flush with the box front, FC-D43); explode (0, 0, 0). Offsets below are from the cabinet's min. Boxes, with `fh` = drawer front height (5 3/4, 5 3/4, then the file drawer `ch − 2 − 11 1/2 − 1/2`), fronts from the top: the first front's top is 1 1/4 below the cabinet top, and each next front's top is 1/4 below the one above it:
     - body: `cw × ch × (cd − 0.15)` at the cabinet's min;
     - three drawer fronts: `(cw − 0.8) × fh × 0.15`, X + 0.4, Z `cd − 0.15`;
     - three pulls: `pw × 0.55 × 0.6` with `pw = min(5, 0.34·cw)`, centered on the cabinet, top 1.05 below the front's top, Z `cd`;
     - lock: `Cylinder` along Z, `0.75 × 0.75 × 0.35`, at X `cw − 2.1`, Y `ch − 1.25`, Z `cd − 0.15` from the cabinet's min, so its top is 1/2 below the cabinet top and clear of the front trim (FC-D33);
     - on every cabinet: the file drawer's box, `(cw − 1.8) × (fh − 1.6) × (cd − 1.65)` at X + 0.9, Y front bottom + 0.6, Z 1.5, so every cabinet is the same object and keeps one part number (FC-D33).
   - **Miter saw `M-01`**, stock `miter-saw`, `two-units-saw` only; explode (0, 10, 0). With `cx = xa + G/2`, `zs = max(0, D − 18.5)` (never behind the build, FC-D33), `zc = zs + 10`, `lift = sd − 3.75` (FC-D11): base `20 × (sd − 0.5) × 17` at `(cx − 10, ss, zs)`; table `Cylinder` along Y `13 × 0.5 × 13` at `(cx − 6.5, ss + sd − 0.5, zc − 6.5)`; fence `(G + 12) × 3.25 × 0.75` at `(xa − 6, H, zc − 7.75)`, resting on both counters (FC-D42); post `3.5 × 12 × 2.25` at `(cx − 1.75, ss + 3.25 + lift, zs)`; arm `2.5 × 2 × 9.5` at `(cx − 1.25, ss + 13.25 + lift, zs + 2.25)`; blade `Cylinder` along X `0.12 × 10 × 10` at `(cx − 0.06, ss + 4.5 + lift, zs + 6.25)`; guard `Cylinder` along X `2.5 × 5.5 × 5.5` at `(cx − 1.25, ss + 8.25 + lift, zs + 5.75)`; motor `Cylinder` along X `4.5 × 4 × 4` at `(cx + 1.25, ss + 11.5 + lift, zs + 4.25)`; handle `2 × 3 × 1.5` at `(cx − 1, ss + 15.25 + lift, zs + 8.5)`. So the table's top is always at `ss + sd = H`.
   - **Shop vac `V-01`**, stock `shop-vac`, `two-units-saw` only; explode (0, 0, 14). With `zc = D/2 + 1`: drum `Cylinder` along Y `15 × 17 × 15` at `(cx − 7.5, 0, zc − 7.5)`; head `Cylinder` along Y `15.5 × 5.5 × 15.5` at `(cx − 7.75, 17, zc − 7.75)`; handle `6 × 1.5 × 1.5` at `(cx − 3, 22.5, zc − 0.75)`.
9. **Ids**, stable across resizes (units `u1`, `u2`; 1-based): `u1-side-left`, `u1-side-right`, `u1-bottom`, `u1-top`, `u1-strip-front-1` …, `u1-strip-back-1` …, `u1-mdf`, `u1-laminate` (`u1-laminate-1` and `-2` when split), `u1-trim-front` (`-1` and `-2` when split), `u1-trim-left`, `u1-trim-right`, `u1-rail-back`, `u1-rail-front`, `u1-cross-left`, `u1-cross-1` … (under strip k), `u1-cross-right`, `u1-foot-left-back`, `u1-foot-mid-back`, `u1-foot-right-front` (and so on), `u1-cabinet-1` … (its boxes `u1-cabinet-1-body`, `-front-1` … `-front-3`, `-pull-1` …, `-lock`, `-drawer`); `station-cleat-left`, `station-cleat-right`, `station-shelf`, `station-laminate`, `station-band`; `saw-base` … `saw-handle`; `vac-drum`, `vac-head`, `vac-handle`.
10. **Drawer slide** per FC-D14 (EP-Plan-Engine CR-31): one slide `drawer`, axis Z, open distance `0.62·cd`; only the first unit's first cabinet's file drawer front, pull and box name it, though every cabinet has the same boxes. The model is generated closed.
11. **Explode offsets** per the tables above (EP-Builds-and-Guide ST-06).
12. **Steps (temporary).** Until ST-02, the plan returns the concept's broad steps, titles only, no phases (CR-21 Req 10): "Build the base" (feet, rails, cross pieces), "Fit the bottom and sides" (bottom, sides, strips), "Slide in the cabinets", "Screw down the top", "Add the counter top" (MDF, trim, laminate), then for `two-units-saw` "Build the saw shelf" (cleats, shelf, its band and laminate) and "Set the saw and vac". No hardware yet.
13. **Summary:** `overallLength` (in, headline, "Long"), `cabinetCount` (count, headline, "Cabinets"), `counterHeight` (in, "High"; `H` rounded up to the 1/16, and `sawShelfSurface` the same, FC-D51), `overallDepth` (in, "Deep"), `unitWidth` (in, "Each box"). Labels are drafts.
14. **Golden cases.** Tests load [golden-cases.json](golden-cases.json); never copy values into test code. ST-01's tests check each case's outcome, summary, cut list, reference counts and notices; `steps` past the temporary seven, `hardware` and `stepDetails` belong to ST-02.
15. **Common sizes and showcase builds** per FC-D34: `CommonSizes` (CR-26) "2 cabinets" `{layout: one-unit, cabinetsPerUnit: 2}`, "3 cabinets" `{layout: one-unit, cabinetsPerUnit: 3}`, "6 cabinets" `{layout: one-unit, cabinetsPerUnit: 6}`, "6 cabinets and a saw" `{layout: two-units-saw, cabinetsPerUnit: 3}`, in that order; each sets only those two inputs. `Showcase` (CR-10): "3 cabinets" (FC-GC-02's inputs), "6 cabinets" (FC-GC-10's inputs), "Miter saw station" (FC-GC-01's inputs).
16. Not in this story: hardware, phases, captions, step views (ST-02); sheet and board counts (EP-Cut-Optimizer computes them); any `web/` change.

## Assumptions
- EP-Plan-Engine CR-10, CR-20, CR-22, CR-23, CR-24 and CR-26 are released (0.5 and earlier); EP-Plan-Engine CR-30, CR-31, EP-Builds-and-Guide ST-06 and EP-Cut-Optimizer ST-02 (all 0.6) are merged into `release/0.6.0`.
- The golden cases are computed at 23/32 plywood with FC-D26's rounding (2026-12-16). They are proposed until Robert confirms them at review.
- EP-Plan-Engine CR-37 is merged first, so `4x4`, `1x2` and every hardware code ST-02 uses has a price row.
- The default build is Robert's own bench: his cabinets, 15 × 19 × 27 1/2 in (FC-D43).

## Acceptance criteria
1. **ST-01.AC1** Given `Plans:ShowUnreleased` off, when the plans list is read, then `file-cabinet-workbench` v1 is listed, paid at $15, area workshop, with `released: true` (PA-D12), and no announced identity for it remains.
2. **ST-01.AC2** Given the plan detail, then its inputs are exactly requirement 4's keys, groups, types, labels, defaults, ranges, steps and visibility, and the schema passes the EP-Plan-Engine ST-04 self-check at startup.
3. **ST-01.AC3** Given each golden case, when configured, then `outcome`, `unitWidth`, `overallLength`, `overallDepth`, `counterHeight`, `cabinetCount` and (when present) `sawShelfSurface` equal the expected values exactly (`counterHeight` and `sawShelfSurface` rounded up to the 1/16, FC-D51).
4. **ST-01.AC4** Given each golden case, then grouping `cut` parts by part number gives exactly `expected.cutList` (letter, part number, name, stock, quantity, length, width, thickness), and grouping `reference` parts by group gives `expected.reference`.
5. **ST-01.AC5** Given each golden case, then the result passes `PlanResultChecker`, including the CR-22 letter check and the CR-23 sheet check, and every plywood, MDF and laminate part's thickness equals its stock's thickness.
6. **ST-01.AC6** Given FC-GC-01, then no two cut parts overlap; no cut part overlaps a reference part; each cabinet's body is 1/16 in from its bay's left edge and at least 1/16 from its right edge, at most 1/8 in the last bay (a bay runs between the faces of the sides and strips), and at least 1/4 and under 5/16 below the box top; every strip's top is at most 1/32 below the box top; every foot stands on Y 0 with its top level with the frame's top, inside the frame; the frame's front face is 3 in behind the box's front; every cabinet's front is flush with the box front; the trims' tops are level with the MDF's top, and the laminate covers the MDF and the trims exactly; and the saw table's top is at `counterHeight` within 1/16.
7. **ST-01.AC7** Given FC-GC-01 with `sawDrop` changed to 5, then the saw table's top is still at `counterHeight` within 1/16 and the cleats move down by 1 1/4; the saw's fence rests on both counters.
8. **ST-01.AC8** Given FC-GC-02 (one unit), then there are no `u2-`, `station-`, `saw-` or `vac-` parts, and every part id is also in FC-GC-01; given FC-GC-03 (two cabinets), then every part id is also in FC-GC-02.
9. **ST-01.AC9** Given FC-GC-03 (box 32 7/16 wide), then each unit has 4 feet; given FC-GC-02 (box 48 1/4 wide), then 4 (FC-D8); given FC-GC-10 (box 95 13/16 wide), then 6, the middle pair against the fourth cross piece (FC-D52); given FC-GC-09 (base height 3 1/2), then none, and the rails stand on Y 0.
10. **ST-01.AC10** Given FC-GC-04 (box 49 3/4 wide), then the outcome is `ok` with no validation messages, and the box top passes the sheet check with its length along the sheet's 96 side.
11. **ST-01.AC11** Given every cut part in every golden case, then its explode offset equals requirement 7's row; given every reference part, then requirement 8's.
12. **ST-01.AC12** Given FC-GC-01, then every cabinet has a `-drawer` box and all six share part number `Q-01`, exactly the first unit's first cabinet's file drawer front, pull and box name the slide `drawer`, axis Z, open distance `0.62 × cabinetDepth`, and the lock's top is 1/2 below its cabinet's top; given every golden case, then no other part names a slide or pivot and no reference part has a Z below 0.
13. **ST-01.AC13** Given a layout other than `two-units-saw`, when configured with `stationWidth` and `sawDrop` sent, then neither appears in the normalized inputs.
14. **ST-01.AC14** Given FC-GC-11 (seven 15 in cabinets in one box), then the outcome is `invalid` with exactly its `expected.validation` (`SHEET_PART_TOO_BIG` for the bottom B, top C and MDF top Q, and `BOARD_TOO_LONG` for the base rails H, all keyed `cabinetsPerUnit`) and no parts; given FC-GC-10 (six 15 in cabinets in one box), then the outcome is `ok` with no validation messages; given FC-GC-05 and FC-GC-06 (every input at its minimum, and the largest build of seven 12 in cabinets per unit), then the outcome is `ok` with no validation messages; given the saw shelf check called directly with a cleat below the side's bottom, then it returns `SAW_SHELF_TOO_LOW` keyed `sawDrop` (FC-D36).
15. **ST-01.AC15** Given the feet, the trims and the bands, then their size and longest length come from the `4x4` and `1x2` stock rows, never a constant (FC-D4).
16. **ST-01.AC16** Given FC-GC-01, then the steps are requirement 12's seven titles in order and every part's step exists; given FC-GC-02, the first five.
17. **ST-01.AC17** Given every golden case, then every cut part's length and width is a whole number of sixteenths.
18. **ST-01.AC18** Given FC-GC-07, then the notices are exactly its `expected.notices` (cabinet width clamped to 18, saw drop clamped to 2) and the build is FC-GC-01's at those values.
19. **ST-01.AC19** Given the plan detail, then `commonSizes` and `showcase` are requirement 15's, in order, and each configures with no validation error.

## Questions
None. Robert may still overturn any Claude's call in decisions.md at review.

## Implementation notes
**Built (#316).** `Plans.Core/Plans/FileCabinetWorkbench/` (inputs, geometry, generator, plan), one registration line in place of the announcement, and `FC-GC-10` updated to list the two laminate and trim halves separately (FC-D54).

**Choices the story left open.**
- The right halves are `LA-03` (letter U) and `N-04` (letter V). When the two halves are the same length they stay `LA-01` and `N-01`.
- Trim miters are 45 degree bevels (FC-D55), so the cut list says "Bevel".
- `SHEET_PART_TOO_BIG` and `BOARD_TOO_LONG` messages name each part as "Name (letter)".
- `sawShelfSurface` is also a summary value, labelled "Saw shelf" (draft). `cabinetCount` shows in the plan page's Holds cell.
- Orange (FC-D42): the saw's motor, arm and guard, and the vac's drum, with the cabinet pulls and locks in the same accent. Everything else is charcoal.
- Category stays "Storage", as the announcement had it. Build state is "first build" (EP-Plan-Engine CR-33 Req 9), so the price charged now is $7.50.

- `Includes` and `Caution` (CR-33 Req 9) were added in review with draft wording: the part and step counts, and three things to check before buying (own the cabinets, measure the largest, measure the saw). Edit freely.

**Not done.**
- At a 3 1/2 base, 24 in high cabinets and a 6 saw drop, the shop vac stand-in's handle reaches 13/16 into the saw shelf in the model. Built as requirement 8 says; no cut size changes.

**Tests.** `ST01_AC1` to `ST01_AC19` in `FileCabinetWorkbenchTests` (Core) and `FileCabinetWorkbenchApiTests` (API: AC1, AC19 detail, locked preview). Existing tests that expected the workbench to be only announced, or the tote wall to be the only plan listed, were updated.
19. **ST-01.AC19** Given FC-GC-10, then the laminate top and the front trim each come as two halves, `u1-laminate-1`, `-2` and `u1-trim-front-1`, `-2`, meeting at `x0 − bt + half`, over the middle strip; the laminate halves together cover the MDF and the trims exactly; and given FC-GC-02, then each is one piece.

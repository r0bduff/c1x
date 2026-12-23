# ST-01: Cold frame inputs, generator and golden cases

| Field | Value |
|---|---|
| Epic | EP-Cold-Frame |
| Type | Story |
| Agent | Back end |
| Release | 0.6.0 |
| Status | Tracked on the board |
| Depends on | Gate FR-G1; EP-Plan-Engine CR-21, CR-22, CR-23 (0.5); EP-Plan-Engine CR-29, CR-30, CR-31, CR-36, CR-37, EP-Builds-and-Guide ST-06 (0.6) |
| Design refs | [decisions.md](decisions.md) FR-D1 to FR-D18, FR-D20, FR-D21; [golden-cases.json](golden-cases.json); plan model draft 2 `c1x-research/cold-frame/plan-model/src/models/cold-frame-plan.js` (approved by Robert, 2026-12-17) |

## Intent
To put the cold frame raised bed on the engine with its inputs, checks and every part in place, lids closed on the slope and hinged to open, so the user can pick its length, roof panel length and back height in whole boards and whole panels, because the 3D model, cut list and build guide all come from this one output.

## Definition of done
This story is complete when configuring any valid cold frame returns every part with its letter, stock, size, finished shape, position, turn, pivot and exploded offset, the summary and the plain step titles, the blocked builds return their messages, and every golden case passes.

## Verified when
1. In UAT, `GET /api/v1/plans/cold-frame` lists lids, roof panels and back height.
2. The default build draws a 96 x 45 9/16 cedar box from the ground, 22 in tall at the front and 33 in at the back, with two lids meeting over a flat 2x4 rafter.
3. Opening the lids in the viewer swings each one up from the back wall to 60 degrees above level.

## Requirements
1. **Folder.** The plan lives in `Plans.Core/Plans/ColdFrame/`. No cold frame code anywhere else except its registration line and its tests (its stock and hardware rows are CR-37's).
2. **Identity** per FR-D20: id `cold-frame`, version 1, name "Cold frame raised bed", status Live, access Paid, price 10, area `garden-and-yard`, skill `beginner-plus`, category "Garden", time "One weekend", summary as FR-D20. As a live paid plan it is released in production with 0.6.0 (EP-Paid-Plans PA-D12); EP-Paid-Plans ST-01's lock decides what an unpaid visitor sees. Nothing in this story hides it.
3. **Stock.** The plan uses the rows EP-Plan-Engine CR-37 seeds: `cedar-1x6` (0.75 x 5.5, board, 8 ft), `cedar-2x2` (1.5 x 1.5, board, 8 ft), `cedar-2x4` (1.5 x 3.5, board, 8 ft), `cedar-1x2` (0.75 x 1.5, board, 8 ft), `poly-corrugated-6ft` and `poly-corrugated-8ft` (corrugated polycarbonate roof panel, sheet, 26 x 72 or 26 x 96, 0.5 thick over the ribs, glazing, ribs along the length), and the hardware codes in ST-02 requirement 3. Read every size from the stock specs, never hard-coded.
4. **Schema** per FR-D12. Labels and help:

   | Key | Type | Label | Help |
   |---|---|---|---|
   | `lids` | count 1 to 3, default 2 | Lids | Each lid adds 4 ft of length: 4, 8 or 12 ft. |
   | `panel` | choice `6` "6 ft panels", `8` "8 ft panels", default `8` | Roof panels | Each panel is cut in half to cover one lid. 8 ft panels make a deeper bed. |
   | `rise` | count 1 to 3, default 2 | Back height | Boards the back stands above the front. More boards make a steeper lid. |

5. **Geometry** in one internal helper (e.g. `ColdFrameGeometry`) that validation and generation both use: the symbols in decisions.md's header, solving the slope and depth together (the header's two lines, in double, then decimals to 6 places), the courses (FR-D3), each side board's finished outline (FR-D4), post and rafter sizes (FR-D5, FR-D6), lid sizes (FR-D7), joint centres and the splice (FR-D16).
6. **Validate** per FR-D13, in order; a blocking error returns no parts:
   1. `SLOPE_TOO_LOW` when the slope is under 7.1 degrees (input `rise`).
   2. `SLOPE_TOO_STEEP` when the slope is over 25 degrees (input `rise`).
7. **Parts** per FR-D14 to FR-D16, role `cut` unless stated:

   | Part (id) | Number, letter | Stock | Length x width x thickness | Pivot |
   |---|---|---|---|---|
   | Back corner post (`post-back-left`, `-right`) | P-01, A | cedar-2x2 | `f(2.25)` x 1.5 x 1.5 | none |
   | Front corner post (`post-front-left`, `-right`) | P-02, B | cedar-2x2 | 22 x 1.5 x 1.5 | none |
   | Back joint post (`post-joint-back-{j}`) | P-03, C | cedar-2x4 | `f(0.75) − r` to the long point x 3.5 x 1.5, top beveled at `s` | none |
   | Front joint post (`post-joint-front-{j}`) | P-04, D | cedar-2x4 | `f(D − 2.25) − r` to the long point x 3.5 x 1.5, top beveled at `s` | none |
   | Front board (`front-{c}-1`) | F-01, E | cedar-1x6 | `W − 1.5` (spliced: 94.5) x 5.5 x 0.75 | none |
   | Back board (`back-{c}-1`) | B-01, F | cedar-1x6 | `W` (spliced: 96) x 5.5 x 0.75 | none |
   | Side board (`side-left-{c}`, `-right`, c = 1 … 4) | S-01, G | cedar-1x6 | `D − 0.75` x 5.5 x 0.75 | none |
   | Side board cut to the slope (c = 5 … 4 + `k`) | S-02 H, S-03 J, S-04 K | cedar-1x6 | finished outline per FR-D4 and golden `outline` | none |
   | Short wall board (`front-{c}-2`, `back-{c}-2`, 12 ft only) | W-01, L | cedar-1x6 | 48 x 5.5 x 0.75 | none |
   | Rafter (`rafter-{j}`) | R-01, M | cedar-2x4 | `(D − 1.5)/cos s + 1.5·tan s` long point to long point, 3.5 wide, 1.5 thick, both ends beveled at `s`, parallel; turned `s` (see Turns) | none |
   | Lid end rail (`lid-{i}-rail-back`, `-front`) | L-01, N | cedar-2x2 | `w` x 1.5 x 1.5 | `lid-{i}` |
   | Lid stile (`lid-{i}-stile-{j}`, j = 1 … 3) | L-02, P | cedar-2x2 | `Ls − 3` x 1.5 x 1.5 | `lid-{i}` |
   | Lid middle rail (`lid-{i}-purlin-{j}`, j = 1, 2) | L-03, Q | cedar-2x2 | `(w − 4.5)/2` x 1.5 x 1.5 | `lid-{i}` |
   | Roof panel (`lid-{i}-panel-{j}`, j = 1, 2) | G-01, R | poly-corrugated-{`panel`}ft | `Ls` x 26 x 0.5, length along the ribs | `lid-{i}` |
   | Lid pull (`lid-{i}-pull`) | K-01, S | cedar-1x2 | 6 x 1.5 x 0.75 | `lid-{i}` |
   | Prop stick (`lid-{i}-prop`) | K-02, T | cedar-1x2 | 16 x 1.5 x 0.75, three notches (FR-D9) | none |
   | T-hinge (`lid-{i}-hinge-{h}-strap`, `-tee`), role Hardware, one Group per hinge | H-01 | hardware | strap 1 wide, from `yB − 4` to `H`, 0.08 thick; tee 3 x 1.25 x 0.08 | tee on `lid-{i}` |
   | Weatherstrip (`foam-front`, `foam-left`, `foam-right`, `foam-rafter-{j}-{s}`, two per rafter (CR-01)), role Hardware | H-02 | hardware | 3/8 wide, 1/4 thick, along each top edge | none |
   | Closure strip (`lid-{i}-closure-back`, `-front`), role Hardware | H-03 | hardware | 46.8 x 0.5 x 0.875 on top of each end rail | `lid-{i}` |
   | Garden soil (`soil`), role context | C-01 | none | (`W` − 1.5) x 10 x (`D` − 1.5) | none |

   **Turns** (EP-Plan-Engine CR-36). The rafters and every lid part are generated in place on the slope, front end down. Each carries one turn with run `cos s` and rise `sin s` (the sign makes the front end lower), and its `Min` is the turned part's bounding-box minimum, found by laying the part flat in its closed place at the hinge (FR-D16) and turning it `s` about the hinge line, X through (0, `H`, 0). Square-section parts are oriented so their cuts stay in the face plane (CR-36 req 3):
   - Rafters: length along Z, width (3.5) along X, thickness (1.5) along Y, turned about **width**; its parallel ends are CR-29 bevels across the end (`UMin` and `UMax`, long points on opposite faces).
   - Lid stiles: length along Z, turned about the axis across the frame (X).
   - Lid end rails, middle rails, pulls, closure strips and each hinge's tee leaf: length along X, turned about **length**. They carry no cuts.
   - Roof panels: length along Z, width along X, thickness along Y, turned about **width**. They carry no cuts (the screw holes are drilled in step 18, not modelled).
   - Joint posts: length along Y, width (3.5) along X, thickness (1.5) along Z, not turned; the top is a CR-29 bevel across the end, long point on its back face (z lowest).

   Side boards, joint posts and rafters carry their cuts (CR-29), so their finished outlines match the golden `outline` and cut notes. Steps per FR-D22: back posts and back boards 9, front posts and front boards 10, side boards 11, rafters 12, weatherstrip 15, lid frames 16, closure strips 17, panels 18, pulls and hinges 19, prop sticks and soil 20.
8. **Pivots** per FR-D10: one per lid, `lid-{i}`, axis X, origin (0, `H`, 0), rest pose closed (generated), open angle `−(60 + s)`.
9. **Exploded offsets** per FR-D17 on every part, and the default view direction (0.75, 0.55, 1).
10. **Summary** per FR-D18 and its glance facts. No load or snow rating.
11. **Steps.** Return FR-D22's steps with numbers and titles only, each listing the part numbers it installs; a one-lid build leaves out "Cut the rafters" and "Fit the rafters" and renumbers. Words, hardware and views are ST-02.
12. **Showcase presets** per FR-D21.
13. **Output order:** parts grouped by step, then by id; deterministic across calls.
14. Not in this story: step words, hardware lines and plan content (ST-02); any `web/` change; drawing the panel's ribs; cutting diagrams and board or panel counts (EP-Cut-Optimizer).

## Assumptions
- EP-Plan-Engine CR-21, CR-22, CR-23 and CR-25 (0.5) are merged.
- The 0.6 engine cards are merged: CR-29 with the taper note, CR-30 with context parts and the Clear look, CR-31 single pivots generated in the rest pose, CR-36 turn about any axis, CR-37 stock rows (with this plan's draft 2 rows), and EP-Builds-and-Guide ST-06.
- Gate FR-G1 has passed.

## Acceptance criteria
1. **ST-01.AC1** Given the plans list, then `cold-frame` v1 appears with status Live, Paid, $10, `garden-and-yard` and `beginner-plus`, the same way as the other live paid plans (released once EP-Paid-Plans ST-01 is in, PA-D12).
2. **ST-01.AC2** Given the plan detail, then the schema matches FR-D12 (keys, groups, types, ranges, options, defaults) and the labels and help in requirement 4, and it passes the EP-Plan-Engine ST-04 self-check.
3. **ST-01.AC3** Given every golden case, when configured, then `outcome` and the validation messages (severity, code, input key) equal `expected`; FR-GC-07 and FR-GC-08 return no parts.
4. **ST-01.AC4** Given every `ok` case, when the `cut` parts are grouped by part number, then each group's letter, stock, quantity, length, width and thickness equal `expected.cutList` within 0.001.
5. **ST-01.AC5** Given every `ok` case, then each shaped side board's finished outline equals its `outline` within 0.001, and each part's cut note equals its `cutNote`.
6. **ST-01.AC6** Given every `ok` case, then the course counts, slope, hinge height, lid length, drip along the slope, joint centres, splice and panel cover equal `expected.checks`.
7. **ST-01.AC7** Given every `ok` case closed, then every lid's underside lies on the slope line within 0.01, its front bottom edge is at `checks.lidFrontBottomEdge`, and each lid edge that meets a joint lies 1 1/2 over its rafter.
8. **ST-01.AC8** Given every `ok` case turned to the open pose and to four poses between, then no lid part between z 0 and `D` is below the slope line, any lid part behind Z −0.1 is at or above the hinge line, and each lid stands at 60 degrees above level (plan tests, FR-D10).
9. **ST-01.AC9** Given every `ok` case, then the summary values equal `expected.summary` and `boardLength` is 8.
10. **ST-01.AC10** Given every `ok` case, then the result passes `PlanResultChecker`, the shared letter check (CR-22) and the sheet-fit check (CR-23); every roof panel piece is half its panel's length, with its length along the ribs, and two pieces fit inside each lid frame (46.8 cover within `w`).
11. **ST-01.AC11** Given FR-GC-01, then every part's exploded offset equals FR-D17.
12. **ST-01.AC12** Given FR-GC-02 (one lid) and FR-GC-01 (two lids), then the shared parts keep their letters, and the one-lid frame has no C, D or M; given FR-GC-04, then L appears and every wall board is 96 or shorter.
13. **ST-01.AC13** Given every `ok` case, then the step titles equal `checks.stepTitles` (20 with two or more lids, 18 with one).
14. **ST-01.AC14** Given the reference data, then the stock rows in requirement 3 are present with their kind and real sizes, and existing stock is unchanged.

## Questions
(none)

## Implementation notes
**Built.** `Plans.Core/Plans/ColdFrame/` (`ColdFrameV1`, `ColdFrameGeometry`, `ColdFrameGenerator`), registered in `AddPlans()`. Fourth in the plans list, first-build price (FR-D20: half price until built).

**Where it differs from the story.**
- The soil has **no step** (requirement 7 says step 20). The engine refuses a context part with a step (CR-30 requirement 4, and AC10's check), so it is shown all the time and step 20 lists only the prop sticks.
- Two summary units were missing from the engine for FR-D18: `degrees` and `cubic-feet`. Added with their display text and the regenerated API client.
- The shared letter check (`LetterCheck`, a test helper) treated hardware and context parts as needing letters. It now expects letters on cut parts only, as the engine does.

**Choices the story left open.**
- The engine has one context look (`wall`), so the soil uses it. The viewer draws all hardware as metal, so the foam and closure strips are not yet dark and light.
- Each hinge's T leaf is flush with the top of the back rail, which keeps it above the hinge line as the lid opens.
- Closure strips are centred on their end rails.

**Tests.** `ST01_AC1` in `ColdFrameApiTests`; `ST01_AC2` to `AC13` in `ColdFrameTests` (golden cases loaded by ID); `ST01_AC14` in `ColdFrameStockTests` (existing stock unchanged is `ZeroSixStockTests`, which needs Postgres and runs in CI).

**Not done** (ST-02): step words, hardware lines, plan content.

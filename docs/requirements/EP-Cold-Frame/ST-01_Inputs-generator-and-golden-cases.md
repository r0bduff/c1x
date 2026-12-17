# ST-01: Cold frame inputs, generator and golden cases

| Field | Value |
|---|---|
| Epic | EP-Cold-Frame |
| Type | Story |
| Agent | Back end |
| Release | 0.6.0 |
| Status | Tracked on the board |
| Depends on | Gate FR-G1; EP-Plan-Engine CR-21, CR-22, CR-23 (0.5); EP-Plan-Engine CR-29, CR-30, CR-31, CR-36, CR-37, EP-Builds-and-Guide ST-06 (0.6) |
| Design refs | [decisions.md](decisions.md) FR-D1 to FR-D18, FR-D20, FR-D21; [golden-cases.json](golden-cases.json); concept model `cold-frame.js` |

## Intent
To put the cold frame on the engine with its inputs, checks and every part in place, lids closed on the slope and hinged to open, so the user can size the frame to their raised bed and choose the slope and number of lids, because the 3D model, cut list and build guide all come from this one output.

## Definition of done
This story is complete when configuring any valid cold frame returns every part with its letter, stock, size, finished shape, position, turn, pivot and exploded offset, the summary and the plain step titles, the blocked builds return their messages, and every golden case passes.

## Verified when
1. With unreleased plans shown (UAT), `GET /api/v1/plans/cold-frame` lists bed length, bed width, lid slope and lids.
2. The default build draws a 96 x 48 cedar box on a bed, 11 in tall at the front and 28 1/2 in at the back, with two lids meeting over a rafter.
3. Opening the lids in the viewer swings each one up from the back wall to 60 degrees above level.

## Requirements
1. **Folder.** The plan lives in `Plans.Core/Plans/ColdFrame/`. No cold frame code anywhere else except its registration line and its tests (its stock and hardware rows are CR-37's).
2. **Identity** per FR-D20: id `cold-frame`, version 1, name "Cold frame for a raised bed", status Live, access Paid, price 10, area `garden-and-yard`, skill `beginner-plus`, category "Garden", time "One weekend", summary as FR-D20. EP-Plan-Engine CR-20 keeps it unreleased: not listed and a 404 on the live site, shown only with `Plans:ShowUnreleased`.
3. **Stock.** The plan uses the rows EP-Plan-Engine CR-37 seeds: `cedar-1x6` (0.75 x 5.5, board, 8 ft), `cedar-2x2` (1.5 x 1.5, board, 8 ft), `cedar-1x2` (0.75 x 1.5, board, 8 ft) and `polycarbonate-8mm` (8 mm twin-wall, sheet, 48 x 96 x 0.3125, glazing, flutes along the 96 in length), and the hardware codes in ST-02 requirement 3. Read every size from the stock specs, never hard-coded.
4. **Schema** per FR-D12. Labels and help:

   | Key | Label | Help |
   |---|---|---|
   | `length` | Bed length | Outside length of your raised bed. The frame matches it. |
   | `depth` | Bed width | Outside width of your bed, front to back. |
   | `slope` | Lid slope | Steeper lids catch more low winter sun and shed rain faster. |
   | `lids` | Lids | Each lid is one piece of polycarbonate, no wider than 48 in. |

5. **Geometry** in one internal helper (e.g. `ColdFrameGeometry`) that validation and generation both use: the symbols in decisions.md's header, the back courses and the shared top rule (FR-D3), each side board's finished outline (FR-D4), post and rafter sizes (FR-D5, FR-D6), lid sizes (FR-D7) and joint centres (FR-D16).
6. **Validate** per FR-D13, in order; a blocking error returns no parts:
   1. `LID_TOO_WIDE` when the lid width is over 48 (input `lids`).
   2. `LID_TOO_NARROW` when the lid width is under 18 (input `lids`).
7. **Parts** per FR-D14 to FR-D16, role `cut` unless stated:

   | Part (id) | Number, letter | Stock | Length x width x thickness | Pivot |
   |---|---|---|---|---|
   | Back corner post (`post-back-left`, `post-back-right`) | P-01, A | cedar-2x2 | `f(2.25) − y0` x 1.5 x 1.5 | none |
   | Front corner post (`post-front-left`, `post-front-right`) | P-02, B | cedar-2x2 | 11 x 1.5 x 1.5 | none |
   | Back joint post (`post-joint-back-{j}`) | P-03, C | cedar-2x2 | `f(0.75) − r − y0` to the long point, top mitered at `s` | none |
   | Front joint post (`post-joint-front-{j}`) | P-04, D | cedar-2x2 | `f(D − 2.25) − r − y0` to the long point, top mitered at `s` | none |
   | Front board (`front-1`, `front-2`) | F-01, E | cedar-1x6 | `W` x 5.5 x 0.75 | none |
   | Back board (`back-k`, full courses) | B-01, F | cedar-1x6 | `W` x 5.5 x 0.75 | none |
   | Back board, ripped (`back-{m−1}` when shared) | B-02, G | cedar-1x6 | `W` x course height x 0.75 | none |
   | Back board, top (`back-m`) | B-03, H | cedar-1x6 | `W` x course height x 0.75, top edge beveled at `s` | none |
   | Side board (`side-left-k`, `side-right-k`) | S-01 J (courses 1, 2); S-03 K to S-09 R (course 3 to 9) | cedar-1x6 | finished outline per FR-D4 and golden `outline` | none |
   | Rafter (`rafter-{j}`) | R-01, S | cedar-2x2 | `(D − 1.5)/cos s + 1.5·tan s` long point to long point, both ends mitered at `s`, parallel; turned `s` (see Turns below) | none |
   | Lid rail (`lid-{i}-rail-back`, `-front`) | L-01, T | cedar-2x2 | `w` x 1.5 x 1.5 | `lid-{i}` |
   | Lid stile (`lid-{i}-stile-{j}`) | L-02, U | cedar-2x2 | `Ls − 3` x 1.5 x 1.5 | `lid-{i}` |
   | Lid glazing (`lid-{i}-glazing`) | G-01, V | polycarbonate-8mm | `Ls` x `w` x 0.3125, length along the flutes | `lid-{i}` |
   | Lid pull (`lid-{i}-pull`) | K-01, W | cedar-1x2 | 6 x 1.5 x 0.75 | `lid-{i}` |
   | Prop stick (`lid-{i}-prop`) | K-02, X | cedar-1x2 | 16 x 1.5 x 0.75, three slots (FR-D9) | none |
   | T-strap hinge (`lid-{i}-hinge-{h}-strap`, `-tee`), role Hardware, one Group per hinge | H-01 | hardware | strap 1 x 4 x 0.06; tee 3 x 1.25 x 0.06 | tee on `lid-{i}` |
   | Raised bed (`bed-back`, `bed-front`, `bed-left`, `bed-right`), role context | C-01 | none | 1.5 thick, 9.25 tall, under the frame's outside edges | none |

   **Turns** (EP-Plan-Engine CR-36). The rafters and every lid part are generated in place on the slope, front end down. Each carries one turn with run `cos s` and rise `sin s` (the plan works both out as decimals; the sign makes the front end lower), and its `Min` is the turned part's bounding-box minimum, found by laying the part flat in its closed place at the hinge (FR-D16) and turning it `s` about the hinge line, X through (0, `H`, 0). Square 2x2 parts are oriented so their cuts stay in the face plane (CR-36 req 3):
   - Rafters and lid stiles: length along Z, width along Y, thickness along X, turned about **thickness** (the turn the engine already has); a rafter's mitered ends are clips in that face.
   - Lid rails, pulls and each hinge's tee leaf (on the back rail): length along X, turned about **length**. They carry no cuts.
   - Glazing: length along Z, width along X, thickness along Y, turned about **width**. They carry no cuts (the screw holes are drilled in step 18, not modelled).
   - Joint posts: length along Y, width along Z, thickness along X, not turned, so the mitered top is a clip in the face plane.

   Side boards, joint posts, rafters and the back top board carry their cuts (CR-29), so their finished outlines match the golden `outline` and cut notes. Steps per FR-D22: posts and back boards 9, front boards 10, side boards 11, rafters 12, lid frames 16, glazing 18, pulls and hinges 19, prop sticks 20. The bed has no step.
8. **Pivots** per FR-D10: one per lid, `lid-{i}`, axis X, origin (0, `H`, 0), rest pose closed (generated), open angle `−(60 + s)`.
9. **Exploded offsets** per FR-D17 on every part, and the default view direction (0.75, 0.55, 1).
10. **Summary** per FR-D18 and the glance facts Fits, Height, Lids and Glazing. No load or snow rating.
11. **Steps.** Return FR-D22's steps with numbers and titles only, each listing the part numbers it installs; a one-lid build leaves out "Cut the rafters" and "Fit the rafters" and renumbers. Words, hardware and views are ST-02.
12. **Showcase presets** per FR-D21.
13. **Output order:** parts grouped by step, then by id; deterministic across calls.
14. Not in this story: step words, hardware lines and plan content (ST-02); any `web/` change; cutting diagrams, board and sheet counts (EP-Cut-Optimizer).

## Assumptions
- EP-Plan-Engine CR-21, CR-22, CR-23 and CR-25 (0.5) are merged.
- The 0.6 engine cards are merged: CR-29 with the taper note, CR-30 with context parts and the Clear look, CR-31 single pivots generated in the rest pose, CR-36 turn about any axis, CR-37 stock rows, and EP-Builds-and-Guide ST-06.
- Gate FR-G1 has passed.

## Acceptance criteria
1. **ST-01.AC1** Given `Plans:ShowUnreleased` on, when the plans are listed, then `cold-frame` v1 appears as Paid, $10, `garden-and-yard`, `beginner-plus`, `released: false`; given it off, then it is not listed and `GET /api/v1/plans/cold-frame` is a 404.
2. **ST-01.AC2** Given the plan detail, then the schema matches FR-D12 (keys, groups, ranges, steps, defaults) and the labels and help in requirement 4, and it passes the EP-Plan-Engine ST-04 self-check.
3. **ST-01.AC3** Given every golden case, when configured, then `outcome` and the validation messages (severity, code, input key) equal `expected`; FR-GC-07 and FR-GC-08 return no parts.
4. **ST-01.AC4** Given every `ok` case, when the `cut` parts are grouped by part number, then each group's letter, stock, quantity, length, width and thickness equal `expected.cutList` within 0.001.
5. **ST-01.AC5** Given every `ok` case, then each shaped side board's finished outline equals its `outline` within 0.001, and each part's cut note equals its `cutNote`.
6. **ST-01.AC6** Given every `ok` case, then the back courses, the shared-top flag, the hinge height, the lid slope length, the drip past the front and the joint centres equal `expected.checks`.
7. **ST-01.AC7** Given every `ok` case closed, then every lid's underside lies on the slope line within 0.01, its front bottom edge is at `checks.lidFrontBottomEdge`, and each lid edge that meets a joint lies over its rafter by 5/8.
8. **ST-01.AC8** Given every `ok` case turned to the open pose, then no lid part is below the slope line, any lid part behind Z −0.1 is at or above the hinge line, and each lid stands at 60 degrees above level (plan tests, FR-D10).
9. **ST-01.AC9** Given every `ok` case, then the summary values equal `expected.summary` and `boardLength` is 8.
10. **ST-01.AC10** Given every `ok` case, then the result passes `PlanResultChecker`, the shared letter check (CR-22) and the sheet-fit check (CR-23); every glazing part fits a 48 x 96 sheet with its length along the flutes.
11. **ST-01.AC11** Given FR-GC-01, then every part's exploded offset equals FR-D17.
12. **ST-01.AC12** Given a 48 in, one-lid frame and a 96 in, two-lid frame at the same depth and slope, then the shared parts keep their letters, and the one-lid frame has no C, D or S.
13. **ST-01.AC13** Given FR-GC-01, then the steps are FR-D22's 20 titles in order; given FR-GC-02 (one lid), then 18.
14. **ST-01.AC14** Given the reference data, then the four stock rows in requirement 3 are present with their kind and real sizes, and existing stock is unchanged.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

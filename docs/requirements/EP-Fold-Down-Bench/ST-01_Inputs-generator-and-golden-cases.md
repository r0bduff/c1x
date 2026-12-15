# ST-01: Fold-down bench inputs, generator and golden cases

| Field | Value |
|---|---|
| Epic | EP-Fold-Down-Bench |
| Type | Story |
| Agent | Back end |
| Release | 0.6.0 |
| Status | Tracked on the board |
| Depends on | Gate FB-G1; EP-Plan-Engine CR-21, CR-22, CR-23 (0.5); EP-Plan-Engine CR-31, CR-32, CR-30, EP-Builds-and-Guide ST-06 (0.6) |
| Design refs | [decisions.md](decisions.md) FB-D1 to FB-D17, FB-D20, FB-D21; [golden-cases.json](golden-cases.json); concept model `fold-down-bench.js` |

## Intent
To put the fold-down wall workbench on the engine with its inputs, safety checks and every part in place, hinged so it folds, so the user can size the bench to their wall, studs and working height and see it fold flat, because the 3D model, cut list and build guide all come from this one output.

## Definition of done
This story is complete when configuring any valid fold-down bench returns every part with its letter, stock, size, position, pivot and exploded offset, the summary and the plain step titles, the invalid builds return their messages, and every golden case passes.

## Verified when
1. With unreleased plans shown (UAT), `GET /api/v1/plans/fold-down-bench` lists width, top depth, bench height, the wall inputs and an optional ceiling height.
2. The default build returns a 48 in ledger lagged at 3 studs, a top of 2 rails and 3 cross pieces under the plywood, 2 legs and a stretcher, and a latch block on the middle stud.
3. Folding the default build in the viewer swings the top up against the wall with the legs hanging straight down in front, standing 7 1/4 in off the wall (with the concept's plywood; see FB-D5).

## Requirements
1. **Folder.** The plan lives in its own folder, `Plans.Core/Plans/FoldDownBench/`. No fold-down bench code anywhere else except its registration line, its seed rows (requirement 3) and its tests.
2. **Identity** per FB-D20: id `fold-down-bench`, version 1, name "Fold-down wall workbench", status Live, access Paid, price 10, area `garage-and-home`, skill `intermediate`, category, time and summary as FB-D20. Because it is paid, EP-Plan-Engine CR-20 keeps it unreleased: not listed and a 404 on the live site, shown only with `Plans:ShowUnreleased`.
3. **Stock.** The plan uses `2x6`, `2x2`, `2x4` and `plywood-3-4`. `2x6` (1.5 x 5.5, kind board) and `2x2` (1.5 x 1.5, kind board) are not seeded yet: add them by an additive migration (PE-D12, PE-D18), lengths as Robert confirms (epic.md Q12). Read every thickness, width and length from the stock specs, never hard-coded.
4. **Schema** per FB-D7. Labels and help:

   | Key | Label | Help |
   |---|---|---|
   | `width` | Width | Length of the bench along the wall. |
   | `depth` | Top depth | How far the top reaches out from the wall. |
   | `height` | Bench height | Height of the work surface above the floor. |
   | wall inputs | as EP-Plan-Engine CR-32 labels them | first stud default 4 in this plan |
   | `ceilingHeight` | Ceiling height | Folded up, the top and latch block need this much room. |

5. **Geometry** in one internal helper (e.g. `FoldDownBenchGeometry`) that validation and generation both use, so they can never disagree. It holds every formula in FB-D4, FB-D6 and FB-D8, the stud centres, the latch stud, the folded height `H + D + 2` and the folded depth `z0 + topT + w4`.
6. **Validate** per FB-D9, in this order, every message that applies:
   1. Shared too-few-studs check (EP-Plan-Engine CR-32): fewer than 2 stud centres (FB-D8) is a blocking error. If it fires, skip the rest.
   2. Shared `CheckSizeLimit` on `overallWidth` against the free wall length (axis X, `WIDTH_EXCEEDED`).
   3. Shared `CheckSizeLimit` on the folded height against `ceilingHeight` (axis Y, `CEILING_EXCEEDED`), label "Folded height".
7. **Parts** per FB-D4, FB-D13 to FB-D15, role `cut` unless stated:

   | Part (id) | Number, letter | Stock | Length × width × thickness | Pivot |
   |---|---|---|---|---|
   | Ledger (`ledger`) | L-01, A | 2x6 | `W` × 5.5 × 1.5 | none |
   | Cleat (`cleat`) | C-01, B | 2x2 | `W` × 1.5 × 1.5 | none |
   | Top frame rail (`top-rail-back`, `top-rail-front`) | R-01, C | 2x4 | `W` × 3.5 × 1.5 | `top` |
   | Top frame cross piece (`cross-1` … `cross-n`) | X-01, D | 2x4 | `D − 7` × 3.5 × 1.5 | `top` |
   | Top (`top`) | P-01, E | plywood-3-4 | `W` × `D` × `p` | `top` |
   | Leg (`leg-left`, `leg-right`) | G-01, F | 2x4 | `Hb` × 3.5 × 1.5 | `legs` |
   | Leg stretcher (`stretcher`) | S-01, G | 2x4 | `W − 10` × 3.5 × 1.5 | `legs` |
   | Latch block (`latch`) | K-01, H | 2x4 | 5 × 3.5 × 1.5 | none |
   | Piano hinge leaves (`hinge-ledger`, `hinge-top`), role Hardware, one Group | H-01 | hardware | `W − 2` × 0.6 × 0.06 | `hinge-top` on `top` |
   | Lag screw heads (`lag-1` … `lag-k`), role Hardware, Cylinder | H-02 | hardware | 0.3 × 0.75 × 0.75 | none |
   | Studs (`stud-1` … `stud-k`), role reference | W-01 | `stud` | `D + 30` × 3.5 × 1.5 | none |

   Positions are FB-D4's (working pose). The step a part is installed in is FB-D18's: ledger and lag heads 6, cleat 7, top rails and cross pieces 9, top 10, hinge leaves 11, legs and stretcher 12, latch block 14. Studs are reference parts with no step.
8. **Pivots** per FB-D3: `top` (axis X, origin (0, `H`, `z0`), folded angle −90) and `legs` (axis X, origin (0, `Hb`, `legZ`), parent `top`, folded angle +90). The result is generated in the working pose.
9. **Exploded offsets** per FB-D16 on every part, and the plan's default view direction (0.62, 0.34, 1).
10. **Summary** per FB-D17. `loadLimit` carries FB-D12's value once Robert gives it; until then the story is not Ready (Assumptions).
11. **Steps.** Return the 15 steps of FB-D18 with their numbers and titles only, each listing the part numbers it installs. Phases, captions, checks, cautions, people, worked-on parts, hardware, the anchor flag and step views are ST-02.
12. **Showcase presets** per FB-D21.
13. **Output order:** parts grouped by step, then by id; deterministic across calls.
14. Not in this story: step words, hardware lines and fastener specs (ST-02); any `web/` change; cutting diagrams and board counts (EP-Cut-Optimizer).

## Assumptions
- EP-Plan-Engine CR-21, CR-22 and CR-23 (0.5) are merged: steps in phases, part letters, sheet stock with `plywood-3-4`.
- EP-Plan-Engine CR-31, CR-32, CR-30 and EP-Builds-and-Guide ST-06 (0.6) are merged, and their names (the wall input keys, the too-few-studs code, the load limit unit) are known.
- Gate FB-G1 passed: Robert has confirmed or changed every Proposed row in decisions.md, answered FB-D5 (plywood thickness) and FB-D12 (load limit), and the golden cases have been recomputed where FB-D5 changed them.

## Acceptance criteria
1. **ST-01.AC1** Given `Plans:ShowUnreleased` on, when the plans are listed, then `fold-down-bench` v1 appears as Paid, $10, `garage-and-home`, `intermediate`, `released: false`; given it off, then it is not listed and `GET /api/v1/plans/fold-down-bench` is a 404.
2. **ST-01.AC2** Given the plan detail, then the schema matches FB-D7 (keys, groups, ranges, steps, defaults, optional) and the labels and help in requirement 4, and it passes the EP-Plan-Engine ST-04 self-check.
3. **ST-01.AC3** Given every golden case, when configured, then `outcome` and the validation messages (severity, code, input key) equal `expected`.
4. **ST-01.AC4** Given FB-GC-05 (one stud), then the result is invalid with the too-few-studs error only, and has no parts.
5. **ST-01.AC5** Given every `ok` case, when the `cut` parts are grouped by part number, then each group's letter, stock, quantity, length, width and thickness equal `expected.cutList`.
6. **ST-01.AC6** Given every `ok` case, then the stud centres, lag head count, cross piece count and latch stud centre equal `expected`, and there is one lag head on the ledger face at each stud centre.
7. **ST-01.AC7** Given every `ok` case, then the summary values equal `expected.summary`, and `boardLength` is 8.
8. **ST-01.AC8** Given every `ok` case, then the pivots equal `expected.pivots`, every part on `top` and `legs` is the one requirement 7 names, and no other part names a pivot.
9. **ST-01.AC9** Given FB-GC-01 in the working pose, then the legs stand on the floor (min Y 0), the top surface is at `H`, no two `cut` parts overlap, and the top's back rail sits on the cleat.
10. **ST-01.AC10** Given every `ok` case turned to the folded pose (both pivots at their folded angle), then the legs are plumb, no built part is at Z below 0, the highest point equals `foldedHeight`, the deepest equals `foldedDepth`, the lowest leg point equals `foldedLegBottom`, and the top clears the latch block by `foldClearanceAtLatch` within 0.01.
11. **ST-01.AC11** Given every `ok` case, then the result passes `PlanResultChecker`, the shared letter check (CR-22) and the sheet-fit check (CR-23); FB-GC-04's 96 × 30 top fits one sheet.
12. **ST-01.AC12** Given FB-GC-01, then every part's exploded offset equals FB-D16.
13. **ST-01.AC13** Given a 36 in and a 96 in bench, then every part id of the 36 in bench is in the 96 in bench, and no part's letter differs.
14. **ST-01.AC14** Given FB-GC-01, then the steps are FB-D18's 15 titles in order, and each part's step is the one requirement 7 gives.
15. **ST-01.AC15** Given the reference data, then `2x6` and `2x2` are present with kind `board` and their real sizes, and existing stock is unchanged.

## Questions
(none yet; Robert's open questions are in [epic.md](epic.md))

## Implementation notes
(filled in by the build agent)

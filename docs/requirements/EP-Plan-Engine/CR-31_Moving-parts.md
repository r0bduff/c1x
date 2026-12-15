# CR-31: Moving parts: pivots and slides

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, ST-05) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | Release plan item 31; concept models `fold-down-bench.js` (top and legs on hinges, `pivots`), `file-cabinet-bench.js` (a drawer that slides); `concept-models/src/lib/c1x-core.js` (`pivotAngle`, `pivotAmount`) |

## Intent
To let a plan say which parts swing or slide, around what and how far, so the fold-down bench can fold flat and the 0.8 cabinets' doors and drawers can open in the model, because a plan with moving parts can't be checked or shown honestly as one frozen pose.

## What changes
- **ST-03**'s result holds parts at fixed places. A result may now also declare **pivots** and **slides**, and a part may ride on one of them.
- **ST-05**'s result checker checks a moving build in its closed and open poses, not only as generated.

## Already built, kept as is
Parts, their `Min`, orientation and turn (CR-A), the overlap and floating-part checks, and the configure pipeline. Moving parts are generated in place like any other part; pivots and slides only add how they move.

## Definition of done
This change is complete when a plan can declare hinges and slides, put parts on them, the configure response carries them, and the checker catches a part that hits another when opened or closed.

## Verified when
1. A test plan with a hinged lid (one pivot) and a drawer (one slide) configures with both in the response and each moving part naming its pivot or slide.
2. Its result check passes; moving the lid's hinge so the open lid hits the back fails the check, naming both parts and the open pose.
3. The tote wall's response and golden cases are unchanged.

## Requirements
1. **Pivot.** `id`, `axis` (`x`, `y` or `z`), `origin` (a point in world inches the axis runs through), `openAngle` in degrees, signed by the right-hand rule about the positive axis, from −180 to 180 and not 0, and an optional `parent` pivot (the bench's legs hang from the top, which hangs from the ledger). Pivots form a tree; a loop fails the check.
2. **Slide.** `id`, `axis`, `openDistance` in inches (signed, not 0), optional `parent` pivot or slide.
3. **Parts.** A part may name one pivot or slide in `movesWith`. Hardware with two leaves (a hinge) is two parts, one fixed and one on the pivot.
4. **Generated pose.** The plan generates every part in one pose and says which it is: `closed` or `open` (`restPose` on the result). Closed is the 0 angle or distance. The bench generates in its working (open) pose; a cabinet generates with its doors shut. The plan also gives the words for the viewer's button in each pose (`openLabel`, `closeLabel`, 1 to 3 words, sentence case: "Fold up" and "Fold down", "Open" and "Close").
5. **Checks.** The overlap check runs in both poses. Parts that ride on the same pivot or on a pivot and its children are one rigid piece and aren't checked against each other in either pose (a tilted box overlaps its neighbour mid-turn). The floating-part check runs only in the rest pose. A plan may also declare up to three in-between poses to check (fractions of the move, such as 0.5), for a fold whose path matters; the bench checks its latch clearance this way.
6. **Overall size.** The overall size (CR-11) is the rest pose's. A plan that needs the other pose's size reports it as its own summary value (the bench reports "Folded depth").
7. **API.** The configure response gains `pivots`, `slides`, `restPose`, `openLabel` and `closeLabel`; parts gain `movesWith`. The OpenAPI document and the generated client follow. Empty lists for a plan with no moving parts.
8. Not in this change: the open and close control and animation (EP-Model-Viewer CR-17), hinge hardware counts (the plan's shopping lines), locks and stops as working parts, and doors or drawers for a particular plan.

## Assumptions
- Pivot axes are world axes, matching the engine's axis-aligned orientations (foundational decision 1, as amended).

## Acceptance criteria
1. **CR-31.AC1** Given the test plan, when configured, then `pivots` holds the lid hinge with its axis, origin and open angle, `slides` holds the drawer, and the lid parts and drawer parts name them in `movesWith`.
2. **CR-31.AC2** Given the lid's open angle changed so it hits the back in the open pose, then the result check fails naming the lid, the back and "open".
3. **CR-31.AC3** Given a child pivot whose parts overlap its parent's parts mid-fold, then the check passes (one rigid piece).
4. **CR-31.AC4** Given a pivot whose parent is itself or forms a loop, or an open angle of 0 or 200, then the check fails naming the pivot.
5. **CR-31.AC5** Given a plan with `restPose: open`, then the overall size is the open pose's.
6. **CR-31.AC6** Given a declared in-between pose of 0.5 where two parts collide, then the check fails naming the pose.
7. **CR-31.AC7** Given the tote wall, then its response is unchanged apart from empty `pivots` and `slides` and `restPose: closed`, and every golden case passes.
8. **CR-31.AC8** Given the committed OpenAPI document, then it describes the new fields and the generated client compiles.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

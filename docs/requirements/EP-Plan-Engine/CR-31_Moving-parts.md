# CR-31: Moving parts: pivots and slides

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, ST-05) |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | Release plan item 31; concept models `cold-frame.js` (lids on hinges, `pivots`), `file-cabinet-bench.js` (a drawer that slides); `concept-models/src/lib/c1x-core.js` (`pivotAngle`, `pivotAmount`); 0.6.0 dev review (2026-12-16: no collision checks, no open rest pose, no parent pivots, fixed labels) |

## Intent
To let a plan say which parts swing or slide, around what and how far, so the cold frame's lids can open and the workbench's drawer can pull out in the model, because a lid or drawer shown only shut hides how the build works.

## What changes
- **ST-03**'s result holds parts at fixed places. A result may now also declare **pivots** and **slides**, and a part may ride on one of them.
- Moving parts are always generated **closed** (lid down, drawer in). Opening is only how the viewer moves them (EP-Model-Viewer CR-17).

## Already built, kept as is
Parts, their `Min`, orientation and turn (CR-A, and CR-36's turn about any axis), the result checker's rules and the configure pipeline. Moving parts are generated in place like any other part; pivots and slides only add how they move.

## Definition of done
This change is complete when a plan can declare single hinges and slides, put parts on them, the configure response carries them, and the checker refuses one that is badly formed.

## Verified when
1. A test plan with a hinged lid (one pivot) and a drawer (one slide) configures with both in the response and each moving part naming its pivot or slide.
2. A pivot with a 0 or 200 degree open angle, a slide with a 0 distance, two pivots with one id, or a part naming a pivot that doesn't exist fails the result check.
3. The tote wall's response and golden cases are unchanged apart from empty lists.

## Requirements
1. **Pivot.** `id`, `axis` (`x`, `y` or `z`, a world axis), `origin` (a point in world inches the axis runs through) and `openAngle` in degrees, signed by the right-hand rule about the positive axis, from −180 to 180 and not 0. No parent: a pivot never rides on another pivot or slide.
2. **Slide.** `id`, `axis` and `openDistance` in inches (signed, not 0). No parent.
3. **Parts.** A part may name one pivot or slide in `movesWith`. Hardware with two leaves (a hinge) is two parts, one fixed and one on the pivot (CR-30 lets them share a group).
4. **Generated pose.** Every part is generated in the closed pose: 0 angle, 0 distance. The overall size (CR-11) and every summary value are the closed pose's. A plan that wants an open size reports it as its own summary value.
5. **Checks.** The result checker refuses: a pivot or slide id used twice, an axis other than x, y or z, an open angle outside −180 to 180 or of 0, an open distance of 0, and a part whose `movesWith` names no declared pivot or slide. There is no collision or floating-part check: the engine has none today (the tote wall's own clearance helper is private to it). Each plan tests its own clearances, open and closed, in its own golden cases and tests (the cold frame's lid clears the back when open; the drawer clears the cabinet sides).
6. **API.** The configure response gains `pivots` and `slides`; parts gain `movesWith`. The OpenAPI document and the generated client follow. Empty lists for a plan with no moving parts.
7. Not in this change: the open and close control and animation (EP-Model-Viewer CR-17), a pivot riding on another pivot and a plan generated open (both wait for the fold-down bench, 0.8.0), collision or in-between pose checks, hinge hardware counts (the plan's shopping lines), locks and stops as working parts, and doors or drawers for a particular plan.

## Assumptions
- Pivot and slide axes are world axes. A lid that sits at a slope when closed is placed with CR-36's turn; its hinge axis still runs along X.

## Acceptance criteria
1. **CR-31.AC1** Given the test plan, when configured, then `pivots` holds the lid hinge with its axis, origin and open angle, `slides` holds the drawer, and the lid parts and drawer parts name them in `movesWith`.
2. **CR-31.AC2** Given a pivot with open angle 0 or 200, a slide with open distance 0, a repeated id, or a `movesWith` that names nothing declared, then the result check fails naming the pivot, slide or part.
3. **CR-31.AC3** Given the test plan, then its overall size is the closed pose's.
4. **CR-31.AC4** Given the tote wall, then its response is unchanged apart from empty `pivots` and `slides`, and every golden case passes.
5. **CR-31.AC5** Given the committed OpenAPI document, then it describes the new fields and the generated client compiles.

## Questions
(none)

## Implementation notes
Core results carry immutable pivot and slide lists. Each part can name one movement id. The checker uses one case-sensitive id namespace for both lists, so a part's reference is unambiguous. The engine measures the parts in their generated closed pose and passes through the plan's summary values.

The configure endpoint always sends both lists, including for invalid input. Fixed parts omit `movesWith`. The generated client accepts older responses that lack the lists. The tote wall tests check that both lists are empty and compare the entire response with the fresh API recordings required by EP-Tote-Wall ST-02 Req 7.

| Acceptance criterion | Proof |
|---|---|
| CR-31.AC1 | `MovingPartsTests.CR31_AC1_ConfigureReturnsTheHingeSlideAndMovingParts` checks the configure response and runs the result checker on the test plan. |
| CR-31.AC2 | `MovingPartsTests.CR31_AC2_*` covers invalid angles, axes and distances, duplicate ids in either list and across lists, and missing references. It also checks the valid signed limits. |
| CR-31.AC3 | `MovingPartsTests.CR31_AC3_ConfigureMeasuresTheClosedPose` checks the response extent and summary. |
| CR-31.AC4 | `ToteWallFixtureTests.CR31_AC4_ST02_Req7_TheDefaultBuildAddsOnlyEmptyMotionLists`, the other recorded responses, and the existing tote wall golden-case suite. |
| CR-31.AC5 | `OpenApiTests.CR31_AC5_TheConfigureSchemaDescribesMotion`, the client regeneration check, and the web build. |

Viewer controls and animation are part of EP-Model-Viewer CR-17.

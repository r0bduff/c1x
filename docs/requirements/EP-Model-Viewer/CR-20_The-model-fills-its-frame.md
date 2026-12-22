# CR-20: The model fills its frame

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-06, ST-07) |
| Agent | Front end |
| Size | S |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | MV-D11, MV-D13, MV-D19, MV-D20; EP-Builds-and-Guide ST-07 Req 2 and CR-17 Req 4 (what the camera frames in the exploded and open poses); Robert's approved workbench draft frames with `frameCamera()` (`c1x-research/plan-drafts/file-cabinet-workbench/src/lib/c1x-scene.js`: corners fitted at the view, 8% margin); design system §9.3 Model viewer; SPEC.md `mode: 'drag'` and `mode: 'hero'` |

## Intent
To pull the camera in until the build fills its frame, on the plan page, the build page, the step player and the Home page, so the model is the first thing a visitor sees, because Robert found the 0.6 UAT models drawn too small: the default workbench fills only about 40% of the plan page frame's width.

## What changes
- **ST-06 / ST-07** set the camera distance from a sphere around the whole build (`cameraDistance(radius)`, 15% margin), so the build fits at any angle. A long low build like the workbench wastes most of the frame. The camera distance now comes from the build's own corners (and its dimension lines) as seen from the view's height, so it is as close as it can be while nothing leaves the frame (MV-D19).

## Already built, kept as is
`frameOf`, `blend` and `dimensionLines` in `framing.ts`, the extent from the engine (MV-D11), the ease to a new build (MV-D13), the hero's sway, offset and scroll turn, the auto-spin until the first drag (SPEC), step cameras.

## Definition of done
This change is complete when every viewer places its camera by the fit rule below, so the default workbench fills most of the plan page frame and nothing is ever cut off while the model turns by itself.

## Verified when
1. On the plan page at desktop width, the default workbench spans about 56% of the frame's width (MV-D20), with every dimension label inside the frame.
2. Watching the model spin by itself for a full turn, no part or label leaves the frame, and pressing Exploded pulls the camera back so every part stays in view.
3. The Home page model is visibly larger than today and never leaves its area while it sways.

## Requirements
1. **The fit rule.** The camera distance is the smallest at which all eight corners of the extent, and the ends and labels of every dimension line the view shows (ST-09), project inside the frame with a 6% inset on each side, at the view's elevation, for every yaw the model can reach by itself:
   - **Drag viewers** (plan page, build page, step player): every yaw, because the model auto-spins until the first touch. While it spins by itself, the distance follows the fit for the current yaw, eased (the same 0.08 per frame the turn uses), so the model fills the frame at every angle without ever being cut off.
   - **Hero** (Home): every yaw its sway and turn limit can reach (start angle ± (SWAY + TURN_LIMIT)), at its offset. It never breathes in and out: one distance for the whole range.
2. **Once the user takes over.** After the first drag, turn or view button in a drag viewer, the distance stays where it is (no breathing while they turn it). A new build (ST-07) or a step camera move (ST-07 of EP-Builds-and-Guide) refits to the current view's yaw.
3. **Search, not a formula.** Find the distance by bisection (at most 30 rounds) over the corner projection, like the approved draft's `frameCamera()`; sample yaws every 5 degrees where a range is needed. Do it only when the extent, the frame's size or the view changes, never every frame during a still view.
4. **Where it lives.** In `framing.ts` as one exported function next to `cameraDistance` (which it replaces), taking the framing, aspect, elevation and yaw range, so it is unit tested without a browser. Nothing names a plan.
5. **Phones.** The same rule at 375 × 812 (the 1:1 frame on the plan page). On a phone a build that is narrow on screen grows less than on desktop; that is expected.
6. **Exploded view and Open refit too.** Today the camera already frames the moved parts: the exploded pose frames the union of the exploded parts' boxes (EP-Builds-and-Guide ST-07 Req 2) and Open frames the union of both poses (CR-17 Req 4), and both return to the extent afterwards. Keep that, but use this fit rule for those boxes instead of the sphere: entering the exploded view or opening eases the camera out so every moved part and its letter stays inside the frame with the 6% inset, and leaving it eases back to the assembled fit. Robert, 2026-12-22: the view should resize in the exploded view to see all parts. If the user has zoomed (CR-21), the zoom stays the same multiple of the new fit, so they still see the whole exploded build at 1 times.
7. Not in this change: zoom and tilt (CR-21), the frame's size or aspect, the hero's offset.

## Assumptions
- The configure response's extent is the finished build's (MV-D11).

## Acceptance criteria
1. **CR-20.AC1** Given the default file cabinet workbench response at 1280 × 800 on the plan page, at the start view, then the start angle is unchanged and the camera is at the closest distance the fit rule allows (a 1% shorter distance breaks the 6% inset), which draws the extent about 56% of the frame's width, or slightly less where the dimension labels need the room (MV-D20), and every corner and dimension label is inside the frame with the 6% inset.
2. **CR-20.AC2** Given the same at 375 × 812 with touch, then the camera fits the workbench dynamically so the workbench, dimension line ends and whole size labels stay inside the inset (MV-D22).
3. **CR-20.AC3** Given a drag viewer auto-spinning, at yaws every 15 degrees round a full turn, then every corner and shown dimension label is inside the frame.
4. **CR-20.AC4** Given the Home hero with the default tote wall and with the default workbench at 1280 × 800 and 375 × 812, then the camera is closer than the sphere rule's distance, and at the sway range's ends and middle nothing is outside the frame.
5. **CR-20.AC5** Given the user has dragged the model, when they keep dragging, then the camera distance doesn't change; when they change a size, then it refits.
6. **CR-20.AC6** Given unit tests of the fit function: a 128 × 37 × 25 box at aspect 16:9 and the start view fits at least 30% closer than the sphere rule, the result keeps every corner inside the inset at every given yaw, and a 1% shorter distance does not.
7. **CR-20.AC7** Given the tote wall and workbench plan pages, then their browser screenshots are updated and committed at both sizes, and the model still draws within the existing time limit.
8. **CR-20.AC8** Given the default workbench at 1280 × 800 and 375 × 812, when Exploded is pressed, then once the parts settle every exploded part's box and letter is inside the frame with the 6% inset; when it is pressed again, the camera returns to the assembled fit. The same for Open and Close on a plan with moving parts.

## Questions
(none)

## Implementation notes

- `fitDistance` in `framing.ts` replaces the sphere rule: the closest distance at which the held box's corners, the shown dimension lines' ends and their whole labels stay inside the 6% inset, found by bisection. The scene's `refit` runs it only when the framing, frame size, labels or offset change, or while it follows the view of a model spinning by itself or moving to a step's view.
- CR-21 landed first, so its zoom multiplies this fitted distance. Turning and tilting by hand keep the fitted distance; Reset, a view button, a new size or a new frame size fits again at the current turn and tilt.
- Open now pulls the camera back and Close brings it in. Before, a plan with moving parts was always framed as if open.
- AC2: on a phone the default workbench spans about 65% of the frame, not 70%, because the whole size labels take the room. Robert, on card #453: the rule is that the workbench, line ends and whole labels fit in the window. The test checks that rule and a width over 60%.
- AC1 to AC5, AC7 and AC8 are in `web/e2e/model-fills-frame.spec.ts`; AC3, AC4 and AC6 are also unit tests in `framing.spec.ts`.
- No pixel-by-pixel screenshot comparisons (Robert, 2026-12-22, PR #481): the fit follows the labels' pixel size, so the model draws at a slightly different scale with another machine's fonts. The CR-18 comparisons and their pictures are removed, the same way as #481, and so are the two CR-19 ones that merged afterwards. AC7's screenshots are saved with each CI run instead of committed.
- CI runs the browser tests in three shards per size (the same change as CR-19): desktop shard 2 passed its 10-minute limit.

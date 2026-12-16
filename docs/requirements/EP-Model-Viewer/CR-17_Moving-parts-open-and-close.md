# CR-17: Moving parts open and close

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-02) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine/CR-31 (pivots and slides in the configure response) |
| Design refs | Release plan item 31; concept scene `concept-models/src/lib/c1x-scene.js` (pivot nodes, `motion` 0 to 1); design system, Model viewer; MV-D10 (phones first), MV-D13 (morph between sizes) |

## Intent
To let a builder fold the bench up and down, or open a door or drawer, right in the 3D model with one control, so they can see the bench clears the wall and fits their garage folded, because a fold-down bench that only shows one pose hides the thing they're buying it for.

## What changes
- **ST-02** drew every part where the response put it. Parts that ride on a pivot or slide (EP-Plan-Engine CR-31) are now drawn under that pivot or slide, and the viewer can move them between the closed and open poses.
- A plan with moving parts gets one **open and close** control under the model.

## Already built, kept as is
`parts-scene.ts`, `part-shapes.ts`, the load motion and the morph between sizes in `model-stage.ts`, framing (ST-06), dimension lines (ST-09) and the reduced-motion check. Moving parts reuse the scene's part objects; this adds a pivot or slide node above them, not a second scene.

## Definition of done
This change is complete when any plan whose response has pivots or slides shows an open and close control that moves those parts smoothly between poses, with the camera keeping the whole build in view, on phones and desktop, and a plan without them looks exactly as before.

## Verified when
1. On UAT with unreleased plans shown, the fold-down bench has a "Fold up" button; pressing it swings the top and legs flat against the wall and the button reads "Fold down".
2. The tote wall shows no such control and looks as it did.
3. With reduced motion on, pressing the control jumps to the other pose with no movement.

## Requirements
1. **Scene.** Each pivot becomes a node at its origin turning about its axis, with its parent pivot's node above it; each slide a node moving along its axis. Parts that name the pivot or slide in `movesWith` hang under its node. The model is first drawn in the response's `restPose`.
2. **Control.** One pill button under the model, shown only when the response has pivots or slides. Its words come from the response's pose labels (EP-Plan-Engine CR-31 Req 4: the plan names the open and closed poses, e.g. "Fold up" and "Fold down", "Open" and "Close"). A full-size tap target on phones.
3. **Motion.** 0.9 s between poses with ease-in-out. Pivots and slides all move together; a child pivot's motion starts once its parent is a third of the way (so legs fold after the top starts lifting, as the concept does).
4. **Framing.** The camera frames the union of both poses, so nothing leaves the frame mid-move.
5. **With other features.** Dimension lines hide while moving and show for the pose reached. Watch it build (CR-16) and the exploded view (EP-Builds-and-Guide ST-07) start from the rest pose; pressing either returns moving parts to rest first. Changing a setting returns to rest and morphs as today (MV-D13).
6. **Reduced motion.** The control jumps to the other pose with no movement.
7. **Generic.** Nothing names a plan or part id; a test plan with a hinged lid and a drawer works with no code change.
8. **Tests.** Unit tests for the pose transforms (a 90 degree pivot about z through a point; a child pivot; a slide). Playwright at 375 × 812 with touch and 1280 × 800 against a recorded test-plan response: the control shows, toggles its words, and every part is back in place after two presses.
9. Not in this change: dragging a part to open it, partial poses by slider, sound, locks or stops.

## Assumptions
- EP-Plan-Engine CR-31 is merged, and its response names the two poses' button words.

## Acceptance criteria
1. **CR-17.AC1** Given a recorded response with one pivot and one slide, when the model loads, then the control shows with the closed pose's words, and every part is where the response put it.
2. **CR-17.AC2** Given the control is pressed, then after the move every part on the pivot has turned by `openAngle` about the pivot's axis through its origin, every part on the slide has moved by `openDistance`, and the button shows the other words.
3. **CR-17.AC3** Given a child pivot, then halfway through the move it has turned less than its parent's fraction.
4. **CR-17.AC4** Given a response with no pivots or slides, then no control shows and the scene graph is unchanged from today.
5. **CR-17.AC5** Given reduced motion, then pressing the control jumps straight to the other pose.
6. **CR-17.AC6** Given the open pose, when Watch it build is pressed, then the parts return to rest before step 1 shows.
7. **CR-17.AC7** Given 375 × 812 with touch and 1280 × 800, then AC1, AC2 and AC5 pass in the browser tests and the whole build stays in frame through the move.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

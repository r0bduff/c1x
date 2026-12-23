# CR-17: Moving parts open and close

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-02) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine/CR-31 (pivots and slides in the configure response) |
| Design refs | Release plan item 31; 0.6.0 dev review (2026-12-16: fixed Open/Close words, no parent pivots); concept scene `concept-models/src/lib/c1x-scene.js` (pivot nodes, `motion` 0 to 1); design system, Model viewer; MV-D10 (phones first), MV-D13 (morph between sizes) |

## Intent
To let a builder open the cold frame's lids or pull out the workbench drawer right in the 3D model with one control, so they can see how it works and what it clears, because a lid or drawer shown only shut hides how the build is used.

## What changes
- **ST-02** drew every part where the response put it. Parts that ride on a pivot or slide (EP-Plan-Engine CR-31) are now drawn under that pivot or slide, and the viewer can move them between the closed and open poses.
- A plan with moving parts gets one **open and close** control under the model.

## Already built, kept as is
`parts-scene.ts`, `part-shapes.ts`, the load motion and the morph between sizes in `model-stage.ts`, framing (ST-06), dimension lines (ST-09) and the reduced-motion check. Moving parts reuse the scene's part objects; this adds a pivot or slide node above them, not a second scene.

## Definition of done
This change is complete when any plan whose response has pivots or slides shows an open and close control that moves those parts smoothly between poses, with the camera keeping the whole build in view, on phones and desktop, and a plan without them looks exactly as before.

## Verified when
1. On UAT with unreleased plans shown, the cold frame has an "Open" button; pressing it swings the lids up to their open angle and the button reads "Close".
2. The tote wall shows no such control and looks as it did.
3. With reduced motion on, pressing the control jumps to the other pose with no movement.

## Requirements
1. **Scene.** Each pivot becomes a node at its origin turning about its axis; each slide a node moving along its axis. Parts that name the pivot or slide in `movesWith` hang under its node. Pivots and slides have no parents (EP-Plan-Engine CR-31). The model is first drawn closed, as the response gives it.
2. **Control.** One pill button under the model, shown only when the response has pivots or slides. It reads "Open" when closed and "Close" when open, the same words on every plan. A full-size tap target on phones.
3. **Motion.** 0.9 s between poses with ease-in-out. Pivots and slides all move together.
4. **Framing.** The camera frames the union of both poses, so nothing leaves the frame mid-move.
5. **With other features.** Dimension lines hide while moving and show for the pose reached. Watch it build (CR-16) and the exploded view (EP-Builds-and-Guide ST-07) start from the closed pose; pressing either closes moving parts first. Changing a setting closes them and morphs as today (MV-D13).
6. **Reduced motion.** The control jumps to the other pose with no movement.
7. **Generic.** Nothing names a plan or part id; a test plan with a hinged lid and a drawer works with no code change.
8. **Tests.** Unit tests for the pose transforms (a 90 degree pivot about x through a point; a slide). Playwright at 375 × 812 with touch and 1280 × 800 against a recorded test-plan response: the control shows, toggles its words, and every part is back in place after two presses.
9. Not in this change: a pivot riding on another pivot and a plan drawn open (both return with the fold-down bench, 0.8.0), dragging a part to open it, partial poses by slider, sound, locks or stops.

## Assumptions
- EP-Plan-Engine CR-31 is merged; it generates every plan closed.

## Acceptance criteria
1. **CR-17.AC1** Given a recorded response with one pivot and one slide, when the model loads, then the control reads "Open", and every part is where the response put it.
2. **CR-17.AC2** Given the control is pressed, then after the move every part on the pivot has turned by `openAngle` about the pivot's axis through its origin, every part on the slide has moved by `openDistance`, and the button reads "Close".
3. **CR-17.AC3** Given the open pose, when the control is pressed again, then every part is back where the response put it and the button reads "Open".
4. **CR-17.AC4** Given a response with no pivots or slides, then no control shows and the scene graph is unchanged from today.
5. **CR-17.AC5** Given reduced motion, then pressing the control jumps straight to the other pose.
6. **CR-17.AC6** Given the open pose, when Watch it build is pressed, then the moving parts close before step 1 shows.
7. **CR-17.AC7** Given 375 × 812 with touch and 1280 × 800, then AC1, AC2 and AC5 pass in the browser tests and the whole build stays in frame through the move.

## Questions
(none)

## Implementation notes
**What was built** (all in `web/`)
- `viewer/moving-parts.ts` (new): where a pivot's or slide's node sits part of the way open, the 0.9 s ease-in-out, and the box round the whole swing.
- `viewer/model-stage.ts`: one node per pivot and slide, with the parts that name it in `movesWith` under it. Closed is no transform, so the arrival, morph, build and exploded maths are unchanged. A plan with none gets no nodes.
- `viewer/parts-viewer.ts`: `pivots` and `slides` inputs, `toggleOpen`, `canOpen`. `pages/plan` and `pages/build` pass the two lists and show the Open or Close pill under the model.
- Fixture `src/testing/fixtures/moving-parts.json`: the endpoint's response for the engine's test plan (`MovingPartsTests`, a hinged lid and a drawer), recorded once.

**Decisions the story left open**
- **Dimension lines when open** stay around the closed build and read the engine's sizes, which are the closed pose's (CR-31 req 4). The viewer has no open size to show and does no size maths of its own. An open lid or drawer can cross or hide a line or its label.
- **Framing** takes in 12 poses along the way, not only the two ends, because a lid that opens past upright rises above both.
- **Pressing Exploded or Watch it build while open** closes first and then starts. Pressing Open while exploded reassembles first and then opens. The button is hidden while a build plays.
- **A new build** closes the parts while it morphs.

**Not done**
- The home opener and the step player have no button; they draw the parts closed. Home shows only the first live plan, which has no moving parts.
- Not tried on a real plan (no plan with pivots or slides is in the catalog yet) or on Safari/iPhone.

**Tests that prove each AC**
- AC1: `CR17_AC1 …` in `viewer/moving-parts.spec.ts` and `e2e/moving-parts.spec.ts`.
- AC2, AC3: `CR17_AC2 …` (90 degree pivot about x, slide, lid and drawer together) in `viewer/moving-parts.spec.ts`; `CR17_AC1 AC2 AC3 AC7 …` and `CR17_AC2 …` (build page) in `e2e/moving-parts.spec.ts`.
- AC4: `CR17_AC4 …` in both.
- AC5: `CR17_AC5 …` in both.
- AC6: `CR17_AC6 …` in both.
- AC7: `e2e/moving-parts.spec.ts` runs at 375 × 812 with touch and at 1280 × 800, with in-frame checks on the way and when open.

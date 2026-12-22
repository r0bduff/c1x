# ST-07: Exploded view and step camera views

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story (viewer change, → EP-Model-Viewer ST-02, CR-16; fills EP-Plan-Page CR-10's exploded still) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 |
| Depends on | ST-06 (offsets and views), ST-02 and ST-03 (build page and step player), EP-Plan-Page CR-10 (How it goes together) |
| Design refs | `docs/design/revised/Plan.dc.html` and `PlanPhone.dc.html` (How it goes together), `StepPlayer.dc.html`, `Build.dc.html`; design system (motion, reduced motion); release plan item 27 (Robert loved the exploded view) |

## Intent
To show any plan pulled apart with its letters, on the plan page and as a toggle in the viewer, and to turn the camera to each step's view in the step player, because seeing how the parts go together is the moment Robert liked most and the data now comes from the engine.

## What changes
- **EP-Model-Viewer ST-02** draws parts at their positions. The viewer gains an **exploded pose**: each part moves by its `explode` offset.
- **EP-Plan-Page CR-10**'s exploded still above How it goes together was a UAT-only sample. It becomes the live model, exploded, with letter labels; its draft flag is removed.
- **ST-03**'s step player kept the camera still. It now turns to each step's `view`.

## Already built, kept as is
The parts viewer, its framing (MV-D11), Watch it build (CR-16), the build page and step player layouts, and How it goes together's letter list. No new endpoint.

## Definition of done
This change is complete when the plan page's How it goes together shows the live model exploded with a letter at each lettered part, the viewer on the plan and build pages has an Exploded pill that eases parts out and back, and the step player turns to each step's view, at phone and desktop size, on the live site for the tote wall.

## Verified when
1. On the tote wall page, How it goes together shows the rack pulled apart with letters on its parts, and no "Sample" tag.
2. Pressing Exploded on the plan page model moves the rails, braces and totes out and back.
3. In the step player, a plan whose steps carry views turns the camera as the steps change.

## Requirements
1. **Exploded pose.** The viewer takes a `pose` of `assembled` (today) or `exploded`. In `exploded`, every part is drawn at its position plus its `explode` offset. Moving between poses takes 0.6 s with the design system's easing; with reduced motion it jumps.
2. **Framing.** In the exploded pose the camera frames the union of the exploded parts' boxes, so nothing leaves the view; going back frames the extent again (MV-D11).
3. **Exploded pill.** On the plan page model and the build page overview model, a pill "Exploded" / "Assembled" in the viewer's control row, styled like the other viewer pills, 44 px touch area, `aria-pressed`. It isn't shown in Watch it build or the step player.
4. **How it goes together.** The still above the letter list is a non-interactive viewer in the exploded pose at the plan's `defaultView`, with each lettered part labelled by its letter (one label per letter, at the centre of the first part with that letter, the design system's label style). Reference and context parts draw without labels. The draft flag on this still is removed. If the response has no `explode` on any part, the still draws assembled with labels.
5. **Step camera.** In the step player and on each build page step still (ST-02), the camera looks along the step's `view`, or the plan's `defaultView` when the step has none. In the player the camera eases to the next view over 0.6 s (jumps with reduced motion). Build page stills use their step's view directly.
6. **Default view everywhere.** Every viewer that opens on a plan (plan page, build page, plan cards, Home) starts at the plan's `defaultView` instead of the fixed angle.
7. **No plan code.** Nothing in `web/` names a plan or a part id.
8. **Phones first.** Checked at 375 × 812 with touch and at 1280 × 800.
9. Not in this change: dragging parts apart by hand, exploding one step's parts only, labels on the interactive viewer.

## Assumptions
- The tote wall is the only live plan in 0.6.0; paid plans show the same on UAT.

## Acceptance criteria
1. **ST-07.AC1** Given TW-GC-01, when the plan page loads, then How it goes together shows an exploded still with one label per letter and no Sample tag.
2. **ST-07.AC2** Given the plan page model, when Exploded is pressed, then each part moves by its offset and the pill reads Assembled with `aria-pressed="true"`; pressing again returns them.
3. **ST-07.AC3** Given reduced motion, then the pose and camera change without animation.
4. **ST-07.AC4** Given the exploded pose, then every part is inside the view.
5. **ST-07.AC5** Given a response whose step 2 has a view, when the player moves from step 1 to step 2, then the camera ends looking along step 2's view; at step 3 (no view) it returns to the default view.
6. **ST-07.AC6** Given a response with no `explode` offsets, then the still draws assembled with labels and the pill is hidden.
7. **ST-07.AC7** Given any viewer, then it opens at the plan's `defaultView`.

## Questions
(none)

## Implementation notes
The plan and build overview share an exploded pose that follows the engine's offsets. The camera fits the union of shifted boxes and returns to the engine extent for the assembled view. The plan's assembly still shows the first cut part per letter, using the same response as the interactive model. Existing responses without offsets still get labels.

The player and the build guide's step stills use the step view when it is available and the plan default otherwise. The player's Reset view button returns to the current step's view. The Home model, plan cards, overview models, and finish still start at the plan default. The player uses the shared 0.6-second ease-out for camera changes and shows the end state immediately with reduced motion.

During the exploded pose, dimension and limit overlays are hidden because they describe the assembled build. Container pull-out resumes when assembled. Watch it build eases the parts back together as it starts.

- AC1 and AC6 are covered by the lettered still and missing-offset Playwright checks. AC1 loads TW-GC-01 by ID.
- AC2 to AC4 are covered by the timed offset, reduced-motion, and projected-box stage tests. Playwright also checks the pill at both viewport sizes and the camera jump with reduced motion.
- AC5 and AC7 are covered by Playwright checks of the camera directions for the player, step stills, and default views.
- Letter labels are the design system's part letter badge (24 px blade circle, paper mono 13).
- The tote wall's offsets all run along Z (rails 8", totes 20", braces 8" back), which is mostly toward the camera at the default view, so the exploded pose reads as gentle there. The offsets come from the engine (ST-06).
- Two CR-10 and ST-01 unit tests were updated for the live still (an `.exploded` element in production, one more hidden pop-up Close button). Other browser tests now pick the plan model by `section.model`, since the plan page has two viewers.
- Local screenshots are in `.uat/screenshots/` at 375 × 812 with touch and 1280 × 800. Live-site verification follows the release deployment.

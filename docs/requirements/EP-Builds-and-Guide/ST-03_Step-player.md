# ST-03: Step player

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | M |
| Depends on | ST-01, ST-02; EP-Model-Viewer CR-16 (step playback) |
| Design refs | `docs/design/revised/StepPlayer.dc.html` and `StepPlayerPhone.dc.html`; design system (step player, garage mode); release plan item 25 |

## Intent
To give the build guide a step player at `/:planId/build/steps`, one step per screen with the 3D model showing that step, Back and Next, swipe and arrow keys, and the screen kept awake, so a builder can follow the build from a phone on a stand in the garage, because Robert loved the step player and the build guide is the product.

## Definition of done
This story is complete when the step player shows every step of the configure response one at a time with the model at that step, moves by buttons, swipe and keys, keeps the screen awake while open, and ends on the finished screen, at phone and desktop size.

## Verified when
1. On UAT on a phone, "Walk through it in 3D" opens step 1 of the same build; swiping left goes to step 2 and the model adds that step's parts.
2. The phone's screen doesn't dim while the player is open (where the browser supports it).
3. After the last step, the finished screen shows the build and "Back to the build guide".

## Requirements
1. **Route.** `/:planId/build/steps?<query>`, live under the same rule as the build page (ST-01 Req 1), from the same configure call.
2. **Layout.** The board's: top bar with "Build guide" (back to the build page with the same query), the plan name and the garage mode switch (ST-04); the phase strip (label and progress); the model; the step card (title, phase badge, "2 people", text, USES list, Check and Caution); Back and Next at the bottom, Next reading "Finish" on the last step. On desktop the model and card sit side by side.
3. **Model.** The viewer's step playback (CR-16) shows the build up to this step with this step's parts highlighted. View buttons: Front, Side, Top, Reset view, and "Show finished" (holds while pressed, or toggles on touch). Moving to a step animates its new parts in unless reduced motion is on.
4. **Moving.** Back and Next, left and right arrow keys, and a horizontal swipe on the card (not on the model, which keeps drag-to-turn). The step number is announced to screen readers ("Step 4 of 23").
5. **Screen awake.** While the player is open and visible, it holds a Screen Wake Lock where the browser supports it, and lets it go when hidden or closed. Without support, nothing shows.
6. **Finished screen.** After the last step: "Finished: your {short name}" (plan name until CR-27's short name), the model finished, "Your next build" with up to two live paid plans from the plans list and "See the plan", the coffee card as built (EP-Home-and-About ST-02), the size stamp ("Built for: …") and "Back to the build guide".
7. **WebGL fails.** The card still works with the board's line that each step lists the parts it uses.
8. **Phones first.** Checked at 375 × 812 with touch, in portrait and landscape, and 1280 × 800.
9. Not in this change: saving progress and "Pick up at step N?" (ST-04), garage mode itself (ST-04), the exploded view (0.6.0).

## Acceptance criteria
1. **ST-03.AC1** Given the tote wall's build, when the player opens, then it shows step 1 of the response's steps with its text and the model at step 1.
2. **ST-03.AC2** Given step 3, when Next, the right arrow key or a left swipe on the card, then step 4 shows and "Step 4 of N" is announced.
3. **ST-03.AC3** Given the last step, when Next, then the finished screen shows.
4. **ST-03.AC4** Given a browser with the Screen Wake Lock API, when the player is visible, then a wake lock is held; when the tab is hidden, then it's released.
5. **ST-03.AC5** Given reduced motion, then moving between steps doesn't animate.
6. **ST-03.AC6** Given a drag on the model, then the model turns and the step doesn't change.

## Questions
(none)

## Implementation notes
**Built.** The step player at `/:planId/build/steps` (`web/src/app/pages/steps/`). It makes the build page's configure call from the same address and draws the response's captioned steps one per screen: phase strip (label and steps done, a tap jumps to the phase), "Step N of M" with a progress bar, the step card (title, phase badge, "2 people", text, USES, Check, Caution), Back and Next (Next reads "Finish" on the last step), the "Build guide" link back with the same query, and the 404 under the build page's rule. Left and right arrow keys and a sideways swipe on the card (not the model) also move. Each move is announced ("Step 4 of 15: title") in a live region. A Screen Wake Lock is requested while the player is visible and released when the tab is hidden or the page closes; without the API nothing happens. The finished screen shows the whole model, "Finished: your {plan name}", up to two live paid plans with "See the plan", the coffee card, the "Built for:" stamp and "Back to the build guide". Without WebGL the card still works and says each step lists its parts.

**How the model shows a step.** No new playback code: the player gives the existing viewer the step's `still` parts (built so far in wood, this step's in orange, from ST-02) and the viewer's own change animation brings the new parts in, in one frame with reduced motion. The viewer gained a `top` view (looking nearly straight down) for the Top button; Reset view is the three-quarter view. The page shares the build page's loading through `build-source.ts` (moved out of `build.ts`, unchanged behaviour) so the two pages cannot drift.

**Choices the story left open.**
- Garage mode and its switch are left to ST-04 (req 9 says garage mode itself is not in this change, and the top bar's switch only does something there). The same goes for saving progress and "Pick up at step N?".
- "Show finished" draws all parts in plain wood (no step highlight). A mouse holds it while pressed; touch and the keyboard toggle it.
- "Step N of M" counts the captioned steps the player shows (a step without a caption isn't drawn, as on the build page), so it can differ from a step's own `number`.
- The player starts on the three-quarter view with no auto-spin (a turntable is wrong for a phone on a stand); dragging the model still turns it.
- The "next build" cards show name, price and summary, with no picture (the board draws a small 3D one; not needed to meet the requirement).
- The site header and footer stay around the player; the controls sit over the model on phones so the step text stays on the first screen.

**Not done.** Nothing in this story's requirements, apart from the items above that belong to ST-04.

**Tests.**
- `web/src/app/pages/steps/steps.spec.ts` (unit): ST03_AC1 (opens at step 1 with its text; 404 without captions), ST03_AC2 (Next, arrow key, left swipe, right swipe, vertical drag does nothing; announcement), ST03_AC3 (Finish, finished screen, link back), ST03_AC4 (wake lock held, released on hidden, re-taken, released on close), the address carried into the configure call and the back link.
- `web/e2e/steps.spec.ts` (Playwright, phone 375 × 812 touch and desktop 1280 × 800): ST03_AC1 (no sideways scroll, 44 px targets, screenshot), ST03_AC2 (buttons, key, swipe, and the model changing), ST03_AC3 (finished screen and screenshot), ST03_AC4 (wake lock in the browser), ST03_AC5 (reduced motion lands at once), ST03_AC6 (a drag turns the model and the step stays), the view buttons, Show finished, phase jump, phone landscape, and no WebGL. Screenshots are in `web/test-results/shots/*-steps-*.png`.

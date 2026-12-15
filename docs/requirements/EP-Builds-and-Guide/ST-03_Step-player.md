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
6. **Finished screen.** After the last step: "Finished: your {short name}" (plan name until CR-27's short name), the model finished, "Your next build" with up to two live paid plans from the plans list and "See the plan", the coffee card (hidden while the tip link isn't set), the size stamp ("Built for: …") and "Back to the build guide".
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
(filled in by the build agent)

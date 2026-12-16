# ST-04: Step progress and garage mode

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | S |
| Depends on | ST-02, ST-03; EP-Site-Shell CR-13 (garage mode tokens) |
| Design refs | `docs/design/revised/StepPlayer.dc.html` (resume prompt, Garage mode), `Build.dc.html` (step ticks); design system: garage mode; release plan items 25, 34 |

## Intent
To remember which steps a builder has done on their device and offer "Pick up at step N?" when they come back, and to add garage mode (the dark, high-contrast look for a dusty shop), so a builder can put the phone down for a day and carry on where they left off, because a build takes more than one session and no account exists in 1.0.

## Definition of done
This story is complete when ticking a step on the build page or finishing it in the player is kept on the device for that exact build, the player offers to pick up at the first unfinished step, and garage mode switches the build pages to the design system's dark theme and stays on.

## Verified when
1. On UAT, finishing five steps in the player, closing it and opening it again offers "Pick up at step 6?"; "Start over" clears the ticks.
2. Changing the build's size on the plan page and opening the player offers nothing, because it's a different build.
3. Turning on garage mode makes the build page and player dark, and it's still on after a reload.

## Requirements
1. **Key.** Progress is kept in local storage under `c1x-steps:<plan id>@<version>?<the address query>` (the epic's rule; not a build id). The query is the normalised one the page uses (defaults left out), so the same build always gets the same key.
2. **What's kept.** The set of finished step numbers and the last step shown. A step is finished when ticked on the build page (a checkbox on each step card, ST-02) or when the builder presses Next on it in the player. The two pages share the same key, so a tick in one shows in the other.
3. **Pick up.** When the player opens with some steps finished, it shows the board's prompt: "Pick up at step {first unfinished}?" with the note on what's finished, the yes button and "Start over" (which clears the key after the builder confirms). With every step finished, it opens on the finished screen's prompt instead.
4. **Build page progress.** The phase chips (ST-02) show "done/total" per phase.
5. **Garage mode.** A switch in the player's top bar and the build page's header, "Garage mode". It sets `data-theme="dark"` on the document (EP-Site-Shell CR-13's tokens), kept in local storage (`c1x-garage`), and applies on the build page, step player and story stick screen view (never in print). The switch reports its state to screen readers.
6. **Nothing leaves the device.** No progress is sent to the server.
7. Not in this change: progress across devices (accounts, after 1.0).

## Acceptance criteria
1. **ST-04.AC1** Given steps 1 to 5 finished for `/tote-wall/build?bays=3`, when the player opens again, then it offers "Pick up at step 6?".
2. **ST-04.AC2** Given the same steps finished, when the player opens for `/tote-wall/build?bays=5`, then no prompt shows.
3. **ST-04.AC3** Given a step ticked on the build page, when the player opens, then that step counts as finished.
4. **ST-04.AC4** Given "Start over" confirmed, then the key is cleared and the player opens at step 1.
5. **ST-04.AC5** Given garage mode on, then the document has `data-theme="dark"`, and after a reload it still does; print never uses it.

## Questions
(none)

## Implementation notes
**Built.** `web/src/app/pages/build/progress.ts` holds the shared store (`readStored`, `updateStored`, `clearStored`) and garage mode (`injectGarage`). Progress lives under the existing `progressKey`, as `{have, done, last}`: the build page's buy-list ticks, the finished step numbers and the last step shown. Each page merges into the object, so neither overwrites the other's fields.
- Build page: a "Done" checkbox on each step card; phase chips read "done/total done"; a "Garage mode" switch in the header actions.
- Player: Next (button, right arrow, left swipe) finishes the step shown. On open with some steps finished it shows "Pick up at step N?" with the note, a yes button and "Start over" (after `window.confirm`, removes the key and goes to step 1). Next while the prompt shows takes the offer. A "Garage mode" switch sits in the top bar.
- Garage mode: `c1x-garage` in local storage; sets `data-theme="dark"` on the document only while the build page or player is alive; removed on `beforeprint` and restored on `afterprint`, and when the page is left.

**Decisions the story left open.** With every step finished the player opens on the finished screen and shows no pick-up prompt. The ST-02 phase chip no longer shows the step count (req 4 replaces it with "done/total"), so the ST02_AC1 test now expects "0/5 done". Step numbers (not positions) are what is stored.

**Not done.** The story stick screen view doesn't exist in `web/` yet, so garage mode isn't wired to it; it should call `injectGarage()` when it is built. No server change; nothing leaves the device.

**Tests.** `steps.spec.ts` (ST04_AC1 to AC5, plus Next-keeps-progress, declined Start over and the all-finished case), `build.spec.ts` (ST04_AC3 tick, chip count, garage), `e2e/progress.spec.ts` at phone and desktop (AC1 to AC5; screenshots `test-results/shots/<size>-progress-*.png`).

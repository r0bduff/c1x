# CR-14: Two slow model browser tests finish well inside the limit

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-06, ST-07) |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | CR-13 (put the 60-second limit back) |
| Design refs | ST-05 (browser tests on phone and desktop); CR-13; review of PR #100 |

## Intent
To make the two slowest browser tests of the 3D model finish with plenty of room under their 60-second limit on CI, so later stories can merge without these tests timing out now and then, because on CR-13's CI run they took about 52 seconds each, close enough that an ordinary slow run could push them over (follow-up from #94).

## What changes
- **ST-06 built** "the label stays inside the canvas as the model turns" and **ST-07 built** "a bigger build ends centred and whole in the canvas, and so does the way back". Both wait for the model to settle, with normal motion, on CI's software graphics.
- **CR-13** put every model test back to a 60-second limit. On its CI run (desktop) these two took 52.6 s and 51.8 s; every other model test finished far sooner. CR-13's fix only sped up tests that use reduced motion, and these two don't.
- **It now says:** both tests finish in under 30 s each on CI at both sizes, and still check the same things.

## Definition of done
This change is complete when both tests pass on CI at phone and desktop size in under 30 seconds each, the 60-second limit is unchanged, and each still fails when the behaviour it checks breaks.

## Verified when
1. The latest CI run's browser test jobs (phone and desktop) pass, and neither test takes more than 30 s in their logs.
2. The per-test limit in their files is still 60 s.
3. Each test's partner check that proves it can fail (for example "a change really changes the picture") still passes.

## Requirements
1. Find where the time goes in each test: how many pictures it takes, how long each picture costs on software graphics, and how long the model keeps moving before two pictures match.
2. Make the waiting cheaper without weakening what the tests check. The build agent chooses and says why, for example: check the end state with reduced motion where the test is about where the model ends, not how it moves there; take fewer or smaller pictures; check positions from the page instead of comparing pictures. A test that is about the movement itself must still see the movement.
3. The site's own behaviour must not change. This is a test-only change unless the cause turns out to be in the site, and then the change must not alter what a person sees on a phone or desktop.
4. Not in this change: the other model tests (already well inside the limit), the per-test limit itself, and CI's job time limit.

## Assumptions
- CR-13 is merged into the release, with every model test at 60 s.
- CI's browser test jobs still run on GitHub's software graphics (no GPU).

## Acceptance criteria
1. **CR-14.AC1** Given CI's browser test jobs at phone (375 × 812, touch) and desktop (1280 × 800), when they run on this change, then "the label stays inside the canvas as the model turns" and "a bigger build ends centred and whole in the canvas, and so does the way back" each pass in under 30 s, and every other test still passes.
2. **CR-14.AC2** Given the two test files, when read, then each still sets a per-test limit of 60 s.
3. **CR-14.AC3** Given each of the two tests, when the behaviour it checks is broken on purpose (the label placed outside the canvas; the model left off-centre after a change), then the test fails (stated in the PR with how it was tried).
4. **CR-14.AC4** Given the site at phone and desktop size, when the default build and the 5 × 5 build are drawn, then they look and move the same as before this change (screenshots in the PR at both sizes).

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
**Where the time went.** On CI's software graphics the spinning model keeps the page busy drawing, about 1 s a
frame, and every call the test makes into the page waits for that.
- "The label stays inside the canvas as the model turns" made 24 such calls (two box reads per look, 12 looks) plus
  6 s of waiting: 27–28 s on `/tote-wall` and 42–45 s on `/` (the home page's bigger canvas draws slower).
- "A bigger build ends centred" ran with normal motion: after each of three changes `settled()` took pictures
  (about 1 s each) until the camera's per-frame easing came to rest, then `modelBounds()` took one more.

**What changed (tests only; no site file is touched).**
- `e2e/frame-by-extent.spec.ts`: the label check now runs inside the page in one call. It reads the label's and
  canvas's boxes on every frame the page draws for 6 s (and at least 12 frames) and returns any frame where the
  label is outside. That is the same 6 s window and every drawn position in it, not 12 samples. The model still
  spins by itself (normal motion), since this test is about the turning.
  Review note: the spin moves at most 0.009 rad per drawn frame (`parts-scene.ts` caps a frame's step at 0.05 s).
  On CI (about 1 frame a second) the test now sees about 12 frames, roughly 0.1 rad of the turn. Before, it saw
  about 0.3 rad over its ~40 s. Neither covers much of a full turn; the label's edge clamp is what keeps it inside.
- `e2e/model-update.spec.ts`: "ends centred" runs with reduced motion, as the CR suggests for a test about where
  the model ends. Each change then lands at once; the easing on the way is checked by ST07_AC2/AC3's unit tests in
  `model-stage.spec.ts`. It also measures the picture `settled()` returns instead of taking another.
- `e2e/helpers.ts`: `modelBounds()` takes an optional picture already taken.
- Not touched: the other model tests, the 60 s limit, CI's job limit.

**Measured locally** (one worker, phone / desktop): label on `/tote-wall` 10.1 / 10.9 s → 6.7 / 6.6 s; on `/`
12.4 / 14.3 s → 6.9 / 6.8 s; ends centred 14.3 / 15.6 s → 6.3 / 6.8 s. Locally the browser is about 3× faster
than CI, so CI should be roughly 15–20 s; AC1 is read from this PR's CI run.

**Tests that prove each AC.**
- AC1: this PR's CI browser-test jobs (phone and desktop), timings in the PR.
- AC2: `test.describe.configure({ timeout: 60_000 })` unchanged in both files.
- AC3: broken on purpose locally, then put back. Label moved a canvas width to the right in `parts-scene.ts`: all
  four label tests (both pages, both sizes) failed from the first frame. Camera kept on the first build's framing in
  `model-stage.ts`: "ends centred" failed at "5 x 5 build: across" at both sizes. Partner tests "a change really
  changes the picture" and "ST07_AC4 with reduced motion…" still pass.
- AC4: no site file changed; full suite passes (96 passed, 20 phone-only/desktop-only skips); screenshots
  `test-results/shots/{phone,desktop}-tote-wall-change-{before,after}.png` (default and 5 × 5) in the PR.

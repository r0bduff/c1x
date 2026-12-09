# CR-13: Faster browser tests for the 3D model

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-05) |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | CR-12 (its review raised the time limits this change brings back down) |
| Design refs | ST-05 (browser tests on phone and desktop); README "Phones first"; review of PR #92 |

## Intent
To make the browser tests that wait for the 3D model to stop moving finish well inside a minute again on CI, so every later story can merge without these tests failing now and then, because since the shaped totes (CR-12) they take up to 1.9 minutes each there and only pass because their time limit was raised to 3 minutes (follow-up from #87).

## What changes
- **ST-05 built** browser tests that take repeated pictures of the model until two in a row match, with a 60-second limit per test.
- **CR-12's review** found three of them (reduced motion, home desktop layout, the Front and Side buttons) went from about 35–46 s to 1.3–1.9 min on CI's software graphics, because the shaped totes about double the cost of drawing each frame there. To unblock the merge it raised the limit in the three test files to 180 s.
- **It now says:** those tests finish within 60 s each on CI at both sizes, and the limit goes back to 60 s.

## Definition of done
This story is complete when every browser test of the 3D model passes on CI at phone and desktop size with a 60-second limit per test, and still fails when the behaviour it checks breaks.

## Verified when
1. The latest CI run's browser test jobs (phone and desktop) pass, and no test of the model takes more than 60 s in their logs.
2. The three test files set a 60-second limit again (or none, using the default).
3. The "without reduced motion the model does spin" test still passes, so the reduced-motion test can still fail.

## Requirements
1. Find where the time goes. Measured during CR-12's review on software graphics: each picture of the desktop canvas takes about 1 s (0.5 s with plain-box totes), and with reduced motion the picture keeps changing for about 5 s after the model is marked ready, before two pictures in a row match. Merging each tote's pieces per colour saved only about 1 s, so the cost is drawing pixels, not the number of pieces.
2. Make the waiting cheaper without weakening what the tests check. Possible ways (the build agent chooses and says why): find and remove what keeps the picture changing under reduced motion; take fewer or smaller pictures; compare a smaller region of the canvas. The site's own behaviour on a real phone must not change.
3. Put the per-test limit back to 60 s in `home.spec.ts`, `parts-viewer.spec.ts` and `tote-wall.spec.ts`.
4. Not in this change: making the model itself cheaper to draw on phones (only if UAT shows a phone dropping frames; that would be its own change to CR-12's look).

## Assumptions
- CR-12 is merged into the release, with the 180 s limits.
- CI's browser test jobs still run on GitHub's software graphics (no GPU).

## Acceptance criteria
1. **CR-13.AC1** Given CI's browser test jobs at phone (375 × 812, touch) and desktop (1280 × 800), when they run on this change, then every test passes and none takes longer than 60 s.
2. **CR-13.AC2** Given the three browser test files, when read, then each sets a per-test limit of 60 s or less (or none).
3. **CR-13.AC3** Given the reduced-motion test and its "without reduced motion it does spin" partner, when both run, then both pass, so the reduced-motion check can still fail.
4. **CR-13.AC4** Given the site at phone and desktop size, when the default build is drawn, then it looks the same as before this change (screenshots in the PR at both sizes).

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
**Where the time went.** With reduced motion, `parts-scene.ts` already snapped the model's scale but still eased
its turn (8 % of the gap per frame) and its sideways shift (10 % per frame). Easing per frame is slow in
wall-clock time when frames are slow, which is exactly CI's software graphics: the picture kept changing for
seconds after "ready", so `settled()` kept taking more pictures (about 1 s each).

**What changed.**
- `web/src/app/viewer/parts-scene.ts`: with reduced motion the turn and the shift land at once, like the scale
  already did. Without reduced motion nothing changes, so phones keep the same easing. (A reduced-motion visitor
  who drags now sees the model follow the finger directly instead of easing after it.)
- The five viewer browser-test files set a 60 s limit again (`parts-viewer`, `home`, `tote-wall`, as named here,
  plus `frame-by-extent` and `model-update`, which ST-06 and ST-07 added with the same 180 s). Explicit 60 s
  rather than "none", since Playwright's default would be 30 s.
- `settled()` itself is unchanged: the tests check the same things, only the wait is shorter.

**Measured locally** (desktop, one worker, same three tests, with the old scene file then the new one):
home desktop layout 10.9 s → 3.9 s; reduced motion 12.9 s → 5.6 s; Front and Side buttons 20.1 s → 5.6 s.

**Not done / risk.** The CI timing (AC1) can only be read from CI's run on this PR; local graphics are faster
than CI's. `ST07_AC5` "a bigger build ends centred" and `ST06_AC3` "/ the label stays inside the canvas" took
about 43 s and 40 s locally under a full parallel run (not reduced motion, so unchanged by this fix). If either
passes locally but not on CI at 60 s, that is the next thing to look at. `CR12_AC7` (ready within 3 s) failed
once locally under full parallel load and passes alone in 0.6 s; it is not a settling test and was not touched.

**Tests that prove each AC.**
- AC1: CI's browser-test jobs on this PR (phone and desktop).
- AC2: the five `test.describe.configure({ timeout: 60_000 })` lines.
- AC3: `ST02_AC6 with reduced motion nothing spins or animates` and `ST02_AC6 without reduced motion the same model does spin` both pass (local desktop and phone runs).
- AC4: the default build is drawn the same; screenshots `web/test-results/shots/{phone,desktop}-{home,tote-wall}.png` (from `npx playwright test screenshots`) attached to the PR.

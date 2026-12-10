# ST-05: Browser tests at phone and desktop sizes

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-01 (build it right after ST-01, before ST-02, so every later story adds its checks) |
| Design refs | [requirements README "Phones first"](../README.md#phones-first); [decisions.md](decisions.md) MV-D8, MV-D10 |

## Intent
To check every page in a real browser at a phone size with touch and at a desktop size, automatically on every PR, so layouts and touch behaviour are proven rather than assumed, because most people will use C1X on a phone and unit tests can't see a layout.

## Definition of done
This story is complete when CI runs browser tests against the built app at 375 × 812 (touch) and 1280 × 800, with API calls answered from recorded responses, and the existing pages have a first smoke test at both sizes.

## Verified when
1. A PR's CI run shows browser tests passing at both sizes.
2. Breaking the home page's phone layout (e.g. the model sliding under the heading) makes a test fail.
3. The tests need no running back end and no network.

## Requirements
1. Add Playwright (or an equivalent the builder justifies) to `web/` with two projects: **phone** (375 × 812, touch, mobile user agent) and **desktop** (1280 × 800).
2. Serve the built app and answer `/api/v1/...` from recorded responses in `web/src/testing/fixtures/` (MV-D8); no real API, no network.
3. Run in CI on every PR that touches `web/` (alongside `ng test`); keep it within a few minutes. Save screenshots and traces of failures as CI artifacts.
4. First tests, at both sizes: every route loads with no console errors; the site header shows the phone menu at 375 and the pill bar at 1280; nothing is wider than the screen (no sideways scroll) at 375 and at 360; every button and link is at least 44 × 44 px at 375.
5. A short `web/e2e/README.md`: how to run the tests, update screenshots, and add a test for a new story.
6. Not in this story: checks against UAT (the QA agent, EP-Release-Pipeline ST-05, may reuse these tests later), visual pixel-diff baselines (optional, builder's call).

## Assumptions
- The repo stays public, so CI minutes are free (`docs/deployment.md`).

## Acceptance criteria
1. **ST-05.AC1** CI runs the browser tests on a PR touching `web/` and reports phone and desktop results separately.
2. **ST-05.AC2** The four checks in Requirement 4 pass on the current pages.
3. **ST-05.AC3** A deliberately broken layout (an element 500px wide) fails the "no sideways scroll" check at 375.
4. **ST-05.AC4** The tests pass with the network disabled.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
**Built:** Playwright in `web/` (`playwright.config.ts`, `e2e/`), Chromium only, projects `phone` (375 × 812, touch, Android mobile user agent) and `desktop` (1280 × 800). CI job "Browser tests" runs once per size on every PR and uploads screenshots of every screen and an HTML report, plus traces of any failure. How to run and extend: [`web/e2e/README.md`](../../../web/e2e/README.md).

**Decisions the story left open**
- No web server: the tests answer every request themselves from the built app and `src/testing/fixtures/` (new: `health.json`, a UAT build, so the build banner is part of every layout). An unrecorded API call, a call to another site or a console error fails the test. The browser also resolves no host names.
- The CI job runs on every PR, not only those touching `web/` (as `ng test` does).
- Web fonts come back empty, so tests use fallback fonts. Screenshots look slightly different from the live site.
- No pixel-diff baselines. `e2e/screenshots.spec.ts` takes pictures for PR descriptions.
- Safari (WebKit) is not tested.

**Layout bugs the new checks found, fixed here**
- Tote wall page scrolled sideways by 95px on a phone (hidden screen-reader text in the plan tabs).
- Home plan-switcher dots were 28px wide (now 44px; they sit a little further apart).
- The "Show us your build" link in the home "Be the first" card was 21px tall.

**Proof** (`web/e2e/smoke.spec.ts`)
- AC1: the CI job's two runs, "Browser tests (phone)" and "(desktop)".
- AC2: the `ST05_AC2` tests (console errors, header, sideways scroll at 375 and 360, 44px targets including the open phone menu, home stacking order).
- AC3: `ST05_AC3`. Also checked by hand: pulling the home model up under the heading fails the stacking test.
- AC4: `ST05_AC4`.

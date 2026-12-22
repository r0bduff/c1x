# Browser tests (EP-Model-Viewer/ST-05)

Playwright runs the built app in Chromium twice: **phone** (375 × 812, touch, mobile user agent)
and **desktop** (1280 × 800). No back end and no network: `fixtures.ts` answers every request from
`dist/web/browser` and `src/testing/fixtures/`.

## Run

```bash
npx playwright install chromium   # once per machine
node e2e/affected.mjs             # what your commits can affect, using the last build (GitHub runs the same list)
npm run e2e                       # everything, both sizes: once per release, not per change
npx playwright test --project=phone -g "sideways"   # one size / one test, using the last build
```

A failure leaves a screenshot and a trace in `test-results/` (`npx playwright show-trace <zip>`).
CI uploads the same folder (screenshots included) and an HTML report as the `browser-tests-<size>`
artifact of every run.

## Screenshots

There are no committed pictures to compare with, and none are added (MV-D21): check sizes, places and
colours as numbers. For a PR's screenshots:

```bash
npx playwright test screenshots   # writes test-results/shots/<size>-<page>.png
```

Add a new screen to the list in `screenshots.spec.ts`. Web fonts are not loaded in tests, so text
shows in a fallback font.

## Add a test for a story

1. Add `<story>.spec.ts` here and import `test` and `expect` from `./fixtures` (not from Playwright),
   so the test is served offline and fails on any console error.
2. Name tests after the criterion they prove (`ST03_AC2 …`). Each runs at both sizes; use the
   `isMobile` argument for size-specific checks.
3. A new API call needs a recorded response in `src/testing/fixtures/` and a line in the `api` list
   in `fixtures.ts`. An unlisted call fails the test and names itself.
4. A new route goes in `routes` in `smoke.spec.ts`, which gives it the console, header and
   sideways-scroll checks. That file has 60 seconds in all, so nothing else goes in it.
5. A new test file, page or folder goes in `AREAS` in `affected.mjs`, which decides when each test runs. A web
   script test fails until it's there.

# ST-04: UAT banner and production version

| Field | Value |
|---|---|
| Epic | EP-Release-Pipeline |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-01 |
| Design refs | [decisions.md](decisions.md) RP-D18; `docs/design/SPEC.md`; brand tokens `web/src/styles/` |

## Intent
To show the running build on every page (a clear banner in UAT and a small version in the production footer), so Robert and the QA agent always know which build they are looking at, because a defect report or sign-off against the wrong build wastes a test cycle.

## Definition of done
This story is complete when every page in UAT shows a banner with environment, version and commit, and every page in production shows the version in the footer, both read from `GET /api/v1/health`.

## Verified when
1. In UAT, every page shows a banner reading like "UAT · 0.3.0-rc.2 · a1b2c3d".
2. In production, the footer shows "v0.3.0" and there's no banner.
3. If the health call fails, pages still work and no banner or version appears.

## Requirements
1. On app start, call `GET /api/v1/health` once and keep the result for the session.
2. When `environment` is not `Production`, show a full-width banner above the site header on every route: `<environment> · <version> · <commit>`, with built-at as its tooltip. Use the brand tokens; it must look clearly different from production (e.g. charcoal background with the orange accent) and not cover content.
3. When `environment` is `Production`, show `v<version>` in the footer, in the footer's small text style.
4. If the call fails or returns no version, show neither; never block the page.
5. The banner and version are plain text (no links) and have no impact on layout below 360 px wide beyond wrapping.
6. Not in this story: any API change (ST-01).

## Assumptions
- ST-01 is done: the health endpoint returns `version`, `commit`, `builtAt` and `environment`.
- The site header and footer exist per the design system.

## Acceptance criteria
1. **ST-04.AC1** With health returning environment `UAT`, version `0.3.0-rc.2`, commit `a1b2c3d`, the banner shows "UAT · 0.3.0-rc.2 · a1b2c3d" on the home page and on one other route.
2. **ST-04.AC2** With environment `Production` and version `0.3.0`, no banner renders and the footer shows "v0.3.0".
3. **ST-04.AC3** With the health call failing, the page renders with no banner and no version, and no error is shown to the user.
4. **ST-04.AC4** The health endpoint is called once per page load, not per route change.
5. **ST-04.AC5** Manual check (stated in the PR) at 375 px and 1280 px wide: the banner is readable and doesn't overlap the header.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
- **One call:** `HealthService.load()` (`web/src/app/core/health.service.ts`) is called from the app shell's `ngOnInit`, which runs once per page load; it ignores repeat calls. The result is kept in a signal for the session. It is not an app initializer, so the page never waits for it.
- **What shows:** `toBuildDisplay()` turns the response into a banner (`environment` not `Production`: `<environment> · <version> · <commit>`, title `Built <builtAt>`), a footer version (`Production`: `v<version>`), or nothing (call failed, or no `version`/`environment`, e.g. an older API).
- **Banner:** `layout/env-banner`, above `<app-site-header>`, taking its own space (it never overlays the header): charcoal `--blade` band, `--orange` mono text (`.type-dimension`), 3 px orange bottom rule; production has no dark bar at the top. Plain text, wraps rather than overflows. It is `position: sticky` at the top, so the build stays in view (and in any screenshot for a defect) while scrolling.
- **Home page:** the home header is positioned over the grid opener and its link bar is fixed to the viewport, so the banner publishes its height as `--env-banner-height` on `<html>` (tracked with a ResizeObserver, removed when it goes) and the header offsets both by it; `styles.css` supplies the one-line height (39 px) until it is measured, so the first frame doesn't overlap. Without a banner the offset is 0, so production layout is unchanged.
- **Environment names are compared case-insensitively** (`production` counts as Production), as ASP.NET does, so a lower-case `ASPNETCORE_ENVIRONMENT` on the live VM can't put the banner on the live site.
- **Footer:** the M0 placeholder `API: ok / unreachable` text is replaced by the production version (`.type-small`, graphite). "unreachable" would have been an error shown to the user (AC3).
- **Tests:** `web/src/app/app.spec.ts` (AC1–AC4 and the display rules), with `HttpTestingController` verifying exactly one health call.
- **AC5 manual check (build agent, 2026-12-07):** the production build served with a stub health response, screenshotted in headless Chrome at 1280 px and in 375 px / 320 px frames (home, home scrolled to `#how`, tote wall, share): banner on one line, readable, header and the fixed menu pill below it, no overlap. Robert should repeat it in UAT at Gate RP-G1.

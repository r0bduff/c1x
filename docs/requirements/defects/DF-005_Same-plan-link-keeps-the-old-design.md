# DF-005: A link to the same plan changes the address but not the design

| Field | Value |
|---|---|
| Status | Fixed |
| Severity | Major |
| Found in | EP-Plan-Page/ST-04 (the address holds the design), seen through EP-Plan-Page/ST-06 (Share this design) |
| Found in build | `0.4.0-rc.44` |
| Fixed in build | 0.4.0-rc.49 |
| Found by | Whole-release review of 0.4.0, 2026-12-15 (reproduced in a browser test) |
| Golden case that should have caught it | none: this is page behaviour, not a calculation. A browser test covers it (see Fix notes) |
| Card fields | Front end · Sonnet · Size XS · Release 0.4.0 · Depends on: none |

## Steps to reproduce
1. Open a shared design: `/tote-wall?bays=3&gap=1&rows=4`.
2. In the footer, under Plans, press the tote wall's link.

## Expected
The address and the design always match (ST-04): the page opens the plan's default design (4 bays) at `/tote-wall`.

## Actual
The address becomes `/tote-wall`, but the settings and the model still show the shared design (3 bays). **Share link** then copies `/tote-wall`, so the person who opens it gets a different design from the one the panel describes.

## Fix notes
- `web/src/app/pages/plan/plan.ts`: `planId$` comes only from the route's path, and the router reuses the page when just the query changes, so `load` never runs again. Let a change of the route's query start the page afresh too (for example, build `planId$` from the path and the query together). The page's own address updates go through `Location`, not the router, so they don't set it off.
- Tests: `DF005_AC1` in `web/e2e/address.spec.ts`, at phone and desktop: open the shared design, press the footer's plan link, and the settings show the plan's defaults and the address has no query. The existing ST-04 tests still pass, including that changing a setting doesn't reload the page.

### Built
- `plan.ts`: `planId$` now also follows the route's query (path and query together, repeats dropped), so a link to the same plan with a different query starts the page afresh. The page's own `Location.replaceState` updates don't reach the router, so changing a setting still doesn't reload.
- Test: `DF005_AC1` in `web/e2e/address.spec.ts` (runs at both sizes via the Playwright projects).

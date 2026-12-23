# CR-45: A paid plan stays hidden on the live site until it is switched on

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ CR-20, EP-Paid-Plans ST-01) |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | EP-Paid-Plans PA-D29; `docs/deployment.md` |

## Intent
To let finished and half-finished paid plans ship to the live site without anyone seeing them, and switch each one on later with a small change to the live server's settings, so 0.6.0 can go live with only the free tote wall and Robert decides when each paid plan is ready.

## What changes
- **EP-Paid-Plans ST-01** made every live plan released. A live **paid** plan now also needs its id in a new server setting, `Plans:Released`, before it is served.
- **PA-D12** put three paid plans on sale with 0.6.0. They ship hidden instead (PA-D29).
- **New setting on the live stack:** `Plans__Released`, filled from `PLANS_RELEASED` in the `.env` file.

## Already built, kept as is
The one served check in `PlanCatalog` that every endpoint uses, the "not found" answer (CR-20 Req 2), UAT's `Plans__ShowUnreleased` (still shows and sells every plan), the paid lock and checkout. The site's pages already follow the plans list, so no front-end change.

## Definition of done
This change is complete when the live settings serve only the tote wall by default, adding one plan's id and restarting puts that plan on sale and no other, and UAT is unchanged.

## Verified when
1. The release image started with production settings and no `PLANS_RELEASED` lists only the tote wall. The addresses of the three paid plans show the not-found page, and Home, Plans, Legal and Support read right at both sizes.
2. The same image restarted with `PLANS_RELEASED=cold-frame` also lists the cold frame, and only that.
3. UAT still lists all four plans, and checkout still opens for a paid one.

## Requirements
1. **The rule.** A plan is served when `Plans:ShowUnreleased` is on; or it is live and free; or it is live, paid and its id is in `Plans:Released`. A `Coming` plan in the list stays hidden.
2. **One place.** The rule stays in the catalog's served check. No endpoint gets its own.
3. **Hidden means not there,** as CR-20 Req 2, for the list, detail and configure, with or without a version, and for checkout: the same 404 as a made-up id, before Stripe or the database is asked.
4. **The setting** is plan ids separated by commas. Spaces around an id don't matter; ids match exactly. Unset or empty means no paid plan is served.
5. **A wrong id never stops the site.** An id that isn't a registered paid plan is ignored, and one warning at start-up names it.
6. **Start-up log.** One line lists the paid plans that are served and the ones that are hidden, so a release can be checked from the log.
7. **Takes effect on restart.** No new version, page or button is needed.
8. **Compose and docs.** `deploy/docker-compose.yml` gains `Plans__Released: "${PLANS_RELEASED:-}"` and `deploy/.env.example` a commented example. `docs/deployment.md` gains the setting and the steps to release a plan: add the id, run `docker compose up -d app`, check the log line and the Plans page. The UAT compose file doesn't change.
9. **Local runs.** `appsettings.Development.json` turns `Plans:ShowUnreleased` on, so local work and browser tests still see every plan.
10. Not in this change: a page to switch plans on, releasing at a set time, hiding single features, or keeping a plan open for its buyers after it is hidden again.

## Assumptions
- **A plan that has sold is never hidden again.** Its buyers would lose it too. `docs/deployment.md` says so beside the setting.
- Hidden means hidden on the site. The code is in a public repository, so a plan's code can still be read there.

## Acceptance criteria
1. **CR-45.AC1** Given production settings and no `Plans:Released`, when the plans list is read, then it holds only `tote-wall`.
2. **CR-45.AC2** Given the same, when the detail, configure (with and without a version) or checkout of `drill-battery-wall`, `file-cabinet-workbench` or `cold-frame` is asked for, then the answer is the same 404 as for an unknown id, and Stripe is never called.
3. **CR-45.AC3** Given `Plans:Released` is ` cold-frame , drill-battery-wall`, then those two are served and can be bought, and the workbench is still 404.
4. **CR-45.AC4** Given an unknown id, a free plan's id or a `Coming` plan's id in the setting, then the site starts, a warning names it, and nothing more is served.
5. **CR-45.AC5** Given `Plans:ShowUnreleased` on and no `Plans:Released`, then every registered plan is served and a live paid one can be bought, as today.
6. **CR-45.AC6** Given the tote wall, then its responses are the same whatever the settings are.
7. **CR-45.AC7** Given the production compose file, then `PLANS_RELEASED` reaches the app as `Plans__Released`, and is empty when unset.
8. **CR-45.AC8** Given the start-up log, then it names the served and the hidden paid plans.

Tests that relied on a live paid plan being served by default set `Plans:Released` for it.

## Questions
(none)

## Implementation notes
**Built** (back end, `release/0.6.0`):
- `PlanCatalog`'s one served check: `ShowUnreleased`, or live and free, or live, paid and switched on (Req 1-3). Every endpoint, checkout included, already resolves through it, so no controller changed.
- `PlansServiceCollectionExtensions` reads `Plans:Released` (commas, spaces trimmed, exact ids), warns once for each id that isn't a live paid plan (Req 5) and logs `Paid plans served: ... Hidden: ...` (Req 6).
- `appsettings.Development.json` turns `Plans:ShowUnreleased` on (Req 9). `deploy/docker-compose.yml`, `deploy/.env.example` and `docs/deployment.md` carry the setting (Req 8). The UAT compose file is unchanged.

**Decisions the story left open**
- `released` on the list and detail still means "live" (`PlanIdentity.IsReleased`), so UAT's responses are unchanged.
- The start-up log with `ShowUnreleased` on lists every paid plan as served, because it is.
- `ApiFactory` switches every paid plan on unless a test says otherwise; the CR-45 tests start from the live site's empty setting.

**Not done:** "Verified when" 1-3 need the release image and UAT. The database tests were skipped locally (no Postgres); CI runs them. The homelab's live compose file needs the new `Plans__Released` line.

| AC | Proven by |
|---|---|
| CR-45.AC1-AC6, AC8 | `ReleasedPlansApiTests.CR45_AC<n>_*` |
| CR-45.AC7 | `ReleasedPlansApiTests.CR45_AC7_*` (reads the compose file; `docker compose` not run) |

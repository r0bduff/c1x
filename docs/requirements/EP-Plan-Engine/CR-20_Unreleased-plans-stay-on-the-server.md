# CR-20: Unreleased plans stay on the server

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-05, ST-08, CR-17, CR-24) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Depends on | CR-24 (the list holds only live plans) |
| Design refs | Release plan to 1.0, item 10; architecture review (server lock); paid plan preview spec ("Lock on the server, not in the page") |

## Intent
To keep every plan that isn't released off the live site entirely, so a visitor only ever sees plans they can use, because Robert's rule is that every plan shown is live (no "coming soon"), and the paid plans built from 0.5 on must not be readable from the live site before they go on sale at 1.0.

## What changes
- **CR-17** listed announced plans as `coming` teasers, and **CR-24** (built in 0.4.0) lists only live plans. The live site now lists **only released plans** (live and free, rule 1), so a paid plan marked live stays off it too.
- **ST-05 / ST-08** served every registered plan: `PlanCatalog.Get` returns any registered generator, so detail and configure answer for a plan the list leaves out. The plans list, plan detail and configure now answer only for released plans; anything else answers exactly like an unknown plan.
- **New:** UAT can be set to show unreleased plans, so Robert can test a paid plan's generator there while the live site never serves it.

## Already built, kept as is
CR-24's `Listed()` filter, the announced identities and their 404 (`AnnouncedPlansApiTests`), the `PlanNotFound` problem and the configure rate limit are all built on `release/0.4.0`. This change adds the released check inside `PlanCatalog` next to them; it doesn't replace the catalog, the controller actions or the problem responses.

## Definition of done
This change is complete when the live site's plans list holds only released plans, asking the live site for an unreleased plan in any way gets the same "not found" as a made-up name, and UAT, with its setting on, serves every registered plan for testing.

## Verified when
1. On the live settings, the plans list holds only the tote wall, and detail and configure for the two announced plans answer 404, exactly as for an unknown id.
2. On the UAT settings, the plans list also holds every registered unreleased plan (never an announced plan, which has no generator), each marked so the page can tell it apart, and each can be configured.
3. The tote wall's list entry, detail and configure responses are unchanged on both settings.

## Requirements
1. **Released.** For now, a plan is released when its status is live **and** its access is free. A paid plan is never released by this rule, even when marked live; the 0.7 checkout work replaces this rule for paid plans (release plan item 40). Released plans are the only plans the live site serves.
2. **Not released means not there.** For a plan that isn't released, `GET /api/v1/plans` leaves it out, and `GET /api/v1/plans/{id}` and `POST /api/v1/plans/{id}/configure` answer with the same 404 problem an unknown id gets (same title, same detail wording pattern, no hint that the plan exists). This holds for a request that names a version too. No input schema, part, step or summary of an unreleased plan leaves the server.
3. **Announced plans.** The announced identities from CR-17 stay in the catalog (they are where a plan's name and position live before its generator exists), but they are **never listed on either setting**: they have no generator, so a card for one would lead to a 404. A registered generator whose plan isn't released follows rule 2. When a plan's generator is registered, its announcement is removed in the same story (as `AddPlans` already says).
4. **UAT setting.** One server setting, `Plans:ShowUnreleased` (environment variable `Plans__ShowUnreleased`), default **off**. When on, every registered plan is listed and configurable as if released, and each list item and detail carries `released: false` for anything rule 1 wouldn't release. When off, the field is still present and always `true`. The live stack never sets it; the UAT stack sets it on. `docs/deployment.md` gains the setting, and the 0.5.0 release record lists "set `Plans__ShowUnreleased=true` on the UAT stack" as a homelab step, because the homelab agent owns the live compose files. The front end shows a `released: false` plan like any other plan in this release; nothing on the page reads the field yet.
5. **One place.** The released check lives in the catalog, not in each controller action, so a future endpoint (guide, PDF, builds) can't forget it.
6. **Order unchanged.** Listed plans keep CR-17's position order.
7. **API.** List items and plan detail gain `released` (boolean); the OpenAPI document and the generated client follow. Nothing else in the response shapes changes.
8. Not in this story: what a paid plan's preview shows before purchase, the purchase check, and withholding cut sizes and step text from an unpaid visitor (all 0.7, release plan items 40 to 43); the Plans page and Home cards (front end).

## Assumptions
- CR-17 and CR-24 are merged: the catalog has announced identities and positions, and the list already holds only live plans.
- The rate limit on configure (ST-08) is unchanged and applies the same way to an unreleased plan's 404.
- A plan's status and access are set in code with its generator, so changing either is a reviewed code change.

## Acceptance criteria
1. **CR-20.AC1** Given the live settings (setting off or unset), when the plans list is read, then it returns only `tote-wall`, with `released: true`.
2. **CR-20.AC2** Given the live settings, when the detail or configure of `drill-battery-wall` or `file-cabinet-workbench` is requested, then the answer is byte-for-byte the same 404 problem as for an unknown id of the same length, apart from the id in the detail text.
3. **CR-20.AC3** Given a test catalog with a generator whose access is paid and status live, on the live settings, then it is not listed and its detail and configure answer 404.
4. **CR-20.AC4** Given the same paid generator and `Plans:ShowUnreleased` on, then it is listed with `released: false` and configures normally.
5. **CR-20.AC5** Given `Plans:ShowUnreleased` on, then the announced plans are still not listed, and their detail and configure still answer 404 (they have no generator).
6. **CR-20.AC6** Given `tote-wall` on either setting, then its list entry, detail and configure responses are unchanged except for the new `released: true`.
7. **CR-20.AC7** Given the deployment contract, then `docs/deployment.md` lists `Plans__ShowUnreleased` as a UAT-only setting.
8. **CR-20.AC8** Given the live settings and the paid test generator from AC3, when configure is called with an explicit `version`, then it answers the same 404 as AC3.

## Questions
- Should announced plans be dropped from the catalog altogether instead of kept unlisted? Decided (Robert's delegation, answered by the senior dev, 2026-12-15): keep them unlisted, since the plans list and Home already ignore them and they hold each future plan's position.
- Is a UAT setting the right way for you to test paid generators before 1.0? Decided (senior dev, 2026-12-15): yes; the other choice is a separate hidden URL on the live site, which still risks leaking a plan.
- 0.5.0 card review (2026-12-15): with the UAT setting on, announced plans now stay unlisted too (the draft listed them), because CR-24 already took them off the list and a card for a plan with no generator leads to a 404. Say if you want them back on UAT.

## Implementation notes
(filled in by the build agent)

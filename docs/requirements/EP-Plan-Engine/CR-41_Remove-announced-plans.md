# CR-41: Remove "coming soon" plans and correct the project notes

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ CR-17, CR-20, CR-24) |
| Agent | Back end |
| Size | S |
| Release | 0.7.0 |
| Depends on | none |
| Design refs | Readiness review for 0.7.0 (Robert's go-ahead, 2026-12-23); product rule 1; PE-D30, PE-D37 |

## Intent
To remove the code for plans that are announced but not built, and correct the project notes that no longer match the site, so the people and agents building the next plans work from what is true, because nothing uses that code and rule 1 bans "coming soon" everywhere.

## What changes
- **CR-17 Req 2 and CR-20 Req 3** kept announced plans in the catalog, unlisted. They are removed (PE-D37). No announced plan is registered today.
- `CLAUDE.md` still says payments come in 0.7.0 and lists release contents that have moved.

## Already built, kept as is
**Hiding a built plan until it is released.** The `Coming` status, `IsReleased`, `Plans:ShowUnreleased` and the `released` field stay. The 0.8 and 0.9 plans depend on them: shown on UAT, absent from the live site until 1.0.

## Definition of done
This change is complete when a plan exists in the catalog only if it has a generator, an unreleased plan is still hidden on the live site, and `CLAUDE.md` matches the release plan.

## Verified when
1. UAT and the live settings list the same plans as before.
2. A search of `src/` for "announced" finds nothing.
3. `CLAUDE.md` says payments and the first three paid plans are in 0.6.0 and the PDF in 0.7.0.

## Requirements
1. **Catalog.** `PlanCatalog` takes only plans with a generator. Remove the announced list, its checks, its service registration and the comments that describe it.
2. **Tests.** Remove the tests and test helpers that only prove announced plans. Keep every test that proves an unreleased plan with a generator is hidden or shown (CR-20 AC1 to AC4, AC6 and AC8). A helper another test still needs stays.
3. **API unchanged.** The OpenAPI document and generated client don't change.
4. **`CLAUDE.md`.** Correct these against `BUILD-ORDER.md` and the release records: section 2's "PDF (later)"; section 3's test projects; section 4's "Payments (Stripe, 0.7.0)", "saved build records (after 1.0)", and the PDF's release; section 8's order of releases. Keep each correction to the same length or shorter.
5. Not in this change: splitting the foundational decisions into `docs/adr/`, or any wording on the site.

## Assumptions
- No plan is registered as announced. If one is, stop and ask.

## Acceptance criteria
1. **CR-41.AC1** Given the registered plans, then the plans list on both settings is the same as before the change.
2. **CR-41.AC2** Given a plan with a generator and status `Coming`, then the live settings answer 404 for it and the UAT setting lists it with `released: false`.
3. **CR-41.AC3** Given `src/`, then no code or comment refers to announced plans (a stated manual check).
4. **CR-41.AC4** Given the OpenAPI document, then it is unchanged.
5. **CR-41.AC5** Given `CLAUDE.md`, then each statement in Req 4 agrees with `BUILD-ORDER.md` (a stated manual check).

## Questions
(none)

## Implementation notes
**Built.** `PlanCatalog` takes only generators (constructor: `plans, showUnreleased, released`). The announced list, its checks, the `PlanIdentity` service registration and their comments are gone. No plan was registered as announced.

**Tests.** AC1 `CR41_AC1_BothSettingsListTheSamePlansAsBefore`; AC2 `CR41_AC2_AComingPlanIs404OnTheLiveSettingsAndListedUnreleasedOnUat`. AC3 (manual): a search of `src/` for "announced" finds nothing. AC4: the existing API client check passes and `openapi.json` is unchanged. AC5 (manual): each Req 4 line compared with `BUILD-ORDER.md` and the release records.

`ComingSoon`, `ApiFactory.Announced`, CR-20 AC2 and AC5 and the announced-only CR-17 and CR-24 tests are removed. The summary, price and time startup checks were proven through announced plans, so they now use a registered plan. `AnnouncedPlanTests` is renamed `PlanListTests` and `AnnouncedPlansApiTests` is `ListedPlansApiTests`.

**Choices.** Saved builds shipped in 0.6.0, so `CLAUDE.md` now says only "build records" are after 1.0.

**Review.** A leftover "teaser" comment on `PlanStatus.Coming` was corrected (AC3). `docs/deployment.md` and three `Plans.Data.Tests` setups no longer mention announced plans. `CLAUDE.md` now puts the sheet layout in 0.6.0, as `BUILD-ORDER.md` does. CR-20 AC3 compares the configure 404 body again.

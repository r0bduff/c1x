# CR-13: Saved builds open on the version they were saved with

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Change request (→ ST-08, ST-09, ST-10) |
| Agent | Front end |
| Size | M |
| Release | 0.7.0 |
| Depends on | [DF-010](../defects/DF-010_Two-builds-of-one-plan.md) (one build per plan) |
| Design refs | Readiness review for 0.7.0 (Robert's go-ahead, 2026-12-23); PA-D20; design doc §5.7; foundational decision 2 |

## Intent
To open a saved build on the plan version it was saved with, so the builder's cut list and finished steps stay right after we improve a plan, because the site records the version today but always opens the newest one.

## What changes
- **ST-08**'s My plans row opens a saved build at its size only. It now also carries the version.
- **ST-10**'s build guide and step player ask for the newest version. They now ask for the version in the address.
- **EP-Plan-Engine ST-08**'s plan description answers for the newest version only. It gains an optional version. This small back-end change is part of this card.

## Already built, kept as is
The version is stored with each build and returned by `/me`; configure already accepts a version; owning a plan opens every version of it.

## Definition of done
This change is complete when a build saved on version 1 still shows version 1's numbers, steps and ticks after version 2 is released.

## Verified when
1. On UAT, a saved tote wall opens from My plans with its ticks, as today.
2. In the browser tests, with a plan that has two versions, a build saved on version 1 opens with version 1's cut list and ticks.
3. A new build of that plan uses version 2.

## Requirements
1. **The address.** The build guide, step player and save page accept `version` in the address. With none, they use the newest version, so every existing link works as it does now.
2. **My plans** adds `version` to a saved build's link only when it isn't the newest version, and shows that build's size from its own version.
3. **Stay on it.** Moving between the guide and the step player keeps `version`. Both the plan's description and its result come from that version, so defaults left out of the address mean what they meant when the build was saved.
4. **Ticks** are matched and saved under that version, on the device and on the server.
5. **Edit plan** goes to the plan page at the same sizes, without `version`: changing the size moves the build to the newest version (DF-010 Req 2).
6. **A version that doesn't exist** shows the page-not-found page, never another version's numbers.
7. **API.** `GET /api/v1/plans/{id}` takes an optional `version` and answers 404 for one that isn't served. The lock and `owned` work as for the newest. The OpenAPI document and client follow.
8. **Reserved word.** The catalog refuses to start if a plan has an input called `version`.
9. Both sizes: 375 × 812 with touch and 1280 × 800. Nothing on the pages looks different.
10. Not in this change: a second version of any plan, telling a builder a newer version exists, or moving a build to it.

## Assumptions
- Old plan versions stay registered (ST-09).

## Acceptance criteria
1. **CR-13.AC1** Given a plan with versions 1 and 2 and a build saved on version 1, when it is opened from My plans, then the guide shows version 1's cut list, and its finished steps are ticked, at both sizes.
2. **CR-13.AC2** Given that guide, when the step player is opened and a step is finished, then the progress is saved to the same build.
3. **CR-13.AC3** Given an address with no `version`, then the newest version is used.
4. **CR-13.AC4** Given version 2 changed a default that the saved address leaves out, then the version 1 build keeps version 1's default.
5. **CR-13.AC5** Given a version that doesn't exist, then the page-not-found page shows.
6. **CR-13.AC6** Given a paid plan the device doesn't own, when version 1 is asked for, then the answer is locked as for the newest version.
7. **CR-13.AC7** Given a plan with an input called `version`, then the catalog doesn't start and names the plan.
8. **CR-13.AC8** Given the guide on version 1, when "Edit plan" is pressed, then the plan page opens at the same sizes with no `version`.

## Questions
(none)

## Implementation notes

**Built**
- `GET /api/v1/plans/{id}?version=` answers that version, with the same released check, lock and `owned` as the newest, and 404 when it isn't served. The OpenAPI document and client follow. The catalog refuses an input called `version`.
- The guide, step player and save page read `version` from the address and ask both the description and the result for it. My plans and "Keep my build" add it only for a build older than the newest version.

**Choices the story left open**
- `version` must be a whole number from 1. Anything else (`abc`, `0`) is the page-not-found page.
- On an older version, "Edit plan" and a change of size spell out every value of the size, so a default the newest version changed can't alter it. The plan page then drops what equals its own defaults.
- A change of size moves the build to the newest version (DF-010), so `version` leaves the address. The newest version's own page makes the change, so the size is saved the way every other link writes it.
- The guide with no `version`, on a device whose build is older, treats it as another build (DF-010): "Change your build?" when something is done, even at the same size; a silent move when nothing is.

**Tests**
- AC1, AC2, AC3, AC4, AC5, AC8: `web/e2e/saved-versions.spec.ts`, at 375 × 812 with touch and 1280 × 800.
- AC6: `CR13_AC6_AnOlderVersionOfAPaidPlanIsLockedAsTheNewestIs` (`PaidLockApiTests`).
- AC7: `CR13_AC7_AnInputCalledVersionFailsRegistrationNamingThePlan` (`PlanCatalogTests`).
- Not automated: "Verified when" 1, a saved tote wall opening from My plans on UAT.

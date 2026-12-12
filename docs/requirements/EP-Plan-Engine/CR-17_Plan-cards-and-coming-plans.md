# CR-17: The plans list has what the cards need

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-05, ST-08) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only. Release [0.4.0](../releases/REL-0.4.0.md). |
| Depends on | none |
| Design refs | EP-Plan-Engine design doc §5.1 (`PlanStatus`); design artifact, Plans page |

## Intent
To have the plans list return a one-line description for every plan and include plans that are announced but not built, so the Plans page can draw its cards ("Ready to plan" and "In the shop") from the API, because today the list has names only and a plan with no generator can't be listed at all.

## What changes
- **ST-05** listed only plans that have a generator, in catalog (id) order. The list now also holds announced plans and sorts by a declared position.
- **ST-08** returned name, status, access and category per plan. It now also returns a one-line summary.

## Definition of done
This story is complete when `GET /api/v1/plans` returns the tote wall with its description and two announced plans marked coming, in a fixed order, and asking to configure an announced plan gets the same answer as an unknown plan.

## Verified when
1. The list shows three plans in order: Tote wall (live, with a description), then the two announced ones (coming).
2. The detail and configure calls for an announced plan return "not found".
3. The tote wall's detail and configure responses are unchanged.

## Requirements
1. **Description.** A plan's identity gains a required one-line `summary` (plain text, up to 140 characters, no markup). The tote wall's proposed text, from the design: "Wall shelving for 27-gallon storage totes that slide out like drawers, sized to your wall and ceiling." The list and the plan detail both return it.
2. **Announced plans.** The catalog also holds a plain list of identities beside the generators ("announced"), never a generator with an empty schema, so looking one up fails like any unknown id. It always has status `coming`, and it is listed. The two the design shows: "Power tool & battery rack" and "File cabinet workbench", each with the summary "Plan being drawn up now." (ids `drill-battery-wall` (the Home and About epic now depends on this id) and `file-cabinet-workbench`).
3. **Not configurable.** `GET /plans/{id}` and `POST /plans/{id}/configure` for an announced plan answer exactly as for an unknown id (404 problem). No input schema is invented for them.
4. **Order.** Each plan declares a `position` (whole number); the list sorts by it, live and announced together. Card numbers (PLAN_01…) come from it, so it can't depend on registration order.
5. **Registration stays one place.** Adding a real plan later means registering it and removing its announcement; nothing else changes.
6. **API.** The list items gain `summary`; the OpenAPI document and generated client follow. Nothing else in the list or detail shapes changes.
7. Not in this story: card pictures (the front end draws the default build from a configure call), plan categories beyond what exists, access rules.

## Assumptions
- `PlanStatus.Coming` exists and means "listed as a teaser" (design doc §5.1); this story makes it usable.
- The catalog refuses duplicate ids at startup; announced plans follow the same rule.

## Acceptance criteria
1. **CR-17.AC1** Given the running catalog, when the plans list is read, then it returns three items in this order: `tote-wall` (live), `drill-battery-wall` (coming), `file-cabinet-workbench` (coming), each with its `summary`.
2. **CR-17.AC2** Given the list is read twice, then the order is the same both times.
3. **CR-17.AC3** Given `drill-battery-wall`, when its detail or configure is requested, then the answer is the same 404 an unknown id gets.
4. **CR-17.AC4** Given an announced plan registered with an id a live plan already uses, then startup fails with a clear message, as for any duplicate.
5. **CR-17.AC5** Given a summary over 140 characters or empty, then registration fails at startup.
6. **CR-17.AC6** Given `tote-wall`, then its detail and configure responses are unchanged except for the new `summary` field on detail.

## Questions
- (none) Ids and names confirmed 2026-12-12: `drill-battery-wall` ("Power tool & battery rack") and `file-cabinet-workbench` ("File cabinet workbench"), summary "Plan being drawn up now."

## Implementation notes
**Built.** `PlanIdentity` gains required `Summary` (max 140) and `Position`. `IPlanCatalog.Listed()` returns live plans (latest version) and announced ones by position, then id. `PlanCatalog` takes announced identities as an optional second argument and checks them with the same identity rules as live plans, plus: status must be Coming, no id shared with a live plan, no id announced twice. The list items and plan detail return `summary`. `GET /plans/{id}` and configure are unchanged, so an announced id is a 404 like any unknown id.

**Decisions left open by the story.**
- Announced plans are registered in `AddPlans` as `PlanIdentity` singletons (one line each), so the test factory can drop them with the live plans. Both get category "Storage" and access Free, since the story didn't say.
- Positions: tote-wall 1, drill-battery-wall 2, file-cabinet-workbench 3.
- `IPlanCatalog.List()` still returns generators only; nothing else changed there.

**Outside the back end (needed to keep the web checks green).** Regenerated `web/src/app/api/` (`openapi.json`, `schema.ts`); added `summary` to the typed sample in `plans-api.spec.ts` and to `web/src/testing/fixtures/plans.json`; re-recorded `tote-wall-plan.json`. `plans.json` still lists only the tote wall, because adding the announced plans is a Plans page change (front end).

**Tests.** `AnnouncedPlanTests` (core): AC1, AC2, AC4, AC5 (empty, 140 ok, 141 fails), announced must be Coming. `AnnouncedPlansApiTests` (real registrations): AC1 and AC2 (order, summaries, same twice), AC3 (detail and configure 404), AC6 (tote wall summary). AC6's "unchanged" part is held by the re-recorded fixture test, which differs from before only by `summary`.

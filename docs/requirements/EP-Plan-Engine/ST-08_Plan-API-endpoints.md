# ST-08: Plan API endpoints

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-05, ST-07 |
| Design refs | design doc §5.6; CLAUDE.md ADR 6–8; [decisions.md](decisions.md) PE-D1, PE-D14 |

## Intent
To expose the engine through three web endpoints (list plans, describe a plan, configure a plan), so the configurator and guide can show and adjust any plan, because every screen should talk to one generic API rather than to plan-specific code.

## Definition of done
This story is complete when a client can list plans, fetch any plan's inputs and tote options, and post inputs to get back clean values, notices, validation messages and the full model, all documented in OpenAPI.

## Verified when
1. `GET /api/v1/plans` lists the registered plans.
2. Posting `width: "30.3"` to configure returns `30.5` with a "snapped" notice and parts with display strings like `30 1/2"`.
3. Hammering configure past the rate limit returns 429; health still returns 200.

## Requirements
1. **`GET /api/v1/plans`** → 200: latest version of each plan with `id`, `version`, `name`, `status` (`live`/`coming`), `access` (`free`/`paid`), `category`. Empty list when none.
2. **`GET /api/v1/plans/{id}`** → 200: identity, `inputs` (every ST-04 definition field, enums as lowercase strings) and `catalogs` (active options for each catalog the schema references; totes carry `id`, `displayName`, `brand`, `store`, `verified`, `rimWidth`, `depth`, `heightWithLid`, `lipHeight`). Unknown id → 404 ProblemDetails.
3. **`POST /api/v1/plans/{id}/configure`**:
   - Body `{ "version": 1 | null, "inputs": { "<key>": "<value>" }, "groups": { "<key>": [ { … } ] } }`. Values as strings (like URL query values); JSON numbers also accepted.
   - 200 for `ok` and `invalid`: `plan` (`id`, `version`), `outcome`, `inputs` (canonical), `notices`, `validation`, `reference` (snapshot); when `ok` also `parts`, `hardware`, `steps`, `summary`; when `invalid` those four are empty arrays.
   - Parts carry all Core fields (including `cuts` and `group`) plus computed `size`, `faceAxes` and display strings `lengthText`, `widthText`, `thicknessText`; numeric summary values carry `text`.
   - Unknown plan/version → 404; malformed JSON → 400 (ProblemDetails). Decimals serialize as JSON numbers.
4. **Rate limiting** on configure only: fixed window per client IP (`CF-Connecting-IP` when present, else remote address); `RateLimiting:Configure:PermitLimit` / `WindowSeconds`, default 120 per 60 s; over the limit → 429.
5. **OpenAPI:** all three endpoints and DTOs in `/openapi/v1.json` with accurate types (string enums, correct nullability, cut variants), ready for TypeScript client generation. Cuts are a polymorphic type with a `kind` discriminator (`hole`, `slot`, `clip`) so the generated client gets a proper union type.
6. **Registration:** one `AddPlans()` extension registers the catalog and pipeline; real plans are added there by their own epics. Nothing in the API names a specific plan.
7. **Tests:** new `tests/Plans.Api.Tests` with `WebApplicationFactory`, substituting the ST-05 fake plan and in-memory provider (no database), added to `Plans.sln`.
8. Not in this story: build records and guide endpoints, TypeScript client, any `web/` change.

## Assumptions
- ST-05 (pipeline, fake plan, in-memory provider) and ST-07 (database and provider) are done.
- The controller-based style of `HealthController` is the pattern to follow.
- Cloudflare Tunnel fronts production, so the client IP arrives in `CF-Connecting-IP`.

## Acceptance criteria
1. **ST-08.AC1** With the fake plan registered, `GET /api/v1/plans` lists `test-shelf` v1 with lowercase enum strings.
2. **ST-08.AC2** `GET /api/v1/plans/test-shelf` returns every input with its type-specific fields and the `totes` catalog from the in-memory provider.
3. **ST-08.AC3** A valid configure body → 200, `outcome: ok`, parts with `size`, `faceAxes`, `lengthText` and `cuts`, summary values with `text`.
4. **ST-08.AC4** A body triggering the fake error → 200, `outcome: invalid`, the error in `validation`, and empty `parts`, `hardware`, `steps`, `summary`.
5. **ST-08.AC5** `"width": "30.3"` on a ½" input → `inputs.width` `30.5` and a `snapped` notice.
6. **ST-08.AC6** Unknown plan id → 404 ProblemDetails on both plan endpoints.
7. **ST-08.AC7** With the permit limit set to 2, the third configure call in a window → 429; `GET` endpoints are not limited.
8. **ST-08.AC8** `/openapi/v1.json` (Development) contains the three paths and the configure response schema.
9. **ST-08.AC9** `GET /api/v1/health` still returns 200.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

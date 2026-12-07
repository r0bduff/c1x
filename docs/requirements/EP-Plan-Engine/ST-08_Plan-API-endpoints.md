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
None of these block the story; each was built the way the story text says, or as noted.

1. **Trusting `CF-Connecting-IP` (Req 4).** The limiter uses the header whenever it holds an IP address, as Req 4 says. That is safe only while the tunnel is the only way to reach the app (true today: the container port is never published). If the app is ever reachable without Cloudflare, anyone could send a new header value on each call and never be limited. Should a later CR trust the header only from the cloudflared peer, and key IPv6 clients by their /64 (one household can rotate addresses within it)?
2. **CR-E formats (count, sq ft).** The paper test proposes CR-E (pending Gate PE-G1) for the `text` of `count` and `sqft` values. Built to that proposal: count = the plain number (`25`), sq ft = one decimal place, midpoint away from zero, ` sq ft` (`15.8 sq ft`). If Robert rules otherwise at the gate, only `Contracts/DisplayText.cs` and its test change.

## Implementation notes
Built on `story/EP-Plan-Engine/ST-07` (PR #15, unmerged), so the PR is stacked on it.

- **Where things are (`src/Plans.Api`).** `Controllers/PlansController.cs` (the three endpoints; HTTP mapping only). `Contracts/` holds the DTOs: `PlanSummaryDto`, `PlanDetailDto` (+ `CatalogsDto`, `ToteOptionDto`), `InputDto` and its five variants, `ConfigureRequest` (+ its lenient value converters), `ConfigureResponseDto` (+ notices, validation, reference snapshot, hardware, steps, summary values and cells), `PartDto` (+ cuts) and `DisplayText`. `Configuration/` holds `AddPlans()`, `ApiJson` (the one JSON style), `ConfigureRateLimit` and `OpenApiSchemaFixes`. Core is unchanged.
- **Registration (Req 6).** `AddPlans()` registers the plans (none yet; EP-Tote-Wall adds one line), the `IPlanCatalog` built from every registered `IPlanGenerator`, and `PlanEngine`. `Program.cs` builds the catalog right after start-up, so a broken plan stops the deploy instead of failing a user's first request.
- **Wire format.** camelCase properties; decimals are JSON numbers (`NumberHandling = Strict`, so numbers are never read from or described as strings); enums are lowercase strings: kebab-case (`lumber-treated`, `slide-in`, `catalog-ref`, `u-min-v-max`, as PE-D8 writes them), except units, which use their story names (`in`, `count`, `sqft`, `each`, `ft`). Nullable fields are always present, as `null` when empty.
- **Polymorphic types.** Inputs carry a `type` discriminator (`number`, `choice`, `bool`, `catalog-ref`, `repeating-group`); cuts carry `kind` (`hole`, `slot`, `clip`); summary values carry `kind` (`single`, `table`) and table cells `kind` (`text`, `number`). Core's own `Kind` members are internal, so the API maps each Core type to its DTO by pattern matching. `OpenApiSchemaFixes` adds `type: string` to every enum schema and lists the discriminator as required in each variant, so a generated client always gets a narrowable union. Checked by generating a client with openapi-typescript 7: `CutDto` becomes `CutDtoHoleDto | CutDtoSlotDto | CutDtoClipDto`, each with a literal `kind`.
- **Configure request.** `inputs` values may be strings, JSON numbers (kept as written, so `30.3` reaches the engine as `"30.3"` and the notice reports `30.3`; exponent forms like `3.03e1` are written out as `30.3`, because inputs read plain decimals like URL values), or `true`/`false`; `null` counts as not sent. An object or array value, a group that isn't a list of items, a non-integer `version` or cut-off JSON is a 400 `ValidationProblemDetails` (problem+json, with an `errors` map). An empty body (no JSON at all) is also a 400; `{}` uses every default.
- **Configure response.** `inputs` is the canonical text form (ST-04 Req 6), the same form a URL carries, so `inputs.width` is `"30.5"` (a string). `reference` is the snapshot: totes by input key (`tote`, `bins[0].tote`) with every spec field, stock by id. `outcome` is `ok` or `invalid`; the engine's `NotFound` becomes the 404.
- **Describe.** `catalogs.totes` lists the active totes, then any of the plan's own default totes that have been retired, matching what configure accepts (ST-05 keeps a retired default usable so shared URLs still work). It is `null` when no input (top level or in a group) picks a tote.
- **Display text.** Part `lengthText`/`widthText`/`thicknessText` and inch summary values use ST-02's `InchFormatter`; count and sq ft follow proposed CR-E (Question 2).
- **Errors.** 404 (unknown plan or version), 400 and 429 bodies are ProblemDetails. `UseExceptionHandler` makes an unexpected failure (a bug) a 500 ProblemDetails too.
- **Rate limiting (Req 4).** Built-in ASP.NET Core rate limiter, policy `configure`, applied only to the configure action. Fixed window per client: the `CF-Connecting-IP` header when it holds a valid IP address (normalised, so one address is one key), otherwise the connection's remote address. `RateLimiting:Configure:PermitLimit` / `WindowSeconds` (default 120 per 60 s, also written in `appsettings.json`); a value below 1 stops start-up. A rejected call gets 429 ProblemDetails and a `Retry-After` header.
- **Testing without a database (Req 7).** `Plans.Data` gained one seam: `PreparePlansDatabase()` now runs the registered `IPlansDatabaseStartup` (production: `PlansDatabaseStartup`, the same migrate-and-warm step ST-07 wrote, registered by `AddPlansData`). `tests/Plans.Api.Tests/Infrastructure/ApiFactory` starts the real `Program.cs` with a placeholder connection string (it only gets past `AddPlansData`'s fail-fast check; its host is `.invalid`, so nothing could ever connect), swaps the start-up step for a no-op and the reference data for ST-05's `InMemoryReferenceDataProvider`, and registers ST-05's `TestShelfPlan`. Production start-up is unchanged: it still fails without a connection string (ST-07's tests), and a new Data test pins that `AddPlansData` registers the real step.
- **Sharing ST-05's fakes.** `Plans.Api.Tests` references `Plans.Core.Tests`, where the fakes already live and are public for this purpose (ST-05). Moving them to a separate support project would have broken ST-05's own test that they live in its test assembly, for no gain. xUnit runs only the tests in the assembly being tested, so Core's tests still run once. Two small extra plans live in the API tests: `FormPlan` (the yes/no and repeating-group inputs the test shelf doesn't have) and a plan that throws (the 500 test).
- **Mutation checks** (each broke a test, then was restored): invalid mapped to 404; cut discriminator removed; `[EnableRateLimiting]` removed; `UseRateLimiter` removed; `CF-Connecting-IP` ignored; sq ft rounding to even; schema fixes unregistered; lenient number handling restored; an invalid result keeping steps; retired totes offered; the real database start-up not registered; unit names left kebab-case; the eager catalog build removed.

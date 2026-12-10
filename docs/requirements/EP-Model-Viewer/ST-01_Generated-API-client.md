# ST-01: Generated API client

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | – (EP-Plan-Engine ST-08 is released) |
| Design refs | [decisions.md](decisions.md) MV-D7; CLAUDE.md §2 and ADR 8; EP-Plan-Engine ST-08 |

## Intent
To give the Angular app typed calls to the plan API, generated from the API's own description, so the front end always reads the parts, summary and messages exactly as the back end sends them, because hand-written types drift and break the model silently.

## Definition of done
This story is complete when the app can list plans and configure a plan through generated, typed calls, and CI fails if the API description in the repo is out of date.

## Verified when
1. The OpenAPI document for the API is in the repo under `web/` and matches what the API produces.
2. A typed service can call `GET /api/v1/plans`, `GET /api/v1/plans/{id}` and `POST /api/v1/plans/{id}/configure`.
3. Changing an API DTO without regenerating makes CI fail.

## Requirements
1. The .NET build produces the OpenAPI document (it is not served in Production, so it can't be fetched from the live site). Commit it in `web/` (e.g. `web/src/app/api/openapi.json`).
2. Generate the TypeScript types/client from that file with a repo script (e.g. `npm run api:generate`). The tool is the builder's choice (openapi-typescript, NSwag or similar); explain it in Implementation notes.
3. A thin Angular service (e.g. `PlansApi`) wraps the three calls and returns typed results; it uses relative URLs (`/api/v1/...`) so it works on the live site, in UAT and through the dev proxy.
4. CI check: regenerate the document and the client and fail if either differs from what is committed.
5. Enums arrive as the lowercase strings ST-08 defines (`lumber-treated`, `slide-in`, `u-min-v-max`, `ft`); the generated types reflect that.
6. Not in this story: using the client in any page (ST-03, ST-04), the form.

## Assumptions
- EP-Plan-Engine ST-08's endpoints and DTOs are live (release 0.1.0).
- The Angular dev server proxies `/api` to the local API (or this story adds that).

## Acceptance criteria
1. **ST-01.AC1** `npm run api:generate` (or the chosen script) regenerates the document and client with no diff on a clean checkout.
2. **ST-01.AC2** Unit tests (with an HTTP testing backend) show the service calling each endpoint with the right method and path and returning typed data, including a part with `rotation` and `cuts`.
3. **ST-01.AC3** CI fails on a branch where a DTO property is renamed without regenerating.
4. **ST-01.AC4** No hand-written duplicate of any API type remains in `web/`.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
**Built**
- Every .NET build of the API writes `web/src/app/api/openapi.json` (`Microsoft.Extensions.ApiDescription.Server`, settings in `Plans.Api.csproj`).
- `npm run api:generate` (in `web/`) rebuilds the API and regenerates `web/src/app/api/schema.ts`.
- `PlansApi` (`web/src/app/api/plans-api.ts`) has `list()`, `get(id)` and `configure(id, request)`; short type names are in `models.ts`.
- New CI job "API client is up to date" regenerates both files and fails if they differ from what is committed.
- The dev proxy for `/api` already existed (`web/proxy.conf.json`).

**Decisions made here**
- Tool: **openapi-typescript**. It generates types only, so the service stays a few lines of plain `HttpClient`, and each cut, input and summary value is a union that narrows on `kind` / `type`. NSwag would generate classes and its own HTTP code. openapi-typescript asks for TypeScript 5 and the app is on 6, so `package.json` has an `overrides` entry; generation and the build work on 6.
- `Program.cs` skips the database steps while the build is writing the description (it runs the app's start-up with no database).
- Where `web/` is not present (the Dockerfile's API stage) no description is written.
- Existing hand-written copies now point at the generated types: the health response, the viewer's `Vec3` and assemble styles. The home switcher's own `PlanSummary` was renamed `SwitcherPlan`; it is not the API's shape.
- This front-end story touches `Plans.Api` (project file and start-up), `.gitattributes` and `ci.yml`, as requirements 1 and 4 need.

**Not done:** no page uses `PlansApi` yet (ST-03, ST-04). No screen changed, so there are no screenshots or browser tests.

**Proof**
| AC | Proof |
|---|---|
| ST-01.AC1 | CI job "API client is up to date"; run locally on the committed code: no diff. |
| ST-01.AC2 | `web/src/app/api/plans-api.spec.ts`, `ST01_AC2_…` (includes a turned part with a clip). |
| ST-01.AC3 | Same CI job. Checked by hand: renaming `PlanRefDto.Version` and regenerating changed both committed files, which fails the job; then reverted. |
| ST-01.AC4 | `web/scripts/api-types.test.mjs`, `ST01_AC4_…` (`npm run api:test`, run in CI). It matches by name: a copy under a different name would not be caught. |

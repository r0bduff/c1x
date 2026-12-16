# ST-01: Version and build info

| Field | Value |
|---|---|
| Epic | EP-Release-Pipeline |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | none |
| Design refs | [decisions.md](decisions.md) RP-D4–RP-D6, RP-D14, RP-D18 |

## Intent
To stamp every image with its version, commit and build time and report them from the API, so Robert, the QA agent and the site itself can tell exactly which build is running, because a defect or a sign-off is only meaningful against a named build.

## Definition of done
This story is complete when the system reports its version, commit, build time and environment from `GET /api/v1/health`, with values passed in at image build time and sensible values for local builds.

## Verified when
1. An image built with version `0.3.0-rc.2` and commit `a1b2c3d` reports both from `/api/v1/health`.
2. A local `dotnet run` reports the `Directory.Build.props` version with a `-local` suffix.
3. The health endpoint still returns 200 with `status: "ok"`.

## Requirements
1. Add `<VersionPrefix>0.2.0</VersionPrefix>` to `Directory.Build.props`; it is the only place the version is written (RP-D5).
2. `deploy/Dockerfile` accepts build arguments `VERSION` (full version, e.g. `0.3.0-rc.2`), `COMMIT` (short sha) and `BUILT_AT` (UTC ISO-8601), and bakes them into the published app. Without them the build still succeeds: version = `VersionPrefix` + `-local`, commit `unknown`, built-at the build time.
3. `GET /api/v1/health` returns `{ "status": "ok", "version", "commit", "builtAt", "environment" }`. `environment` is the ASP.NET environment name (`Production`, `UAT`, `Development`). Keep the endpoint unauthenticated, cheap and free of database calls.
4. The OpenAPI document is served in `Development` and `UAT` (not `Production`).
5. Document the response in the OpenAPI description.
6. Not in this story: workflows (ST-02), anything in `web/` (ST-04).

## Assumptions
- The current Dockerfile and `HealthController` are the starting point.
- ASP.NET accepts the custom environment name `UAT`.

## Acceptance criteria
1. **ST-01.AC1** With build info version `0.3.0-rc.2`, commit `a1b2c3d`, built-at `2026-12-07T15:00:00Z`, the health response contains exactly those values and `status: "ok"`.
2. **ST-01.AC2** With no build info supplied, `version` is `0.2.0-local` (from `VersionPrefix`) and `commit` is `unknown`.
3. **ST-01.AC3** `environment` reflects the configured environment name, including `UAT`.
4. **ST-01.AC4** `/openapi/v1.json` returns 200 in `UAT` and 404 in `Production`.
5. **ST-01.AC5** `docker build` with the three build arguments produces an image whose health endpoint reports them (manual check, stated in the PR).

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
- **How the build info travels:** `deploy/Dockerfile` build arguments `VERSION`, `COMMIT`, `BUILT_AT` → MSBuild properties `BuildVersion`, `BuildCommit`, `BuiltAt` on `dotnet publish` → `[AssemblyMetadata("C1x.Version" | "C1x.Commit" | "C1x.BuiltAt")]` in `Plans.Api.dll` (see `Plans.Api.csproj`) → `BuildInfo.FromAssembly`, registered once as a singleton → `HealthController`.
- **Fallbacks:** the csproj turns a missing `BuildVersion` into `$(VersionPrefix)-local` and a missing `BuildCommit` into `unknown`. A missing `BuiltAt` is computed by the Dockerfile (`date -u`) for image builds; for a plain local build `BuildInfo` uses the assembly file's write time, so a local build doesn't recompile on every run just to change a timestamp.
- **`builtAt` is a string**, passed through exactly as given, so the response is `"2026-12-07T15:00:00Z"` rather than a reformatted date.
- **OpenAPI in UAT:** mapped when the environment is Development or `UAT` (`AppEnvironments.Uat`). In Production `/openapi/*` has its own 404 fallback, like `/api/*`. `/openapi/v1.json` would 404 anyway (the SPA fallback skips paths with a file extension), but an extensionless `/openapi/...` would otherwise get `index.html` with a 200. AC4 is tested with a `wwwroot` holding an `index.html`, as in the real image.
- **Response documented** with `[EndpointSummary]`, `[EndpointDescription]`, `[ProducesResponseType<HealthDto>]` and a `[Description]` on each field.
- **Tests:** `tests/Plans.Api.Tests/HealthTests.cs` (AC1–AC3, ST-08 AC9 extended to check `status: "ok"`) and `OpenApiTests.cs` (AC4, Req 5). AC5 needs Docker, which wasn't available to the build agent; the manual check is in the PR. (CI's *Docker image builds* job, which this note once named, was removed by EP-Site-Shell/ST-10; *UAT stack starts* now builds the image.)

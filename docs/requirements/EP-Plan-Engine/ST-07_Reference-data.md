# ST-07: Reference data: totes and lumber

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-05 |
| Design refs | design doc §5.5; CLAUDE.md ADR 5; [decisions.md](decisions.md) PE-D12, PE-D16, PE-D17, PE-D18 |

## Intent
To store real-world facts (tote sizes and actual lumber dimensions) in the database, so the user can pick a tote they own and get plans built from true board sizes, because those facts change and grow without code changes and must never shift underneath a saved build.

## Definition of done
This story is complete when the running app has a migrated PostgreSQL database seeded with the Greenmade 27 gal tote and 2x4 stock, and plans can read them through the Core reference-data interface.

## Verified when
1. Starting the app against an empty database creates the tables and seed rows.
2. The provider returns the Greenmade 27 gal with its measured sizes and marked verified.
3. A retired tote no longer appears in the picker list but can still be looked up by id.

## Requirements
1. Add EF Core and Npgsql to `Plans.Data` (versions matching `global.json`'s .NET). `Plans.Data` references `Plans.Core`; Core references nothing.
2. **Tables** (snake_case):
   - `tote_models`: `id` (text key, e.g. `greenmade-27`), `brand`, `model`, `store`, `nominal_gallons`, `rim_width`, `depth`, `height_with_lid`, `lip_height`, `rim_thickness` (lengths `numeric(8,4)` inches), `verified`, `verified_by`, `verified_on` (nullable date), `source_note`, `retired` (default false), `created_at`.
   - `lumber_stock`: `id` (e.g. `2x4`, `2x4-treated`), `display_name`, `actual_thickness`, `actual_width`, `treated`, `retired`, `created_at`; `lumber_stock_lengths` (`stock_id`, `length` inches).
3. **Immutability:** no code path updates or deletes these rows. A correction is a new row with a new id (e.g. `greenmade-27-r2`) plus `retired = true` on the old row, both in a migration. State this in an XML doc comment on each entity.
4. **Seed (in the migration):**
   - Tote `greenmade-27`: Greenmade, "27 gal", Costco, 27, rim width 20.25, depth 30, height with lid 14.5, lip height 12.875, rim thickness 1.25, verified, verified by "Robert (own build)", verified on 2026-11-18, note "Measured from Robert's basement tote wall build."
   - Stock `2x4`: "2x4 (kiln-dried stud)", 1.5 × 3.5, not treated, lengths 96, 120, 144, 192.
   - Stock `2x4-treated`: "2x4 pressure-treated", 1.5 × 3.5, treated, lengths 96, 120, 144, 192.
   - No other totes (TW-D17).
5. **`EfReferenceDataProvider`** implements `IReferenceDataProvider`; active lists exclude retired rows, lookups by id include them.
6. **Wiring in `Plans.Api`:** DbContext with `ConnectionStrings:Plans` (env `ConnectionStrings__Plans`); provider registered; pending migrations applied at startup (PE-D16); clear startup failure if the connection string is missing. `deploy/docker-compose.local.yml` (and `.env.example` if needed) give local runs a working database.
7. **Tests:** new `tests/Plans.Data.Tests` against real PostgreSQL via Testcontainers, added to `Plans.sln` so CI's `dotnet test Plans.sln` runs it.
8. **Migrations follow PE-D18** (additive only). The first migration creates everything, so this is about setting the pattern: the PR notes how the previous image would behave against the migrated database.
9. **Caching allowed:** because reference rows only change through a migration (which means a new release and restart), the provider may cache them in memory for the life of the process instead of querying on every configure call.
10. Not in this story: editing screens or endpoints, prices, sheet goods (pending the paper test), other totes.

## Assumptions
- ST-05 (Core reference-data interface and specs) is done.
- PostgreSQL is available locally through Docker and on GitHub's Ubuntu runners. **Prerequisite for Robert:** Docker Desktop installed on the dev PC before this story starts. After it merges, `dotnet run` needs a database (`docker compose -f docker-compose.yml -f docker-compose.local.yml up db` from `deploy/`), and the Data tests need Docker running.
- Production already supplies `ConnectionStrings__Plans` and a healthy Postgres 18 (`depends_on: service_healthy`), so app start can migrate safely.
- PE-D12, PE-D16, PE-D17 and TW-D17 (Greenmade + custom at launch) stand.

## Acceptance criteria
1. **ST-07.AC1** On a fresh database, app start applies migrations and the seed rows exist.
2. **ST-07.AC2** Active totes are exactly `greenmade-27` with the seeded values, `Verified` true.
3. **ST-07.AC3** A tote inserted as retired is absent from active totes and returned by id.
4. **ST-07.AC4** Stock `2x4` is 1.5 × 3.5 with lengths 96, 120, 144, 192.
5. **ST-07.AC5** `Plans.Data` has no method that updates or deletes tote or stock rows.
6. **ST-07.AC6** `dotnet test Plans.sln` passes locally (Docker running) and in CI.

## Questions
Raised by the build agent (2026-12-06). Neither blocks the story; both were built as written.

1. **`numeric(8,4)` and 1/32" measurements.** Req 2 fixes lengths at `numeric(8,4)`, i.e. to 1/10000". Every current value fits exactly (sixteenths need 4 places), but a 1/32" measurement (e.g. 1.03125) needs 5, and PostgreSQL would silently round it to 1.0313. *Built:* `numeric(8,4)` as specified. Should lengths be `numeric(9,5)` so 1/32" round-trips? Widening a numeric is a safe change later too, but it's cheapest now, before any data exists.
2. **Release prerequisite (homelab).** After this story the app refuses to start without `ConnectionStrings__Plans` and a reachable database. The repo's compose supplies both (Postgres 18, `depends_on: service_healthy`); the homelab's live compose is noted as differing (Postgres 17). Before `epic/EP-Plan-Engine` merges to `main`, the homelab stack should be checked for the connection string and health gate. Postgres 17 works for this schema, but CI tests on 18; should the homelab move to 18, or CI pin 17?

## Implementation notes
Built on `epic/EP-Plan-Engine` at `1760f6b` (ST-01 to ST-06 merged). Built **without local Docker** (epic.md): the PostgreSQL tests run in CI on the PR; locally they skip with a reason.

- **Where things are.** `src/Plans.Data`: entities and their table mappings in `Reference/` (`ToteModel`, `LumberStock`, `LumberStockLength`, `*Configuration.cs`), the seed rows in `Reference/ReferenceSeed.cs`, `PlansDbContext.cs`, the generated migration in `Migrations/`, `EfReferenceDataProvider`, and `ServiceCollectionExtensions` (`AddPlansData`, `PreparePlansDatabase`). `Program.cs` calls those two. Core is unchanged and still references nothing.
- **Seed changes.** The seed rows live in `Reference/ReferenceSeed.cs` (EF `HasData`). A correction adds the new row there and flips `Retired` on the old one there; `dotnet ef migrations add` then generates an `InsertData` and an `UpdateData` of `retired` only, so code, snapshot and database stay in step.
- **Column types.** Lengths are `numeric(8,4)` as the story says. `nominal_gallons` (not a length) is `numeric(6,2)`; text columns are `text`; `verified_on` is `date`; `created_at` is `timestamptz` defaulting to `now()`. Seed rows carry a fixed `created_at` (2026-12-06 UTC) so the migration is deterministic. `retired` defaults to false.
- **Tote display name.** `tote_models` has no display-name column, but Core's `ToteSpec.DisplayName` is required, so the provider composes it as `"{brand} {model} ({store})"`, e.g. "Greenmade 27 gal (Costco)", the same form ST-05's in-memory fake uses. A column can be added later (additively) if names need hand-editing.
- **Immutability (Req 3, AC5), enforced three ways:** entity properties are init-only and a stock's `Lengths` is read-only (no code can change a loaded row); `PlansDbContext.SaveChanges` refuses any modified or deleted reference row, and any length added to a stock that isn't itself new; the provider reads with `AsNoTracking`. Set-based SQL (`ExecuteUpdate`, `ExecuteDelete`, raw SQL) would bypass the SaveChanges check, so a test scans Plans.Data's hand-written source for update/delete/raw-SQL calls. Migrations are excluded from that scan, because a future correction migration retires the old row by design.
- **Decimal scale.** PostgreSQL returns `numeric(8,4)` values with their scale (`20.2500`, `96.0000`). They're equal as numbers but print and serialize with the zeros, which would make the reference snapshot (PE-D12) differ from the same values written in code. The provider strips trailing zeros when it builds specs.
- **Migration drift.** A test fails if the entity model has changes no migration captures (`HasPendingModelChanges`), so a mapping change can't reach production without its migration.
- **Provider and caching (Req 5, Req 9).** Rows are read once (on first use; the app warms this at startup) and served from memory. A failed read isn't cached, so the next call retries. Lists are in ordinal id order. Retired rows are left out of active lists, included in by-id lookups.
- **Startup (Req 6, PE-D16).** `AddPlansData` stops start-up with a message naming `ConnectionStrings__Plans` when the connection string is missing or blank. `PreparePlansDatabase` applies pending migrations, then loads the reference data, before any request is served.
- **Local runs.** `deploy/docker-compose.local.yml` now publishes the database to `127.0.0.1:5432` only; `appsettings.Development.json` points `dotnet run` at it with the `.env.example` placeholder password (local only; production gets `ConnectionStrings__Plans` from compose). `dotnet-tools.json` pins `dotnet-ef` 10.0.15 for adding migrations (`dotnet tool restore`, then `dotnet ef migrations add <Name> --project src/Plans.Data`).
- **Tests.** New `tests/Plans.Data.Tests` (in `Plans.sln`). It references Plans.Api too, so AC1 starts the real app (`WebApplicationFactory`) against an empty PostgreSQL 18 database from Testcontainers. Database tests use `[DockerFact]`: skipped locally when Docker isn't reachable, always run when `CI=true` (a missing Docker then fails them).
- **PE-D18 (Req 8).** This first migration only adds three tables and their seed rows. The previous image (before ST-07) has no EF and never reads the database, so pinning it back (`APP_IMAGE=…:sha-<previous>`) against the migrated database runs exactly as before; the new tables are just unused. Later reference-data changes follow the same pattern: insert new rows, set `retired = true` on old ones, never drop or retype.

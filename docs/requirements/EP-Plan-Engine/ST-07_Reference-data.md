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
(none)

## Implementation notes
(filled in by the build agent)

# EP-Plan-Engine

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Active |
| Branch | `epic/EP-Plan-Engine` |
| Agents | Back end |
| Key | `PE` |
| Design | [plan engine design](../../superpowers/specs/2026-12-06-plan-engine-design.md) §5.1–5.7 |

## Why

C1X will carry many configurable plans. Every plan must run on the same machinery so that adding a plan means writing one C# class plus reference data, and nothing else changes: not the form, the viewer, the guide or the API. This epic builds that machinery. It ships no plan of its own; EP-Tote-Wall is the first plan on it.

## Goals

- One plan contract (`IPlanGenerator`) with identity, input schema, validation and generation.
- One standard result shape (parts, hardware, steps, summary, validation) that every downstream feature consumes.
- Generic input handling: defaults, snapping to steps, clamping, conditional and optional inputs, with notices instead of silent changes.
- Shared rules (ceiling, reach, tip-over) that plans call for consistent warnings.
- Reference data for totes and lumber in PostgreSQL, immutable once used.
- `GET /api/v1/plans`, `GET /api/v1/plans/{id}`, `POST /api/v1/plans/{id}/configure`.

## Non-goals

- Any specific plan (EP-Tote-Wall).
- Build records, short links, the guide, caching of guides (EP-Builds-and-Guide).
- Cut-list optimization (EP-Cut-Optimizer).
- The TypeScript client and any `web/` change (EP-Configurator).
- Accounts, access enforcement, prices.

## Anti-goals

- Anything plan-specific in platform code.
- Exceptions for validation failures (validation is data).
- Core referencing EF Core, ASP.NET Core or any other project.

## Stories

| ID | Title | Agent | Status |
|---|---|---|---|
| [ST-01](ST-01_Paper-test-the-contract.md) | Paper-test the plan contract | Back end (analysis) | In Progress |
| [ST-02](ST-02_Units-formatting-and-snapping.md) | Units: formatting and snapping | Back end | In Review |
| [ST-03](ST-03_Plan-result-model.md) | Plan result model | Back end | Ready |
| [ST-04](ST-04_Input-schema-and-normalization.md) | Input schema and normalization | Back end | In Progress (ahead of Gate PE-G1; stacked on ST-02) |
| [ST-05](ST-05_Plan-contract-catalog-and-pipeline.md) | Plan contract, catalog and configure pipeline | Back end | Ready |
| [ST-06](ST-06_Rules-library.md) | Rules library | Back end | Ready |
| [ST-07](ST-07_Reference-data.md) | Reference data: totes and lumber | Back end | Ready |
| [ST-08](ST-08_Plan-API-endpoints.md) | Plan API endpoints | Back end | Ready |

Order and gates: [BUILD-ORDER.md](../BUILD-ORDER.md).

## Release

All stories `Done` → Robert merges `epic/EP-Plan-Engine` into `main`. The endpoints go live with an empty plan catalog, which is harmless; the health check and existing pages are unaffected.

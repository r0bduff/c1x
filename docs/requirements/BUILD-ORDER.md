# Build order

The single list of what gets built, in order. Build agents: take the **first story row whose status in its epic's `epic.md` is `Ready` and whose dependencies are `Done`**, following the [agent rules](README.md#agent-rules). This list holds order and dependencies only; story status lives in each `epic.md`.

Rows marked **Gate** are decisions or sign-offs by Robert, not agent work. Nothing after a gate starts until it's cleared; a gate's outcome is recorded in its row.

## Now: EP-Plan-Engine (back end) · branch `epic/EP-Plan-Engine` · status: [epic.md](EP-Plan-Engine/epic.md)

| # | Item | Agent | Depends on |
|---|---|---|---|
| 1 | [EP-Plan-Engine/ST-01 Paper-test the plan contract](EP-Plan-Engine/ST-01_Paper-test-the-contract.md) | Back end (analysis, no code) | – |
| 2 | **Gate PE-G1:** Robert reviews the paper test; contract changes (if any) become CRs before ST-03. *Open.* | Robert | 1 |
| 3 | [EP-Plan-Engine/ST-02 Units: formatting and snapping](EP-Plan-Engine/ST-02_Units-formatting-and-snapping.md) | Back end | – (may run before the gate) |
| 4 | [EP-Plan-Engine/ST-03 Plan result model](EP-Plan-Engine/ST-03_Plan-result-model.md) | Back end | Gate PE-G1 |
| 5 | [EP-Plan-Engine/ST-04 Input schema and normalization](EP-Plan-Engine/ST-04_Input-schema-and-normalization.md) | Back end | ST-02, Gate PE-G1 |
| 6 | [EP-Plan-Engine/ST-05 Plan contract, catalog and configure pipeline](EP-Plan-Engine/ST-05_Plan-contract-catalog-and-pipeline.md) | Back end | ST-03, ST-04 |
| 7 | [EP-Plan-Engine/ST-06 Rules library](EP-Plan-Engine/ST-06_Rules-library.md) | Back end | ST-03 |
| 8 | [EP-Plan-Engine/ST-07 Reference data: totes and lumber](EP-Plan-Engine/ST-07_Reference-data.md) | Back end | ST-05 |
| 9 | [EP-Plan-Engine/ST-08 Plan API endpoints](EP-Plan-Engine/ST-08_Plan-API-endpoints.md) | Back end | ST-05, ST-07 |
| 10 | **Release 0.3.0:** after 0.2.0 ships and Gates RP-G1/RP-G2 pass, create `release/0.3.0`, merge `epic/EP-Plan-Engine` into it, test in UAT, release. See [REL-0.3.0](releases/REL-0.3.0.md) and [releases/](releases/README.md#branch-flow). | Robert | 1–9, row R8 |

## Now, in parallel: EP-Release-Pipeline → release 0.2.0 · branch `epic/EP-Release-Pipeline` · status: [epic.md](EP-Release-Pipeline/epic.md)

Doesn't touch plan engine code beyond `HealthController` and the Dockerfile; can run alongside EP-Plan-Engine ST-07/ST-08.

| # | Item | Agent | Depends on |
|---|---|---|---|
| R0 | **Gate RP-G0:** Robert reviews [EP-Release-Pipeline/decisions.md](EP-Release-Pipeline/decisions.md) (Claude's calls) and sets the stories `Ready`. *Open.* | Robert | – |
| R1 | [EP-Release-Pipeline/ST-01 Version and build info](EP-Release-Pipeline/ST-01_Version-and-build-info.md) | Back end | R0 |
| R2 | [EP-Release-Pipeline/ST-02 Release workflows and gate](EP-Release-Pipeline/ST-02_Release-workflows.md) | Back end | R1 |
| R3 | [EP-Release-Pipeline/ST-03 UAT stack and homelab handoff](EP-Release-Pipeline/ST-03_UAT-stack-and-homelab-handoff.md) | Back end | R1 |
| R4 | [EP-Release-Pipeline/ST-04 UAT banner and production version](EP-Release-Pipeline/ST-04_Environment-banner.md) | Front end | R1 |
| R5 | [EP-Release-Pipeline/ST-05 QA agent definition and UAT access](EP-Release-Pipeline/ST-05_QA-agent-access.md) | Back end | R1, R3 |
| R6 | **Release 0.2.0** the old way: `epic/EP-Release-Pipeline` → `main` (last release without UAT). Then turn on branch protection per ST-02's checklist. See [REL-0.2.0](releases/REL-0.2.0.md). | Robert | R1–R5 |
| R7 | **Gate RP-G1:** pass ST-03's handoff note to the homelab agent; UAT live behind Cloudflare Access. *Open.* | Robert + homelab agent | R6 |
| R8 | **Gate RP-G2:** set the QA environment variables; the QA agent's smoke check passes against UAT. *Open.* | Robert | R7 |

## Next: EP-Tote-Wall (plan) · branch `epic/EP-Tote-Wall` · status: [epic.md](EP-Tote-Wall/epic.md)

| # | Item | Agent | Depends on |
|---|---|---|---|
| 11 | **Gate TW-G1:** Robert signs off the physical design ([decisions.md](EP-Tote-Wall/decisions.md)) and golden cases ([golden-cases.json](EP-Tote-Wall/golden-cases.json)). *Passed 2026-12-06; reopened 2026-12-06 for the diagonal back brace and tote side clearance (see epic.md).* | Robert | – |
| 12 | [EP-Tote-Wall/ST-01 Tote wall inputs and validation](EP-Tote-Wall/ST-01_Inputs-and-validation.md) | Back end | EP-Plan-Engine released, Gate TW-G1 |
| 13 | [EP-Tote-Wall/ST-02 Tote wall generator](EP-Tote-Wall/ST-02_Generator.md) | Back end | ST-01 |
| 14 | **Gate TW-G2:** Robert reviews the model through the API (and, if wanted, the prototype viewer pointed at the API). *Open.* | Robert | 13 |

The tote wall is **not** released to the site alone: it becomes visible when EP-Configurator ships. Model work stays out of `web/` until then.

## Later (epics planned, stories not yet written)

| Order | Epic | Notes |
|---|---|---|
| 15 | [EP-Configurator](EP-Configurator/epic.md) (front end) | Schema-driven form, viewer adapter, URL state. Stories written after TW-G2. Releases together with EP-Tote-Wall. |
| 16 | [EP-Builds-and-Guide](EP-Builds-and-Guide/epic.md) (both) | Build records, guide endpoint, interactive guide, device progress. |
| 17 | [EP-Cut-Optimizer](EP-Cut-Optimizer/epic.md) (back end) | Board layouts on chosen stock lengths, cached by cut-list hash. |
| – | Later | Fit-within suggestions, print pack (PDF + 2D views), accounts and paid plans, plan #2. |

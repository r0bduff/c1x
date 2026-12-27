# EP-Plan-Engine

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Released in [0.1.0](../releases/REL-0.1.0.md) (merged to `main` in PR #17, 2026-12-06, before release branches existed). CR-09, CR-10 and CR-11 `Ready` for release 0.3.0. |
| Branch | none now: CR-09–CR-11 branch from and PRs into `release/0.3.0` (RP-D22) |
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
| [ST-01](ST-01_Paper-test-the-contract.md) | Paper-test the plan contract | Back end (analysis) | Done |
| [ST-02](ST-02_Units-formatting-and-snapping.md) | Units: formatting and snapping | Back end | Done |
| [ST-03](ST-03_Plan-result-model.md) | Plan result model | Back end | Done |
| [ST-04](ST-04_Input-schema-and-normalization.md) | Input schema and normalization | Back end | Done |
| [ST-05](ST-05_Plan-contract-catalog-and-pipeline.md) | Plan contract, catalog and configure pipeline | Back end | Done |
| [ST-06](ST-06_Rules-library.md) | Rules library | Back end | Done |
| [ST-07](ST-07_Reference-data.md) | Reference data: totes and lumber | Back end | Done |
| [ST-08](ST-08_Plan-API-endpoints.md) | Plan API endpoints | Back end | Done |
| [CR-09](CR-09_Feet-summary-unit.md) | Feet as a summary unit (→ ST-03, ST-08), for release 0.3.0 | Back end | Ready |
| [CR-10](CR-10_Showcase-presets.md) | Plans can name a few showcase builds (→ ST-05, ST-08), for release 0.3.0 | Back end | Ready |
| [CR-11](CR-11_Overall-extent.md) | The result says how big the whole build really is (→ ST-03, ST-08), for release 0.3.0 | Back end | Ready |
| [CR-12](CR-12_Tote-wall-extent-check.md) | The default tote wall's overall size is checked against its summary (→ CR-11), follow-up from #41, release not set | Back end | Backlog |
| [CR-13](CR-13_Feet-and-inches.md) | Board lengths read in feet and inches (→ ST-02, ST-03, ST-08, CR-09), for release 0.4.0 | Back end | Proposed |
| [CR-15](CR-15_Plans-declare-drawing-views.md) | Plans declare the views they can be drawn in (→ ST-05, ST-08), for release 0.4.0 | Back end | Proposed |
| [CR-16](CR-16_Checks-list-with-passes.md) | The result lists every check, passed or not (→ ST-03, ST-05, ST-06, ST-08), for release 0.4.0 | Back end | Proposed |
| [CR-17](CR-17_Plan-cards-and-coming-plans.md) | The plans list has what the cards need (→ ST-05, ST-08), for release 0.4.0 | Back end | Proposed |
| [CR-18](CR-18_Typed-fractions-accepted.md) | Typed fractions are accepted (→ ST-04), for release 0.4.0 | Back end | Proposed |
| [CR-19](CR-19_Collapsed-input-groups.md) | A plan can mark an input group as "More options" (→ ST-04, ST-08), for release 0.4.0 | Back end | Proposed |
| [CR-20](CR-20_Unreleased-plans-stay-on-the-server.md) | Unreleased plans stay on the server (→ ST-05, ST-08, CR-17, CR-24), for release 0.5.0 | Back end | Backlog |
| [CR-21](CR-21_Build-steps-in-phases-with-text.md) | Build steps in phases, with words (→ ST-03, ST-05, ST-08), for release 0.5.0 | Back end | Backlog |
| [CR-22](CR-22_Part-letters.md) | Every part a builder makes has a letter (→ ST-03, ST-05), for release 0.5.0 | Back end | Backlog |
| [CR-23](CR-23_Sheet-goods.md) | Plywood and other sheets as stock (→ ST-07), for release 0.5.0 | Back end | Backlog |
| [CR-24](CR-24_Live-plans-only-with-card-facts.md) | The plans list holds only live plans, with the facts the cards show (→ CR-17), for release 0.4.0 | Back end | Backlog |
| [CR-25](CR-25_Shopping-list-prices-and-store-links.md) | Shopping list with prices in cents and Home Depot / Lowe's links (→ ST-07, ST-08), for release 0.5.0 | Back end | Backlog |
| [CR-26](CR-26_Size-panel-data-common-sizes-and-one-tap-fixes.md) | Common sizes and one-tap fixes on checks (→ CR-10, CR-16, ST-05, ST-08), for release 0.5.0 | Back end | Backlog |
| [CR-27](CR-27_Plan-content-for-the-plan-and-build-pages.md) | Plan content: glance facts, short name, assembly notes, tools, finishing, questions (→ ST-05, ST-08, CR-21), for release 0.6.0 | Back end | Backlog |
| [CR-28](CR-28_Story-stick-marks.md) | Story stick marks (→ ST-05, ST-08), moved after 1.0 (Robert, 2026-12-15) | Back end | Backlog |
| [CR-29](CR-29_Angled-cuts.md) | Angled cuts: bevels and miters at any common angle, tapers (→ ST-03, CR-A), for release 0.6.0 | Back end | Backlog |
| [CR-30](CR-30_Hardware-round-parts-and-context.md) | Hardware, round reference parts, glazing and context parts (→ ST-03, CR-11), for release 0.6.0 | Back end | Backlog |
| [CR-31](CR-31_Moving-parts.md) | Moving parts: pivots and slides (→ ST-03), for release 0.6.0 | Back end | Backlog |
| [CR-32](CR-32_Wall-inputs-and-anchoring.md) | Wall inputs, the anchoring step and the wall-hung notice (→ ST-06, CR-21), for release 0.6.0 | Back end | Backlog |
| [CR-33](CR-33_Prices-with-cents-and-first-build-pricing.md) | Prices with cents, first-build pricing and the buy panel's facts (→ CR-24), for release 0.7.0 | Back end | Backlog |
| [CR-34](CR-34_Catalogue-facts-for-any-plan.md) | Catalogue facts written out for any plan's choices (→ ST-07, ST-08; #213), for release 0.5.0 | Back end | Backlog |
| [CR-36](CR-36_Turn-about-any-axis.md) | One turn about any of a part's three axes (→ ST-03, CR-A), for release 0.6.0 | Back end | Backlog |
| [CR-37](CR-37_Stock-and-prices-for-the-0.6-plans.md) | Stock and price rows for the 0.6 plans (→ ST-07, CR-23, CR-25), for release 0.6.0 | Back end | Backlog |
| [CR-38](CR-38_Looks-and-shapes-for-bought-things.md) | A shared tool library, and looks for steel and sheet tops (→ ST-03, ST-07, ST-08, CR-30), for release 0.6.0 | Back end | Ready (Robert's UAT review, 2026-12-22; library: PE-D36) |
| [CR-39](CR-39_Cut-notes-in-the-configure-response.md) | Cut notes in the configure response (→ CR-29), for release 0.6.0; from follow-up #411 | Back end | Backlog (2026-12-22) |
| [CR-40](CR-40_Step-layouts.md) | A step can draw its own parts (→ CR-21), for release 0.6.0; from follow-up #485 | Back end | Backlog (2026-12-22) |
| [CR-41](CR-41_Remove-announced-plans.md) | Remove "coming soon" plans and correct the project notes (→ CR-17, CR-20, CR-24), for release 0.7.0 | Back end | Tracked on the board |
| [CR-42](CR-42_Released-plans-never-change.md) | A check that a released plan never changes (→ ST-05, CR-38), for release 0.7.0 | Back end | Tracked on the board |
| [CR-43](CR-43_One-overlap-check.md) | One check that no two cut parts overlap, for every plan (→ ST-03), for release 0.7.0 | Back end | Tracked on the board |
| [CR-44](CR-44_One-way-to-number-steps.md) | One shared way to number steps and total hardware (→ ST-05, CR-21), for release 0.7.0 | Back end | Tracked on the board |
| [CR-45](CR-45_Paid-plans-stay-hidden-until-released.md) | A paid plan stays hidden on the live site until it is switched on (→ CR-20, EP-Paid-Plans ST-01), for release 0.6.0 | Back end | Ready (Robert, 2026-12-23) |
| [CR-46](CR-46_Code-review-cleanup.md) | The code review's cleanup: no repeating groups or samples, the PDF's own limits, IPv6 visitors (→ ST-04), for release 0.7.0; built before it was written (#558) | Back end, Front end | In UAT |

Order and gates: [BUILD-ORDER.md](../BUILD-ORDER.md).

**Building ahead of Gate PE-G1 (Robert, 2026-12-06):** Robert asked for every available story to be worked in parallel while he was away and to review all PRs on his return. So ST-03 and ST-04 are built before the gate, ST-03 to the paper test's proposed CR-A/B/C and ST-04 to CR-D ([paper-test.md](paper-test.md) §6), and their PRs say so. If Robert rejects a proposal at the gate, the affected story changes before it merges. **Gate PE-G1 passed 2026-12-07:** every proposal was accepted as built (PE-D19–PE-D21). Stories may be stacked on unmerged ones (e.g. ST-04 on ST-02); each PR names what it sits on, and the merge order follows the dependencies.

**ST-07 without local Docker (Robert, 2026-12-06):** Docker Desktop is not yet installed on the dev PC (virtualization is off in the BIOS). Robert chose to skip it for now, so ST-07 is built with its Testcontainers tests run by CI on the PR. Locally they skip with a clear reason when Docker is missing; in CI a missing Docker fails them. The "passes locally" half of ST-07.AC6 is checked once Docker is installed.

## Release

All stories `Done` → Robert merges `epic/EP-Plan-Engine` into `main`. The endpoints go live with an empty plan catalog, which is harmless; the health check and existing pages are unaffected.

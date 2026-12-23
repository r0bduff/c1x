# Build order

The order of work and its dependencies. **Status lives on the GitHub Project board** (from 2026-12-07; until it is set up, in each `epic.md`). Build agents take the first **Ready** card nothing blocks; this list breaks ties. From 0.3.0, story branches come off the release branch and PR back into it (RP-D22); there are no epic branches.

Rows marked **Gate** are decisions or sign-offs by Robert, not agent work. Nothing after a gate starts until it's cleared; a gate's outcome is recorded in its row.

## Done: EP-Plan-Engine (back end) · released in 0.1.0 · status: [epic.md](EP-Plan-Engine/epic.md)

| # | Item | Agent | Depends on |
|---|---|---|---|
| 1 | [EP-Plan-Engine/ST-01 Paper-test the plan contract](EP-Plan-Engine/ST-01_Paper-test-the-contract.md) | Back end (analysis, no code) | – |
| 2 | **Gate PE-G1:** Robert reviews the paper test; contract changes (if any) become CRs before ST-03. *Passed 2026-12-07: paper-test decisions D1–D7 accepted, CR-A–CR-E (already built into ST-03, ST-04, ST-08) confirmed; see PE-D6, PE-D19–PE-D21.* | Robert | 1 |
| 3 | [EP-Plan-Engine/ST-02 Units: formatting and snapping](EP-Plan-Engine/ST-02_Units-formatting-and-snapping.md) | Back end | – (may run before the gate) |
| 4 | [EP-Plan-Engine/ST-03 Plan result model](EP-Plan-Engine/ST-03_Plan-result-model.md) | Back end | Gate PE-G1 |
| 5 | [EP-Plan-Engine/ST-04 Input schema and normalization](EP-Plan-Engine/ST-04_Input-schema-and-normalization.md) | Back end | ST-02, Gate PE-G1 |
| 6 | [EP-Plan-Engine/ST-05 Plan contract, catalog and configure pipeline](EP-Plan-Engine/ST-05_Plan-contract-catalog-and-pipeline.md) | Back end | ST-03, ST-04 |
| 7 | [EP-Plan-Engine/ST-06 Rules library](EP-Plan-Engine/ST-06_Rules-library.md) | Back end | ST-03 |
| 8 | [EP-Plan-Engine/ST-07 Reference data: totes and lumber](EP-Plan-Engine/ST-07_Reference-data.md) | Back end | ST-05 |
| 9 | [EP-Plan-Engine/ST-08 Plan API endpoints](EP-Plan-Engine/ST-08_Plan-API-endpoints.md) | Back end | ST-05, ST-07 |
| 10 | **Released:** `epic/EP-Plan-Engine` merged to `main` (PR #17, 2026-12-06), recorded as part of [0.1.0](releases/REL-0.1.0.md). | Robert | 1–9 |

## Now: EP-Release-Pipeline → release 0.2.0 · branch `epic/EP-Release-Pipeline` · status: [epic.md](EP-Release-Pipeline/epic.md)

Doesn't touch plan engine code beyond `HealthController` and the Dockerfile; can run alongside EP-Tote-Wall back-end work. Handoff briefs: [build agents](EP-Release-Pipeline/handoffs/build-agents.md), [homelab agent](EP-Release-Pipeline/handoffs/homelab-agent.md).

| # | Item | Agent | Depends on |
|---|---|---|---|
| R0 | **Gate RP-G0:** Robert reviews [EP-Release-Pipeline/decisions.md](EP-Release-Pipeline/decisions.md) (Claude's calls) and sets the stories `Ready`. *Passed 2026-12-06: all Decided, stories Ready.* | Robert | – |
| R1 | [EP-Release-Pipeline/ST-01 Version and build info](EP-Release-Pipeline/ST-01_Version-and-build-info.md) | Back end | R0 |
| R2 | [EP-Release-Pipeline/ST-02 Release workflows and gate](EP-Release-Pipeline/ST-02_Release-workflows.md) | Back end | R1 |
| R3 | [EP-Release-Pipeline/ST-03 UAT stack and homelab handoff](EP-Release-Pipeline/ST-03_UAT-stack-and-homelab-handoff.md) | Back end | R1 |
| R4 | [EP-Release-Pipeline/ST-04 UAT banner and production version](EP-Release-Pipeline/ST-04_Environment-banner.md) | Front end | R1 |
| R5 | [EP-Release-Pipeline/ST-05 QA agent definition and UAT access](EP-Release-Pipeline/ST-05_QA-agent-access.md) | Back end | R1, R3 |
| R6 | **Release 0.2.0** the old way: `epic/EP-Release-Pipeline` → `main` (last release without UAT). Then turn on branch protection per ST-02's checklist. See [REL-0.2.0](releases/REL-0.2.0.md). *Released 2026-12-07 (PR #28); ST-02 post-merge checks and branch protection still open.* | Robert | R1–R5 |
| R7 | **Gate RP-G1:** create `release/0.3.0` from `main` (set `VersionPrefix` 0.3.0, open [REL-0.3.0](releases/REL-0.3.0.md)), click *Deploy to UAT*; the homelab agent finishes Phase B of its brief; UAT shows `0.3.0-rc.1` behind Cloudflare Access. *Open.* (Homelab Phase A can run any time before this.) | Robert + homelab agent | R6 |
| R8 | **Gate RP-G2:** set the QA environment variables; the QA agent's smoke check passes against UAT. *Open.* | Robert | R7 |
| R9 | **Board set up:** Robert creates the GitHub Project board (columns and fields in the [requirements README](README.md#statuses)), the `question` label and the `PROJECT_TOKEN` secret; requirements Claude files a card for every open story. *Open.* | Robert + requirements Claude | – |
| R10 | [EP-Release-Pipeline/CR-06 Merges deploy to UAT and move board cards](EP-Release-Pipeline/CR-06_Merges-deploy-to-UAT-and-move-cards.md) — first change on `release/0.3.0` | Back end | R7, R9 |

## All 0.3.0 work below: branch from `release/0.3.0`, PR back into it

## Next: EP-Tote-Wall (plan) · status: [epic.md](EP-Tote-Wall/epic.md)

| # | Item | Agent | Depends on |
|---|---|---|---|
| 11 | **Gate TW-G1:** Robert signs off the physical design ([decisions.md](EP-Tote-Wall/decisions.md)) and golden cases ([golden-cases.json](EP-Tote-Wall/golden-cases.json)). *Passed 2026-12-06; reopened for the diagonal back brace. Written up 2026-12-07 (side clearance withdrawn; mounting choice, lumber limits and 4 × 5 default added). **Passed again 2026-12-07:** golden cases TW-GC-01–17 confirmed.* | Robert | – |
| 11a | [EP-Plan-Engine/CR-09 Feet as a summary unit](EP-Plan-Engine/CR-09_Feet-summary-unit.md) | Back end | `release/0.3.0` exists (R7) |
| 11b | [EP-Plan-Engine/CR-10 Plans can name a few showcase builds](EP-Plan-Engine/CR-10_Showcase-presets.md) | Back end | R7 |
| 11c | [EP-Plan-Engine/CR-11 The result says how big the whole build really is](EP-Plan-Engine/CR-11_Overall-extent.md) | Back end | R7 |
| 12 | [EP-Tote-Wall/ST-01 Tote wall inputs and validation](EP-Tote-Wall/ST-01_Inputs-and-validation.md) | Back end | Gate TW-G1 (EP-Plan-Engine is released) |
| 13 | [EP-Tote-Wall/ST-02 Tote wall generator](EP-Tote-Wall/ST-02_Generator.md) | Back end | ST-01, CR-09 |
| 13a | [EP-Tote-Wall/ST-03 Rail spacing that keeps every tote from binding](EP-Tote-Wall/ST-03_Totes-cannot-bind.md) | Back end | 13 |
| 13b | [EP-Tote-Wall/ST-04 UAT checks the default tote wall](EP-Tote-Wall/ST-04_UAT-checks-the-default-tote-wall.md) | Back end | 13, R8 |
| 13c | [EP-Tote-Wall/ST-05 Showcase builds and tote names](EP-Tote-Wall/ST-05_Showcase-builds-and-tote-names.md) | Back end | 13, 11b |
| 14 | **Gate TW-G2:** Robert reviews the model through the API (and, if wanted, the prototype viewer pointed at the API). *Open.* | Robert | 13 |

## Next, in parallel: EP-Model-Viewer (front end) · status: [epic.md](EP-Model-Viewer/epic.md)

Goal of these rows: the default tote wall generated by the backend and drawn on the home page and `/tote-wall` (no form yet).

| # | Item | Agent | Depends on |
|---|---|---|---|
| C1 | [EP-Model-Viewer/ST-01 Generated API client](EP-Model-Viewer/ST-01_Generated-API-client.md) | Front end | `release/0.3.0` exists (R7) |
| C1a | [EP-Model-Viewer/ST-05 Browser tests on phone and desktop](EP-Model-Viewer/ST-05_Browser-tests-phone-and-desktop.md) | Front end | C1 |
| C2 | [EP-Model-Viewer/ST-02 Generic parts viewer](EP-Model-Viewer/ST-02_Generic-parts-viewer.md) | Front end | C1, C1a |
| C3 | [EP-Model-Viewer/ST-03 Home page model from the API](EP-Model-Viewer/ST-03_Home-hero-from-the-API.md) | Front end | C1, C1a, C2, row 13 (EP-Tote-Wall ST-02) |
| C4 | [EP-Model-Viewer/ST-04 Tote wall page shows the default build](EP-Model-Viewer/ST-04_Tote-wall-page-default-build.md) | Front end | C1, C1a, C2, row 13 |
| C5 | [EP-Model-Viewer/ST-06 Model size and framing from the finished parts](EP-Model-Viewer/ST-06_Frame-by-finished-outlines.md) | Front end | C2, 11c, row 13 |
| C6 | [EP-Model-Viewer/ST-07 The model changes smoothly and stays centred](EP-Model-Viewer/ST-07_Model-updates-in-place-and-recentres.md) | Front end | C2, C5 |
| C7 | [EP-Model-Viewer/ST-08 The home page model changes builds as it spins](EP-Model-Viewer/ST-08_Home-showcase.md) | Front end | C3, C6, 11b, 13c |
| C8 | [EP-Model-Viewer/ST-09 Height, width and depth lines](EP-Model-Viewer/ST-09_Dimension-lines.md) | Front end | C4, C5, C6, 11c |
| C9 | [EP-Model-Viewer/ST-10 Tap a tote to slide it out](EP-Model-Viewer/ST-10_Tap-a-tote-to-pull-it-out.md) | Front end | C4, C6, 13c |

Gate TW-G2 (row 14) can use C3/C4 to review the model.

**Release 0.3.0** (the proof of concept: backend and front end working together) = EP-Tote-Wall + EP-Model-Viewer + EP-Plan-Engine CR-09–CR-11, through UAT. Live, the home page cycles real tote wall builds and `/tote-wall` shows the default one with its dimensions and tappable totes; adjusting it comes in 0.4.0. See [REL-0.3.0](releases/REL-0.3.0.md).

## Later (epics planned, stories not yet written)

| Order | Epic | Notes |
|---|---|---|
| 15 | [EP-Plan-Page](EP-Plan-Page/epic.md) (front end) | Release **0.4.0**. The plan page: settings from the plan's inputs, live model, address, share link, limit box (Checks dropped 2026-12-14; wireframes taken out by CR-09). Folds in EP-Configurator's outline (PP-D1); [EP-Configurator ST-07](EP-Configurator/ST-07_Fractions-on-screen.md) stays. Needs engine CR-16, CR-18, CR-19 (EP-Plan-Engine) and CR-07, CR-08 (EP-Tote-Wall). |
| 15a | 0.5.0 wireframed site (front end) | Robert, 2026-12-15: 0.5.0 builds every wireframed page as front end first. Order: [EP-Site-Shell/CR-13](EP-Site-Shell/CR-13_Groundwork-for-the-new-pages.md) groundwork first (tokens, garage theme, drafts), then [EP-Plan-Page CR-10 to CR-14](EP-Plan-Page/epic.md), [EP-Site-Shell/CR-14](EP-Site-Shell/CR-14_Legal-Privacy-Resend-and-Corrections-pages.md), and EP-Builds-and-Guide ST-01 to ST-05, in any order. Back-end data for them in 0.5.0: EP-Plan-Engine CR-20 to CR-23, [CR-25](EP-Plan-Engine/CR-25_Shopping-list-prices-and-store-links.md), [CR-26](EP-Plan-Engine/CR-26_Size-panel-data-common-sizes-and-one-tap-fixes.md), [CR-34](EP-Plan-Engine/CR-34_Catalogue-facts-for-any-plan.md), EP-Cut-Optimizer ST-01, ST-02, EP-Tote-Wall CR-09 and CR-10 (steps and part letters), [EP-Tote-Wall CR-11](EP-Tote-Wall/CR-11_Tote-presets-for-more-brands.md) (more tote brands), and EP-Model-Viewer CR-16 (Watch it build). Card order is set by each card's blocked-by links on the board. In 0.6.0: [CR-27](EP-Plan-Engine/CR-27_Plan-content-for-the-plan-and-build-pages.md). After 1.0: [CR-28](EP-Plan-Engine/CR-28_Story-stick-marks.md). |
| 16 | [EP-Builds-and-Guide](EP-Builds-and-Guide/epic.md) (both) | Release **0.5.0** for ST-01 to ST-04 (build page with a sample cutting diagram, steps and print, step player, progress and garage mode), from the same configure response and address as the plan page; live per plan once steps have captions and the board layout exists (ST-01 Req 1), UAT-only drafts before. 0.6.0: exploded view and step cameras (ST-06, ST-07), wall-hung plans (ST-10), the cutting diagram (ST-11). 0.7.0: the PDF (ST-08, ST-09, ST-12 email it, ST-13 the plan page's box; [REL-0.7.0](releases/REL-0.7.0.md)). After 1.0: the story stick (ST-05, with EP-Plan-Engine CR-28) and build records. |
| 16a | [EP-Paid-Plans](EP-Paid-Plans/epic.md) (both) | Release **0.6.0** (moved from 0.7.0 and rewritten for the Dec 18 site map, 2026-12-19, PA-D12 to PA-D24; the epic's story table is the order). The Dec 15 text that follows is history: release 0.7.0, after [EP-Plan-Engine/CR-33](EP-Plan-Engine/CR-33_Prices-with-cents-and-first-build-pricing.md): the server lock, Stripe checkout and webhook, unlock links, email from donotreply@cutonce.build, and wiring the paid preview (EP-Plan-Page CR-14), PDF box (CR-13) and resend and corrections pages (EP-Site-Shell CR-14) drawn as drafts in 0.5.0. Plan cards with cents: [EP-Home-and-About/CR-09](EP-Home-and-About/CR-09_Plan-cards-for-paid-plans.md). The PDF: EP-Builds-and-Guide ST-08, ST-09. |
| 16b | 0.6.0 engine and viewer extras | Release **0.6.0**: [EP-Plan-Engine CR-29 to CR-32, CR-36, CR-37](EP-Plan-Engine/epic.md) (angled cuts and tapers, hardware, glazing and round parts, single pivots and slides, wall inputs and anchoring, tilted parts, stock and prices for the three plans), [EP-Model-Viewer CR-17, CR-18](EP-Model-Viewer/epic.md), [EP-Builds-and-Guide ST-06, ST-07, ST-10](EP-Builds-and-Guide/epic.md) (step views, exploded view, anchoring steps in the guide). Engine changes first; the plan epics below need them. Card order: [REL-0.6.0](releases/REL-0.6.0.md) "Build order". |
| 16c | Paid plans, built in 0.6.0 and hidden on the live site until switched on (back end; PA-D29) | Release **0.6.0**: [EP-Power-Wall](EP-Power-Wall/epic.md), [EP-File-Cabinet-Workbench](EP-File-Cabinet-Workbench/epic.md) and EP-Cold-Frame, in that order. Each: ST-01 generator and golden cases, ST-02 steps and plan content. Gate before Ready: golden cases recomputed at 23/32 plywood where the plan uses it. The power wall's stud fastenings are set (PW-D27), with no load rating (Robert, 2026-12-15). [EP-Fold-Down-Bench](EP-Fold-Down-Bench/epic.md) moved to **0.8.0** (dev review, 2026-12-16; Robert: the cold frame goes in 0.6); its fastenings stay set (FB-D11, FB-D24). |
| 17 | [EP-Cut-Optimizer](EP-Cut-Optimizer/epic.md) (back end) | Board layout in 0.5.0 (ST-01); sheet layout in 0.6.0 (ST-02), drawn by the cutting diagram (EP-Builds-and-Guide ST-11, also 0.6.0); full optimizer (chosen stock lengths, cached by cut-list hash) after 1.0. |
| – | Later | Releases 0.5.0 to 1.0.0 follow the release plan to 1.0: payments and the first three paid plans in 0.6.0, hidden on the live site until Robert switches them on (PA-D29), the PDF in 0.7.0, the other paid plans built in 0.8.0 and 0.9.0, shown on UAT and hidden in production until all 14 are on sale at 1.0.0 (Robert, 2026-12-22). After 1.0: build records, bundles, the build gallery, drawings part 2, full cut optimizer, fit-within suggestions. |

### Money (0.7.0): continuity notes for whoever writes its epic
Written up 2026-12-15 as EP-Paid-Plans and EP-Plan-Engine CR-33 (PA-D1 to PA-D11). Robert settled the email sender (`donotreply@cutonce.build`) and kept the tip jar visible. Kept below for history.
Checked 2026-12-15 against the code on `release/0.4.0` and Robert's pricing decisions. Not stories; each needs his yes before it's written.
- **One lock, in one place.** CR-20 put the "released" check in the catalog and says 0.7 replaces its rule for paid plans. The lock that withholds cut sizes, step text past the sample, the board layout, the story stick and the PDF from an unpaid visitor belongs in that same place, as a change request to CR-20, not a check in each controller.
- **Prices are whole dollars today.** `PlanIdentity.Price` is an `int`, and the plan cards show it that way. Robert's first-build price is half off ($7.50, $5, $2.50, 2026-12-15), so prices are stored with cents (Robert, 2026-12-15: "half off would include cents. Like $7.50"), plus a full price, a first-build price and a "Built and tested" or "First build" status per plan. That is an engine change request and a plan card change request, written before checkout charges anything.
- **(Replaced 2026-12-23: an emailed code for 50% off the next purchase, EP-Site-Shell SS-D22 to SS-D24.)** **Credit back needs promotion codes.** First builders get credit for photos and notes, sent by hand as a Stripe promotion code. Checkout has to accept promotion codes; check that Stripe Managed Payments allows them before the checkout story is written.
- **Unlock by plan, not plan version.** Buyers keep every fixed version free, and a fix can ship as a new plan version (design doc §5.7). The unlock link must open every version of the plan it was bought for.
- **Full price comes on the first of two triggers** (Robert, 2026-12-15: "Either trigger"): Robert's own build of the plan, or 5 customer builds. Until share-your-build exists (after 1.0) customer builds are counted by hand from the build-photo email (release plan item 78), so the plan data needs a status Robert can flip without a code change to the generator.
- **"Built N times" has no home before 1.0.** It counts approved share-your-build entries. "Show us your build" now ships in 0.7.0 but only collects builds by email (EP-Site-Shell SS-D21). At 1.0 only the two badges show.
- **The footer says "Free."** EP-Site-Shell/ST-05's tagline "Woodworking plans, sized to you. Free. No account." stops being true when paid plans go on sale. The money epic changes it (proposed: drop "Free."; "No account" stays true until accounts arrive after 1.0) in the same release that turns on checkout.
- **(Replaced 2026-12-22: the tip jar is out of scope, EP-Home-and-About CR-11, HA-D17.)** The tip jar stays visible (Robert, 2026-12-15: "not hidden. I'll get a link for it eventually"). The coffee card stays as built (HA ST-02) until he sets the tip link; EP-Home-and-About CR-08 is withdrawn.
- **Email sender** (Robert, 2026-12-15): `donotreply@cutonce.build` sends unlock links, resends and sign-up mail.


# EP-Plan-Page

| Field | Value |
|---|---|
| Type | Platform epic (the page every plan uses) |
| Status | Draft for Robert's review (2026-12-12); nothing filed |
| Release | [0.4.0](../releases/REL-0.4.0.md) |
| Branch | none: stories branch from and PR into `release/0.4.0` (RP-D22) |
| Agents | Front end (engine changes are listed under "Needs from the engine") |
| Key | `PP` |
| Design | Design canvas "C1X site" (artifact X4R6zGv2VLnn5R5VvpAGrG), boards "Plan · tote wall · desktop" and "· phone" (finalised 2026-12-11; newer than `docs/design/`); [decisions.md](decisions.md); EP-Plan-Engine ST-04, ST-08; EP-Tote-Wall TW-D12–TW-D14; EP-Model-Viewer ST-02, ST-07, ST-09, ST-10 |
| Builds on | EP-Model-Viewer (released 0.3.x): generated client, generic viewer, dimension lines, tap-a-tote |
| Replaces | the unwritten outline in [EP-Configurator](../EP-Configurator/epic.md) (PP-D1) |

## Why
Today `/tote-wall` shows one fixed build with its inputs switched off. This epic turns it into the plan page: a person adjusts the plan to their wall, watches the model and sizes change, sees what the engine thinks of their choices, and sends the exact design to someone else with a link. It must work for any plan: the next plan gets a working page by declaring its inputs.

## Goals
- Every input the plan declares is a control on the page, built from the plan's own description (labels, limits, steps, defaults, help), with no tote-wall wording or numbers written in the front end.
- Each change re-runs the engine; the model, dimension lines and summary follow within a moment and never go blank.
- The address holds the design, so a pasted link opens the same build.
- ~~**Checks**~~ dropped (Robert, 2026-12-14: "No Checks section"; card #144 closed). The engine still returns every check as data (EP-Plan-Engine/CR-16); the page shows only what the settings and the limit box need (ST-02, ST-08). Warnings in the size panel come in 0.5.
- A **Share link** panel copies the address.
- ~~A Plan → Build step indicator~~ and ~~Shopping list and Save design wireframes~~: built, then taken out by CR-09 (nothing on the site says "coming soon"; build steps don't belong on the planning page). They come back as working features in 0.5 (CR-12 the shopping list; the build guide link by EP-Builds-and-Guide ST-01's rule, PP-D15); Save design after 1.0 with build records.
- **Phone first** (README "Phones first"): every story is specified and tested at 375 × 812 with touch and at 1280 × 800.

## Non-goals
- The Build page itself (EP-Builds-and-Guide, 0.5); Save design and build records (after 1.0, release plan item 85); Fit to my space (fit-within suggestions, after 1.0).
- The detail figures and the elevation drawing (EP-Drawings: elevation in 0.4, detail figures after 1.0): this page leaves a place for them (ST-01).
- Social-network share buttons and link previews (0.11).
- The plans index, home page and site header/footer (sibling epics).
- Any change to the engine (see below).

## Anti-goals
- Any tote-wall input key, label, range, step, default or message written in the front end.
- Numbers or checks on screen that the engine didn't produce. The design canvas's own sums (its sizes, "3/8 in clear", prices) are a prototype, not a source.
- A typed value silently changed: every adjustment shows its notice.

## Needs from the engine (dependencies, provisional IDs)
Written by the engine thread, approved by Robert. This epic builds against fixtures of the agreed shapes until each is merged.

| Need | Engine change | Used by |
|---|---|---|
| A `checks` list, each passed / watch-out / failed, with title, detail, an optional view id and an optional `limit` (axis, value, valueText, label) | EP-Plan-Engine/CR-16 | ST-05, ST-08 |
| The tote wall's own checks | EP-Tote-Wall/CR-07 | ST-05 |
| Max width input and check, labelled "Max width"; the ceiling input relabelled "Max height" | EP-Tote-Wall/CR-08 | ST-02, ST-05 |
| Collapsed "More options" groups (rip rails and treated bottom stay in the form) | EP-Plan-Engine/CR-19 | ST-02 |
| Typed fractions understood by the engine | EP-Plan-Engine/CR-18 | ST-02 |
| Plan cards: summary and position on the plans list | EP-Plan-Engine/CR-17 | the plans index (not this epic) |

## Stories

| ID | Title | Agent | Release |
|---|---|---|---|
| [ST-01](ST-01_Plan-page-frame.md) | The plan page frame and Plan → Build steps | Front end | 0.4.0 |
| [ST-02](ST-02_Settings-from-the-plans-inputs.md) | Settings built from the plan's inputs | Front end | 0.4.0 |
| [ST-03](ST-03_The-model-follows-your-changes.md) | The model and sizes follow your changes | Front end | 0.4.0 |
| [ST-04](ST-04_The-address-holds-your-design.md) | The address holds your design | Front end | 0.4.0 |
| ~~[ST-05](ST-05_Checks.md)~~ | ~~Checks~~ (dropped: Robert, 2026-12-14, no Checks section; card #144 closed, never built) | Front end | – |
| [ST-06](ST-06_Share-this-design.md) | Share this design | Front end | 0.4.0 |
| [ST-07](ST-07_Shopping-list-and-Save-design-wireframes.md) | Shopping list and Save design wireframes | Front end | 0.4.0 |
| [ST-08](ST-08_Limit-box-in-the-model.md) | The model shows your max height and width | Front end | 0.4.0 |
| [CR-09](CR-09_Nothing-on-the-plan-page-says-coming-soon.md) | Nothing on the plan page says "coming soon" (→ ST-01, ST-07) | Front end | 0.4.0 |
| [CR-10](CR-10_Plan-page-top-at-a-glance-and-how-it-goes-together.md) | Plan page top, At a glance, dimensions and How it goes together, to the revised design (→ ST-01, CR-09) | Front end | 0.5.0 |
| [CR-11](CR-11_Size-panel-to-the-revised-design.md) | Size panel to the revised design: common sizes, checks with one-tap fixes (→ ST-02, ST-08) | Front end | 0.5.0 |
| [CR-12](CR-12_Shopping-list-and-estimate.md) | Shopping list and estimate, with a store switch and editable prices (→ ST-07, CR-09) | Front end | 0.5.0 |
| [CR-13](CR-13_Plan-page-tools-finishing-questions-and-share.md) | Plan page: PDF box (draft), tools, ready to build, finishing, questions, more plans, share (→ ST-01, CR-09) | Front end | 0.5.0 |
| [CR-14](CR-14_Paid-plan-preview-and-buy-panel.md) | Paid plan preview and buy panel, UAT-only until 0.7.0 wires the buy (→ ST-01, CR-10, CR-11) | Front end | 0.5.0 |
| [CR-15](CR-15_Size-a-paid-plan-before-buying.md) | Size a paid plan before buying: the preview gets the plan's own size controls (→ CR-14) | Front end | 0.6.0 |
| [CR-16](CR-16_At-a-glance-fits-long-words.md) | At a glance fits long words (→ CR-10) | Front end | 0.7.0 |

[EP-Configurator ST-07](../EP-Configurator/ST-07_Fractions-on-screen.md) (fractions drawn as fractions) is already written and stays where it is; ST-03 uses its display step.

## Open questions (for Robert)
Listed in the thread; answers become decisions. Each has a proposed answer in [decisions.md](decisions.md).

## UAT notes (for the QA agent)
Besides each story's criteria, check the plan page against the engine's answer for TW-GC-01, 03, 04 (over the max height: still builds, red limit box), 07 and 13 (page summary and notices equal the API's, character for character), at phone and desktop, and that Share link's copied address opens the same design. Robert checks on his own phone before approving.

## Release
0.4.0, with the site shell, home/about and drawings epics. The page is useful alone: a person can design a tote wall and share it.

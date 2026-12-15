# EP-Drawings

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Written and filed 2026-12-12 (Robert: "file this"); stories in Backlog until Robert moves them to Ready. Detail figures and step figures are after 1.0 (release plan item 91; the 0.6 build page uses 3D step stills) |
| Release | [0.4.0](../releases/REL-0.4.0.md) |
| Branch | none: stories branch from and PR into `release/0.4.0` (RP-D22) |
| Agents | Back end (ST in EP-Plan-Engine and EP-Tote-Wall), Front end (this epic's stories) |
| Key | `DR` |
| Design | The design canvas (finalized 2026-12-11): "Plan · tote wall" and "Build · tote wall" boards for the figure look (drafting-grid frame, vertical `FIG_nn` tag, mono caption, orange dimension lines); `docs/design/brand/BRAND.md` "Drawings and the 3D viewer"; [decisions.md](decisions.md); EP-Model-Viewer MV-D3, MV-D9, MV-D11 |
| Builds on | EP-Model-Viewer (0.3.0): generated client, parts model, part outlines, extent. EP-Plan-Page (0.4.0) provides the place on the plan page |

## Why
A woodworker checks a plan against a tape measure, not against a spinning 3D model. A flat, to-scale drawing with the overall sizes and the rail heights written on it is what they hold up against the wall they're building on. The same drawing shows up on the Home page and, later, in the build guide and the print pack, so it has to come from the one thing every screen already shares: the plan's parts. This epic makes the plan say which views it can be drawn in, draws any plan's parts flat from those views, and puts the tote wall's elevation on the plan page.

## Goals
- A plan **declares its views** (for example "Front elevation"). A plan that declares none gets no drawings; nothing else about it changes.
- One generic drawing, made in the browser from the same answer that feeds the 3D model: every part seen straight on from the view's side, to scale, in the site's drawing style (pine lumber, graphite linework).
- **Dimensions written on the figure** from the engine's own sizes and texts: overall size, the tote wall's rail-top heights from the floor, and the max height and max width lines the design draws (dashed, red and marked "over" when the engine warns, DR-D13).
- The tote wall's **elevation figure on the plan page**, redrawn as the design changes, and a component the Home page can reuse.
- **Phone first** (MV-D10): readable at 375 × 812 with touch, no sideways scroll, text never under 12 px.

## Non-goals
- Detail figures (a bay, one side, a joint), step figures, cut details and "built so far" views: after 1.0 (release plan item 91), unless a plan needs one sooner. The 0.6 build page shows 3D stills of each step instead.
- Cutting diagrams and cut layouts (EP-Cut-Optimizer; 0.5).
- Part numbers or part names written on the drawing (arrive with the cut list, 0.6).
- A top (plan) view, sections, hidden lines, dimensions of single parts, metric.
- Print layout and PDF (0.8); the drawing is vector so printing it later needs no rework.
- Zoom, pan or tapping parts in a drawing.
- Where the figure sits on the Home page and its caption there: EP-Home-and-About. Checks linking to a figure: a later change.

## Anti-goals
- Any plan name, part id pattern, input key or tote-wall rule in the drawing code.
- A number on a drawing that the engine didn't send: every label is the API's own text.
- A drawing that disagrees with the 3D model (they come from the same parts and the same part outlines).

## Already decided
- The drawing is made in the browser from the configure answer's parts; no server image and no extra request (DR-D1).
- A plan declares its views; the drawing code only knows four generic directions (DR-D2, DR-D3).
- Sizes on the drawing are the API's texts (MV-D11, EP-Configurator ST-07's fraction display when it exists).
- Phones first; browser tests at both sizes on every front-end story (MV-D10).

## Stories

| ID | Title | Agent | Size | Depends on |
|---|---|---|---|---|
| [EP-Plan-Engine/CR-15](../EP-Plan-Engine/CR-15_Plans-declare-drawing-views.md) | Plans declare the views they can be drawn in | Back end | S | none |
| [EP-Tote-Wall/ST-06](../EP-Tote-Wall/ST-06_Tote-wall-declares-its-elevations.md) | The tote wall declares its front elevation | Back end | XS | CR-15 |
| [ST-01](ST-01_Flat-drawing-from-the-parts.md) | A flat drawing from a plan's parts | Front end | M | CR-15 |
| [ST-02](ST-02_Sizes-written-on-the-drawing.md) | Sizes, rail heights and limit lines written on the drawing | Front end | S | ST-01, EP-Plan-Engine/CR-16 |
| [ST-03](ST-03_Elevation-figures-on-the-plan-page.md) | The elevation figure on the plan page | Front end | S | ST-02, EP-Plan-Page/ST-01 |

**Order:** CR-15 first. Then EP-Tote-Wall/ST-06 (back end) and ST-01 (front end, against a hand-made fixture) run side by side; ST-02 follows ST-01; ST-03 follows ST-02 and the plan page frame. The real answer from the API arrives in UAT through ST-06.

## Golden cases
[golden-cases.json](golden-cases.json): DR-GC-01 to DR-GC-04, all `proposed` until Robert signs them off. Every number in them is copied from a confirmed tote wall case (TW-GC-01, -02, -13); nothing new was invented.

## Open questions
None. Robert delegated the routine questions (2026-12-12) and the answers are recorded as decisions: one figure, the front elevation (DR-D4); rail heights on it (ST-02); the figure fits the phone width (DR-D11).

## Release
0.4.0 with EP-Plan-Page, EP-Home-and-About, the site shell and the engine checks work (EP-Plan-Engine/CR-16). This epic is useful alone: the tote wall page shows its elevation drawings. Home's FIG_01 needs ST-01 and ST-02 and (for its placement) EP-Home-and-About.

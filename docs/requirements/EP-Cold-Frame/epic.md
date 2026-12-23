# EP-Cold-Frame

| Field | Value |
|---|---|
| Type | Plan epic |
| Plan | `cold-frame@1` · Paid ($10) · on sale on the live site with 0.6.0 (EP-Paid-Plans PA-D12) |
| Release | 0.6.0 |
| Agents | Back end |
| Key | `FR` |
| Design | [decisions.md](decisions.md), [golden-cases.json](golden-cases.json), plan model draft 2 `c1x-research/cold-frame/plan-model/` (approved by Robert, 2026-12-17), revised plan page board `ColdFrame.dc.html` |

## Why
The cold frame raised bed is a cedar bed with a cold frame built on top: hinged lids of corrugated polycarbonate roof panel on a gentle slope, so cool-weather crops start earlier and last later. Bought cold frames come in a few fixed sizes and sit on a bed bought separately; this one is one build, sized in whole 8 ft boards and whole roof panels so nothing is ripped and the panels are never trimmed narrower. It is C1X's first outdoor plan and the first with sloped parts and glazing, so it proves the engine's turn about any axis, angled cuts and the clear look on a real build. Robert chose it for 0.6 in place of the fold-down bench (2026-12-16) and approved draft 2 on 2026-12-17.

## Goals
- `cold-frame@1` registered as a paid $10 plan, "Cold frame raised bed", on sale on the live site with 0.6.0 behind the paid-plan lock (EP-Paid-Plans PA-D12, ST-01).
- Inputs: number of lids (1 to 3, each 4 ft), roof panel length (6 or 8 ft) and back height (1 to 3 boards above the front). The depth and slope follow from them, so the builder never types a size or an angle.
- Parts for the corner and joint posts, front, back and side boards (the bed's two lowest courses included), rafters, lid frames, closure strips, roof panels, hinges, pulls and prop sticks, with letters, stock, finished shapes and positions; the lids generated closed on the slope, each on its own hinge pivot; the soil as context; exploded offsets for every part.
- Checks: a slope flatter than the panel maker's 7.1 degrees, or steeper than 25, blocks the build.
- 20 build steps (18 with one lid) in five phases with captions, checks, cautions, hardware and views.
- Golden cases pass exactly.

## Non-goals
- Any `web/` change. The open and close control, the Clear look and the step player are EP-Model-Viewer and EP-Builds-and-Guide.
- The shared engine changes the plan needs (turn about any axis, the angled cut notes, the Clear look, the outdoor stock and price rows): they are 0.6 engine cards, listed under What it builds on.
- A "Hinge" label on the model. The draft page shows one; the engine and viewer have no part labels yet, so step 19 calls the hinges out until they do (FR-D9, FR-D17).
- 10 and 12 ft panels, a frame without the bed, a taller front, other glazing, an automatic opener as a part (FR-D25).
- Checkout, the free sample step's lock, and hiding cut sizes from an unpaid visitor (0.7).
- Cutting diagrams and board or sheet counts (EP-Cut-Optimizer).

## Anti-goals
- A lid that seats on nothing at a joint, or a roof panel with its ribs running across the slope (water would sit in them).
- A roof panel cut along its ribs, or a board ripped to width.
- Any cold frame knowledge outside `Plans.Core`'s cold frame folder (and its tests; its stock rows are EP-Plan-Engine CR-37's).
- Any snow, wind or load rating.

## What it builds on
- **EP-Plan-Engine 0.5:** CR-21 (steps in phases with words), CR-22 (part letters), CR-23 (sheet goods), CR-25 (shopping list), CR-20 (the released check), CR-24 (card facts), CR-10 (showcase presets).
- **EP-Plan-Engine 0.6:** CR-29 (angled cuts: the bevels on the joint posts and rafters, the marked clip and the "Taper one edge" note), CR-30 (context and hardware parts, the Clear look), CR-31 (one pivot per moving part, generated in its rest pose), CR-36 (one turn about any of a part's three axes), CR-37 (stock and price rows for the 0.6 plans: this plan's rows are listed in ST-01 requirement 3), CR-27 (plan content), EP-Builds-and-Guide ST-06 (exploded offsets and step views), EP-Cut-Optimizer ST-02 (sheet layout that never turns a roof panel; two lid pieces from each panel).
- **The fold-down bench and tote wall** as the pattern for a plan epic.

## Gate FR-G1 (before any story starts)
Robert can change any row in [decisions.md](decisions.md) or any `proposed` case in [golden-cases.json](golden-cases.json); he asked for high-level calls only, so Claude's calls stand unless he does. The shared 0.6 engine cards named above must give this plan the turn, angled cuts, Clear look and stock it needs; ST-01 goes to Ready once they are written.

## Stories

| ID | Title | Agent | Size | Status |
|---|---|---|---|---|
| [ST-01](ST-01_Inputs-generator-and-golden-cases.md) | Cold frame inputs, generator and golden cases | Back end | L | Backlog (after Gate FR-G1 and the 0.6 engine CRs) |
| [ST-02](ST-02_Build-steps.md) | Cold frame build steps and plan content | Back end | M | Backlog (after ST-01) |
| [CR-01](CR-01_Foam-under-each-lid-and-holds-soil.md) | A foam strip under each lid edge, and "Holds" says soil (#479) | Back end | S | Tracked on the board |
| [CR-02](CR-02_Common-sizes-and-one-depth.md) | Common sizes, and one depth, for release 0.7.0 | Back end | S | Tracked on the board |

## Release
Ships in **0.6.0** (Robert, 2026-12-16, in place of the fold-down bench) with the engine's turn about any axis, angled cuts and Clear look. It goes on sale on the live site with 0.6.0, with the power tool wall and the workbench (EP-Paid-Plans PA-D12, Robert 2026-12-18); EP-Paid-Plans ST-01's lock serves it to buyers only. It sells at half price until Robert's own build or 5 customer builds.

## Questions for Robert
None open. Every design call in decisions.md was made by Claude under Robert's high-level-only rule (2026-12-15); he can change any of them.

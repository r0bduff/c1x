# EP-Cold-Frame

| Field | Value |
|---|---|
| Type | Plan epic |
| Plan | `cold-frame@1` · Paid ($10) · hidden on the live site until 1.0 (EP-Plan-Engine CR-20) |
| Release | 0.6.0 |
| Agents | Back end |
| Key | `FR` |
| Design | [decisions.md](decisions.md), [golden-cases.json](golden-cases.json), concept model `c1x-research/concept-models/src/models/cold-frame.js`, revised plan page board `ColdFrame.dc.html` |

## Why
The cold frame is a cedar box with sloped, hinged polycarbonate lids that sits on a raised bed the gardener already has, so cool-weather crops start earlier and last later. Bought cold frames come in a few fixed sizes that rarely match a bed; this one is sized to the bed's outside length and width, with the lid slope and number of lids chosen by the builder. It is C1X's first outdoor plan and the first with sloped parts and glazing, so it proves the engine's turn about any axis, tapered cuts and the clear look on a real build. Robert chose it for 0.6 in place of the fold-down bench (2026-12-16).

## Goals
- `cold-frame@1` registered as a paid $10 plan, shown in UAT and hidden on the live site until 1.0.
- Inputs: bed length, bed width, lid slope and number of lids, with limits that keep every board on one 8 ft length and every lid on one 48 x 96 polycarbonate sheet.
- Parts for the corner and joint posts, front, back and side boards, rafters, lid frames, glazing, pulls and prop sticks, with letters, stock, finished shapes and positions; the lids generated closed on the slope, each on its own hinge pivot; the bed as context; exploded offsets for every part.
- Checks: a lid too wide for one sheet, or too narrow to be useful, blocks the build.
- 20 build steps (18 with one lid) in five phases with captions, checks, cautions, hardware and views.
- Golden cases pass exactly.

## Non-goals
- Any `web/` change. The open and close control, the Clear look and the step player are EP-Model-Viewer and EP-Builds-and-Guide.
- The shared engine changes the plan needs (turn about any axis, the taper cut note, the Clear look, the outdoor stock and price rows): they are 0.6 engine cards, listed under What it builds on.
- A frame on the ground without a bed, a bed height input, a taller front, other glazing, an automatic opener as a part (FR-D25).
- Checkout, the free sample step's lock, and hiding cut sizes from an unpaid visitor (0.7).
- Cutting diagrams and board or sheet counts (EP-Cut-Optimizer).

## Anti-goals
- A lid that seats on nothing at a joint, or glazing with its flutes running across the slope (water would sit in them).
- Any cold frame knowledge outside `Plans.Core`'s cold frame folder (and its tests; its stock rows are EP-Plan-Engine CR-37's).
- Any snow, wind or load rating.

## What it builds on
- **EP-Plan-Engine 0.5:** CR-21 (steps in phases with words), CR-22 (part letters), CR-23 (sheet goods), CR-25 (shopping list), CR-20 (paid plans stay unreleased), CR-24 (card facts), CR-10 (showcase presets).
- **EP-Plan-Engine 0.6:** CR-29 (angled cuts, with the "Taper one edge" note the dev review adds), CR-30 (context and hardware parts, the Clear look), CR-31 (one pivot per moving part, generated in its rest pose), CR-36 (one turn about any of a part's three axes), CR-37 (stock and price rows for the 0.6 plans: this plan's rows are listed in ST-01 requirement 3), CR-27 (plan content), EP-Builds-and-Guide ST-06 (exploded offsets and step views), EP-Cut-Optimizer ST-02 (sheet layout that never turns the glazing).
- **The fold-down bench and tote wall** as the pattern for a plan epic.

## Gate FR-G1 (before any story starts)
Robert can change any row in [decisions.md](decisions.md) or any `proposed` case in [golden-cases.json](golden-cases.json); he asked for high-level calls only, so Claude's calls stand unless he does. The shared 0.6 engine cards named above must give this plan the turn, taper, Clear look and stock it needs; ST-01 goes to Ready once they are written.

## Stories

| ID | Title | Agent | Size | Status |
|---|---|---|---|---|
| [ST-01](ST-01_Inputs-generator-and-golden-cases.md) | Cold frame inputs, generator and golden cases | Back end | L | Backlog (after Gate FR-G1 and the 0.6 engine CRs) |
| [ST-02](ST-02_Build-steps.md) | Cold frame build steps and plan content | Back end | M | Backlog (after ST-01) |

## Release
Ships in **0.6.0** (Robert, 2026-12-16, in place of the fold-down bench) with the engine's turn about any axis, tapered cuts and Clear look. As a paid plan it stays unreleased on the live site until 1.0; UAT shows it with `Plans:ShowUnreleased`. It sells at half price until Robert's own build or 5 customer builds.

## Questions for Robert
None open. Every design call in decisions.md was made by Claude under Robert's high-level-only rule (2026-12-15); he can change any of them.

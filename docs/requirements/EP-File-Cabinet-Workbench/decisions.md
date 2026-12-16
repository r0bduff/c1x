# EP-File-Cabinet-Workbench decisions

Sources: the concept model `c1x-research/concept-models/src/models/file-cabinet-bench.js` with `src/lib/c1x-core.js` (project files; rebuilt from Robert's photos of his own bench, cabinet size picked by Robert on 2026-12-14 as an estimate), the revised site design's Workbench page (`revised-site/project/Workbench.dc.html`, its hardware, tools and FAQ lists), the C1X plan writing guide v1.1, the release plan to 1.0, EP-Plan-Engine CR-20 to CR-24, EP-Cut-Optimizer ST-02, and the draft 0.6 engine contracts (`CONTRACTS.md`, 2026-12-15).

Status: **Decided** (Robert said so), **From concept** (in the concept model; Robert confirms at review), **Claude's call** (requirements Claude filled it in; open to Robert), **Open** (waits on Robert; the story carries `[TBD]`).

All lengths in inches. Coordinates per CLAUDE.md: Y up, origin on the floor at the back left corner of the build, X along the front to the right, Z out toward the builder.

Symbols. Stock: `P` = 3/4 plywood real thickness (stock `plywood-3-4`), `Hb` = hardboard thickness (`hardboard-1-4`), `F` = 4x4 width (`4x4`, 3 1/2), `R` = 2x4 width (3 1/2), `t2` = 2x4 thickness (1 1/2), `bt`, `bw` = 1x2 thickness and width (3/4, 1 1/2). Constants: `c` = 1/16 clearance each side of a cabinet, `a` = 1/4 clearance over a cabinet, `s` = 4 strip depth. Inputs: cabinet width `cw`, depth `cd`, height `ch`, cabinets per unit `n`, units `u` (1 or 2), station width `G` (0 without the station), saw drop `sd`.

## Plan identity

| ID | Decision | Why | Status |
|---|---|---|---|
| FC-D1 | Plan id `file-cabinet-workbench`, version 1, name "File cabinet workbench", status live, access paid, price $15, area workshop, skill beginner plus, time "One to two weekends", position 3, summary "Old desk cabinets become a shop counter, with a miter saw station if you want one." Registering the generator removes its announced identity. | CR-17, CR-24 and the contracts file. Paid plans are never released before 0.7 (CR-20), so it is served on UAT only until 1.0. | Decided (Robert) |
| FC-D2 | Built in release 0.6.0, not 0.5.0. | It waits on Robert's spec (MAP-to-1.0, item 18). | Decided (Robert) |

## What it is

| ID | Decision | Why | Status |
|---|---|---|---|
| FC-D3 | **Free-standing units, each a plywood box around `n` cabinets of one size.** A box is a bottom between two sides, a top over the sides, and a strip between each pair of cabinets at the front. It stands on a 2x4 frame on edge (two rails and cross pieces) over 4x4 block feet, and gets a 1/4 hardboard top and a 1x2 pine band across the front. | The concept model, rebuilt from Robert's photos of his bench. | From concept; build-up still to confirm (epic Question 5) |
| FC-D4 | **Plywood and hardboard thickness come from the stock, never a constant.** The concept uses 3/4 exactly; CR-23 proposes 23/32 for `plywood-3-4`, and CR-23 Req 5 refuses a part whose thickness isn't the sheet's. | One number for the box and the stock, so the box the builder cuts is the box the plan draws. | Open (epic Question 4) |
| FC-D5 | **The cabinets are the builder's own.** They are reference parts, never cut, never on the shopping list. The builder enters one width, depth and height for every cabinet. No catalog of cabinet models in v1. | Pedestals vary by maker; the plan's point is fitting the ones you own (design FAQ "What cabinets work?"). The engine's only catalog today is totes. | Claude's call (epic Question 1) |
| FC-D6 | **Clearances:** `c` = 1/16 each side of each cabinet, `a` = 1/4 over the cabinets so the top never bears on them, strip `s` = 4 deep at the front only. | Concept constants. | From concept (epic Question 5) |

## Geometry

| ID | Decision | Why | Status |
|---|---|---|---|
| FC-D7 | Slot `sw = cw + 2c`. Unit width `W = 2P + n·sw + (n − 1)·P`. Base top `bT = F + R`. Side top `sT = bT + P + ch + a`. Counter height `H = sT + P + Hb`. Overall length `u·W + G`. Overall depth `cd + bt` (the band sits in front of the box). Unit `k` (0-based) starts at X `k·(W + G)`. Cabinet `j` (0-based) of a unit starts at X `x0 + P + j·(sw + P) + c`. Strip `k` (1-based, 1 … n − 1) starts at X `x0 + P + k·sw + (k − 1)·P`. | Concept `generate()` and `unit()`. | From concept |
| FC-D8 | **Feet:** a foot at each corner of each unit; a middle pair as well when `W` > 36, centered on the unit. | Concept. | From concept (epic Question 5) |
| FC-D9 | **Sheet parts fit either way round (CR-23 Req 5, 6).** A box wider than 48 is cut with its length along the sheet's 96 side, so it needs no seam. This replaces the concept's note that a box over 4 ft "needs a seam". A part that fits no way round is a validation error. | CR-23 tracks no grain and allows either way round. | Claude's call |
| FC-D10 | **Saw station** (two units only): the units stand `G` apart. Shelf surface `ss = H − sd`; shelf `Y = ss − Hb − P`. A 2x4 cleat on edge against each unit's inner side, its top at the shelf's underside; the shelf, its hardboard and a 1x2 band across its front. | Concept. | From concept |
| FC-D11 | **The miter saw stand-in's table always meets the counter.** Its base height is `sd − 1/2` (the concept's 3 1/4 at `sd` = 3 3/4) and every box above the base rises with it. | The concept's saw is fixed: its table lands on the counter only when `sd` is 3 3/4. | Claude's call |
| FC-D12 | **Layout is one choice:** `one-unit`, `two-units`, `two-units-saw`. Station width and saw drop show only for `two-units-saw`. Default `two-units-saw`. | The concept allows a station only between two units; one choice can't describe an impossible build. The concept's default size is the saw station. | Claude's call (default from concept) |
| FC-D13 | **No context parts.** The wall and pegboard the concept draws behind the bench are not in the result. | The plan is free-standing; the engine has no context role. | Claude's call |
| FC-D14 | **One drawer slides open.** The bottom (file) drawer of the first cabinet in the first unit slides out along Z by `0.62·cd`, as one slide (EP-Plan-Engine CR-31). The model is generated closed. | Concept motion "Open a file drawer". | From concept (epic Question 14) |

## Parts and stock

| ID | Decision | Why | Status |
|---|---|---|---|
| FC-D15 | **Letters**, in the order the builder first cuts the parts (CR-22, ST-02's Cut phase), skipping I and O: A box side, B box bottom, C box top, D strip, E saw shelf, F hardboard top, G saw shelf hardboard, H base rail, J cross piece, K saw shelf cleat, L foot, M front band, N saw shelf band. Reference parts have none. Letters never change with size or layout; saw parts simply drop out without the station. | Writing guide §3; the concept lettered by step and used I. | Claude's call (epic Question 13) |
| FC-D16 | **Part numbers** (internal, PE-D7): side `S-01`, bottom `B-01`, top `T-01`, strip `P-01`, saw shelf `L-01`, hardboard top `H-01`, saw shelf hardboard `H-02`, base rail `R-01`, cross piece `X-01`, cleat `C-01`, foot `F-01`, front band `N-01`, saw shelf band `N-02`; cabinet `Q-01`, miter saw `M-01`, shop vac `V-01`. If a size makes two kinds identical (PE-D7: same stock, sizes and cuts), the later kind takes the earlier one's number and letter. | PE-D7; the tote wall's rule for coinciding boards. | Claude's call |
| FC-D17 | **Stock ids:** `plywood-3-4` and `hardboard-1-4` (CR-23), `2x4`, and two new board rows `4x4` (3 1/2 × 3 1/2) and `1x2` (3/4 × 1 1/2). Sizes and longest lengths are read from the stock, never hard-coded. | The catalog seeds only `2x4` and `2x4-treated` today; the concept uses 8 ft lengths for both new rows. | Open: lengths and names (epic Question 6) |
| FC-D18 | **Sheet part sizes:** a sheet part's length is the longer of its two face sides, width the shorter. | CR-23 tracks no grain; matches how the cut list sorts a blank. | Claude's call |
| FC-D19 | **Explode offsets** per part are the concept's (ST-01 Req 7). | Contracts: plans set them by hand from their concept model. | From concept |

## Steps and hardware

| ID | Decision | Why | Status |
|---|---|---|---|
| FC-D20 | **About 25 one action steps in up to 8 phases** for the default build (16 for one unit). Unit 1 is built in full; unit 2 is one step "Build the second unit" with its count. | Writing guide §4: show the first in full, then one step for the repeat. The concept has 7 broad steps. | Claude's call (epic Question 13) |
| FC-D21 | **Expected sample step: "Screw down the top".** It holds no measurement. Note only; the flag comes with 0.7. | The concept marks this step as the sample. | From concept |
| FC-D22 | **Fastener kinds** from the design page: 1 1/4 in screws and wood glue (box, strips, plywood top), 2 1/2 in screws (base and feet), 1 in screws or brad nails (hardboard), 1 1/4 in brad nails and glue (front band), bolts or screws (saw). Gauge, coating and counts are `[TBD]`. | Writing guide rule 6 and rule 10: exact fasteners, never invented. | Open (epic Question 7) |
| FC-D23 | **Hardboard fixing:** screwed from the edges with 1 in screws every 8 in, so it can be lifted off and replaced (design FAQ). | The concept glued it; a replaceable top is the design's promise. | Claude's call (FC-D25) |
| FC-D24 | **Camera view:** every step uses the plan's default view `(0.7, 0.45, 1)` until Robert sets others. | The concept has one view for the whole build. | From concept (epic Question 13) |

## Still open, not in any story yet
- **Load limit:** none (FC-D25; no C1X plan states one, PRODUCT-RULES 21).
- **Counter height warning:** none in v1 (FC-D25).

| FC-D25 | **Robert's open questions settled (2026-12-15).** Robert: the workbench spec "exists" (his Dec 14 pick of 14 3/4 × 24 × 27 1/2 in pedestals is the default) and "you decide" for the rest. Calls: one cabinet size per unit, no catalog; ranges width 12 to 18, depth 18 to 30, height 24 to 30, cabinets per unit 1 to 4, station width 24 to 36, saw drop 2 to 6; top size and counter height derived only; plywood thickness 23/32 read from the stock (golden cases recomputed before Ready); the concept's build-up stands (FC-D6, FC-D8); `4x4` and `1x2` pine in 8 ft lengths; screws #8 wood screws, uncoated; hardboard screwed from the edges (FC-D23); saw bolted through the shelf at its base holes; two people for sliding in cabinets, the second unit and setting the units apart; no load limit and no counter height warning in v1 (it stands on the floor); step wording drafts stand; keep the drawer motion. | Robert is CTO for high-level calls only (2026-12-15). | Claude's call, delegated |

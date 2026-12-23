# EP-Fold-Down-Bench

| Field | Value |
|---|---|
| Type | Plan epic |
| Plan | `fold-down-bench@1` · Paid ($10) · hidden on the live site until 1.0 (EP-Plan-Engine CR-20) |
| Release | 0.8.0 (moved from 0.6.0 by the 0.6.0 dev review, 2026-12-16; the cold frame took its 0.6 slot) |
| Agents | Back end |
| Key | `FB` |
| Design | [decisions.md](decisions.md), [golden-cases.json](golden-cases.json), concept model `c1x-research/concept-models/src/models/fold-down-bench.js` |

## Why
The fold-down wall workbench is a full-depth bench that folds flat against the garage wall so the car still parks. It is C1X's first wall-hung plan and its first plan that moves: a hinged top and folding legs. Every fixed-size plan on the market makes the builder adapt it; this one sizes to the builder's wall, studs and working height. It is also the first test of the 0.6 engine's moving parts, wall inputs, wall-hung notice and anchoring step: if the bench needs anything plan-specific outside its own generator, the platform is wrong.

## Goals
- `fold-down-bench@1` registered in the plan catalog as a paid $10 plan, shown in UAT and hidden on the live site until 1.0.
- Inputs: width, top depth and bench height, the shared wall inputs (stud spacing, first stud, free wall length) and an optional ceiling height, with limits that keep every board 8 ft and the top on one sheet.
- Parts for the ledger, cleat, top frame, plywood top, legs, stretcher and latch block, with letters, stock and positions, on two pivots so the top folds up and the legs hang plumb, plus the lag heads, piano hinge and studs the model shows, and exploded offsets for every part.
- Checks: too few studs blocks the build; a bench too wide for the free wall, or too tall folded for the ceiling, is flagged.
- No load rating anywhere (the site's one wall-hung notice instead), and an anchoring step with the exact lag spec that the step player won't let a builder skip.
- 15 build steps in seven phases with captions, checks, cautions, fasteners and views.
- Golden cases pass exactly.

## Non-goals
- Any `web/` change. The open and close control and the step player are EP-Model-Viewer and EP-Builds-and-Guide.
- Leg styles other than straight swing-down legs, a storage cavity or spacer frame behind the folded top, a door or doubled top, a pegboard on the underside (FB-D22).
- Masonry walls, wall obstacles (outlets, switches, door trim) and the car's position.
- Checkout, the free sample step's lock, and withholding cut sizes from an unpaid visitor (0.7).
- Cutting diagrams and board counts (EP-Cut-Optimizer).

## Anti-goals
- A bench whose top or legs can fold under load, or that hangs from anything but studs.
- Any fold-down bench knowledge outside `Plans.Core`'s fold-down bench folder (and its tests and seed rows).

## What it builds on
- **EP-Plan-Engine 0.5:** CR-21 (steps in phases with words), CR-22 (part letters), CR-23 (sheet goods: `plywood-3-4`), CR-20 (paid plans stay unreleased), CR-24 (card facts), CR-10 (showcase presets), CR-16 (size limits warn and still draw).
- **EP-Plan-Engine 0.6:** CR-31 (single pivots and slides), CR-32 (stud spacing, first stud, free wall length, the too-few-studs error, the anchoring step and the wall-hung notice), CR-30 (hardware role, cylinders, steel look), EP-Builds-and-Guide ST-06.
- **The tote wall** as the pattern for a plan epic (EP-Tote-Wall ST-01, ST-02, CR-09).

## Gate FB-G1 (before any story starts)
Robert reviews every Proposed and Open row in [decisions.md](decisions.md), answers the questions below, and confirms or changes every `proposed` case in [golden-cases.json](golden-cases.json). Golden values that depend on FB-D5 (plywood thickness) are recomputed before they are confirmed. Then ST-01 goes to Ready. The hardware is set (FB-D11, FB-D24).

## Stories

| ID | Title | Agent | Size | Status |
|---|---|---|---|---|
| [ST-01](ST-01_Inputs-generator-and-golden-cases.md) | Fold-down bench inputs, generator and golden cases | Back end | L | Backlog (after Gate FB-G1 and the 0.6 engine CRs) |
| [ST-02](ST-02_Build-steps.md) | Fold-down bench build steps | Back end | M | Backlog (after ST-01) |

## Release
Ships in **0.8.0**, with the woodshop plans. It moved out of 0.6.0 on 2026-12-16 (0.6.0 dev review; Robert: the cold frame goes in 0.6): the bench needs a pivot that rides on another pivot (legs fold under a lifting top) and a plan generated open, and CR-31 dropped both for 0.6. Before ST-01 is Ready, a new EP-Plan-Engine CR adds them back (parent pivots, a generated-open rest pose, the viewer's staggered motion in EP-Model-Viewer CR-17's place), with each plan testing its own clearances as CR-31 now says. As a paid plan it stays unreleased on the live site until 1.0 (EP-Plan-Engine CR-20); UAT shows it with `Plans:ShowUnreleased`. Plans Robert hasn't built sell at half price until his own build or 5 customer builds (0.7 pricing); this plan's status starts there.

## Questions for Robert
Settled 2026-12-15 (FB-D23): Robert asked for high-level calls only, so Claude made the rest. The hardware is set: 3/8 × 5 in lags and a 1/4 × 6 in structural screw through the cleat at every stud, a steel piano hinge, a T-hinge and a locking folding brace on each leg (FB-D11, FB-D24; no rated load, Robert 2026-12-15). One thing remains before ST-01 is Ready: the golden cases are recomputed at 23/32.


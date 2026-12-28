# EP-File-Cabinet-Workbench

| Field | Value |
|---|---|
| Type | Plan epic |
| Plan | `file-cabinet-workbench@1` · Paid, $15 · Area "Workshop" · Skill beginner plus · "One to two weekends" (EP-Plan-Engine CR-24) |
| Release | 0.6.0, on sale on the live site with 0.6.0 (EP-Paid-Plans PA-D12). Moved from 0.5.0 because it waits on Robert's spec ([MAP-to-1.0](../releases/MAP-to-1.0.md), item 18) |
| Status | Backlog. Every question is answered (FC-D25) and the 0.6.0 dev review is answered (FC-D26 to FC-D37), and Robert's notes on the 3D draft are in (FC-D38 to FC-D52); both stories can go to Ready once EP-Plan-Engine CR-37 carries the workbench's hardware rows (FC-D29) |
| Agents | Back end |
| Key | `FC` |
| Design | [decisions.md](decisions.md), [golden-cases.json](golden-cases.json); concept model `c1x-research/concept-models/src/models/file-cabinet-bench.js` (project files, the reference for this generator); C1X plan writing guide v1.1 |

## Why
The file cabinet workbench is one of the first three paid plans and one of the first cut mostly from sheet goods. Old steel desk cabinets (pedestals) become a run of shop counter: each set of cabinets gets a birch plywood box with strips between the cabinets, a 2x4 base set back for a toe kick, with 4x4 feet up inside its corners, and an MDF top wrapped in 1x2 trim and faced with plastic laminate. The cabinets are bought, often cheaply secondhand: no drawers to build, made to last, and they slide in and out (FC-D46). The cabinets go in one continuous box, or in two boxes either side of a lowered miter saw shelf (the miter saw station), open below for a shop vac. The box is sized from the builder's own cabinets, which is the whole point: no store plan fits the cabinets you already own.

It is also the first real test of sheet stock (EP-Plan-Engine CR-23), the sheet layout (EP-Cut-Optimizer ST-02), reference shapes and moving parts (0.6). If the plan needs anything workbench specific outside its own folder, the platform is wrong.

## Goals
- `file-cabinet-workbench@1` registered in the plan catalog, replacing its announced identity, released in production with 0.6.0 as a live paid plan, behind the paid lock (EP-Paid-Plans PA-D12, ST-01).
- Inputs: the builder's cabinet size (width, depth, height), cabinets per unit, the base height, and the layout (one box, or two boxes with the miter saw station), plus the station width and the saw's drop when the station is on.
- Parts with letters (A, B, C), roles, stock, positions and explode offsets: birch plywood box parts, MDF tops, laminate faces, a 2x4 base, 4x4 feet, 1x2 trim, the miter saw station parts, and the cabinets, saw and vac as reference parts.
- The build as one action steps in phases, with captions, checks, cautions, people and fastener specs, and a camera view per step.
- Common sizes and showcase builds that keep the builder's cabinet size (FC-D34).
- Golden cases pass exactly in the unit tests.

## Non-goals
- Any `web/` change. Drawing the plan, the step player and the exploded view are platform epics.
- A cabinet catalog of named models (FC-D25). v1 takes the builder's measurements.
- A counter height or top overhang the builder sets (FC-D25). v1 derives both from the cabinets.
- Doors, drawers or shelves of its own; casters; a wall mount; the pegboard wall the concept model draws behind the bench.
- The plywood cutting diagram drawing (EP-Builds-and-Guide ST-11, 0.6), the stock and hardware price rows (EP-Plan-Engine CR-37), the paid lock and the sample step flag (0.7).

## Anti-goals
- A box the builder's cabinets won't slide into, or a top that sits on the cabinets instead of the box.
- A part that can't be cut from a 4 by 8 sheet or the longest board the store sells.
- Any guessed spec: fastener sizes, counts and clearances come from the concept, the design page, FC-D25 the dev review answers (FC-D26 to FC-D37) or Robert's notes on the draft (FC-D38 to FC-D52).
- A screw that comes through into a cabinet bay, or a cut size off the 1/16 grid.

## What it builds on
| Needs | From | Release |
|---|---|---|
| Plan contract, inputs, rules library, reference data, endpoints | EP-Plan-Engine ST-01 to ST-08 | built |
| Live paid identity, kept off the live site | EP-Plan-Engine CR-24, CR-20 | 0.4, 0.5 |
| Steps in phases with caption, check, caution, people, worked on parts | EP-Plan-Engine CR-21 | 0.5 |
| Part letters | EP-Plan-Engine CR-22 | 0.5 |
| Plywood as sheet stock | EP-Plan-Engine CR-23 | 0.5 |
| Sheets to buy from a strip layout | EP-Cut-Optimizer ST-02 | 0.6 |
| Cylinder shapes and hardware look for reference parts | EP-Plan-Engine CR-30 | 0.6 |
| A drawer that slides open | EP-Plan-Engine CR-31 | 0.6 |
| Explode offsets per part, camera view per step | EP-Builds-and-Guide ST-06 | 0.6 |
| Common sizes on the plan page | EP-Plan-Engine CR-26, EP-Plan-Page CR-15 | 0.5, 0.6 |
| `birch-plywood-3-4`, `mdf-3-4` and `laminate` sheet stock, `4x4` and `1x2` board stock and every hardware row, with prices | EP-Plan-Engine CR-37 | 0.6 |

## Stories

| ID | Title | Agent | Size | Status |
|---|---|---|---|---|
| [ST-01](ST-01_Inputs-generator-and-golden-cases.md) | File cabinet workbench inputs, parts and golden cases | Back end | L | Backlog (golden cases recomputed at 23/32, 2026-12-16) |
| [ST-02](ST-02_Build-steps.md) | File cabinet workbench build steps | Back end | M | Backlog (after ST-01) |
| [CR-03](CR-03_The-approved-draft-model.md) | The workbench drawn as the approved draft (→ ST-01), for release 0.6.0 | Back end | S | Ready (Robert's UAT review, 2026-12-22; after EP-Plan-Engine/CR-38) |
| [CR-04](CR-04_Built-and-tested-at-full-price.md) | Built and tested, at full price (→ ST-01), for release 0.6.0 | Back end | XS | Ready (Robert, 2026-12-22) |
| [CR-05](CR-05_Workbench-version-2.md) | File cabinet workbench version 2, built the way it's really built (→ ST-01, ST-02, CR-03), for release 0.7.0; built before it was written (#566) | Back end | L | In UAT |

## Questions for Robert
Settled 2026-12-15 (FC-D25): Robert pointed to his Dec 14 pedestal size and left the rest to Claude. The 23/32 recompute and the 0.6.0 dev review's section D are answered in FC-D26 to FC-D37 (2026-12-16), each a Claude's call he can overturn at review. His notes on the 3D draft (2026-12-17 and 2026-12-18) are in FC-D38 to FC-D52: his own cabinets are the default, and the top, feet, toe kick and base height follow his bench. Nothing waits on him.

## Release
Built in 0.6.0, checked in UAT, and on sale on the live site when 0.6.0 ships, with the power tool and battery wall and the cold frame (EP-Paid-Plans PA-D12, Robert 2026-12-18). 

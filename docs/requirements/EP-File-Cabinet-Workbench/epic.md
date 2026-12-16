# EP-File-Cabinet-Workbench

| Field | Value |
|---|---|
| Type | Plan epic |
| Plan | `file-cabinet-workbench@1` · Paid, $15 · Area "Workshop" · Skill beginner plus · "One to two weekends" (EP-Plan-Engine CR-24) |
| Release | 0.6.0, built hidden: not served on the live site until 1.0 (EP-Plan-Engine CR-20). Moved from 0.5.0 because it waits on Robert's spec ([MAP-to-1.0](../releases/MAP-to-1.0.md), item 18) |
| Status | Draft, Backlog. ST-01 can't be Ready until the blocking questions below are answered |
| Agents | Back end |
| Key | `FC` |
| Design | [decisions.md](decisions.md), [golden-cases.json](golden-cases.json); concept model `c1x-research/concept-models/src/models/file-cabinet-bench.js` (project files, the reference for this generator); C1X plan writing guide v1.1 |

## Why
The file cabinet workbench is the first paid plan and the first plan cut mostly from sheet goods. Old steel desk cabinets (pedestals) become a run of shop counter: each set of cabinets gets a plywood box, a 2x4 base on 4x4 block feet and a hardboard work top with a pine front band. Two units can stand either side of a lowered miter saw shelf, open below for a shop vac. The box is sized from the builder's own cabinets, which is the whole point: no store plan fits the cabinets you already own.

It is also the first real test of sheet stock (EP-Plan-Engine CR-23), the sheet layout (EP-Cut-Optimizer ST-02), reference shapes and moving parts (0.6). If the plan needs anything workbench specific outside its own folder, the platform is wrong.

## Goals
- `file-cabinet-workbench@1` registered in the plan catalog, replacing its announced identity, served on UAT with `Plans:ShowUnreleased` and on nothing live.
- Inputs: the builder's cabinet size (width, depth, height), cabinets per unit, and the layout (one unit, two units, or two units with the saw station), plus the station width and the saw's drop when the station is on.
- Parts with letters (A, B, C), roles, stock, positions and explode offsets: plywood box parts, hardboard tops, a 2x4 base, 4x4 feet, 1x2 front bands, the saw station parts, and the cabinets, saw and vac as reference parts.
- The build as one action steps in phases, with captions, checks, cautions, people and fastener specs, and a camera view per step.
- Golden cases pass exactly in the unit tests.

## Non-goals
- Any `web/` change. Drawing the plan, the step player and the exploded view are platform epics.
- A cabinet catalog of named models (FC-D25). v1 takes the builder's measurements.
- A counter height or top overhang the builder sets (FC-D25). v1 derives both from the cabinets.
- Doors, drawers or shelves of its own; casters; a wall mount; the pegboard wall the concept model draws behind the bench.
- The plywood cutting diagram drawing (0.6 build page), prices, the paid lock and the sample step flag (0.7).

## Anti-goals
- A box the builder's cabinets won't slide into, or a top that sits on the cabinets instead of the box.
- A part that can't be cut from a 4 by 8 sheet or the longest board the store sells.
- Any guessed spec: fastener sizes, counts and clearances come from the concept, the design page or FC-D25.

## What it builds on
| Needs | From | Release |
|---|---|---|
| Plan contract, inputs, rules library, reference data, endpoints | EP-Plan-Engine ST-01 to ST-08 | built |
| Live paid identity, kept off the live site | EP-Plan-Engine CR-24, CR-20 | 0.4, 0.5 |
| Steps in phases with caption, check, caution, people, worked on parts | EP-Plan-Engine CR-21 | 0.5 |
| Part letters | EP-Plan-Engine CR-22 | 0.5 |
| Plywood and hardboard as sheet stock | EP-Plan-Engine CR-23 | 0.5 |
| Sheets to buy from a strip layout | EP-Cut-Optimizer ST-02 | 0.5 |
| Cylinder shapes and hardware look for reference parts | EP-Plan-Engine CR-30 | 0.6 |
| A drawer that slides open | EP-Plan-Engine CR-31 | 0.6 |
| Explode offsets per part, camera view per step | EP-Builds-and-Guide ST-06 | 0.6 |
| `4x4` and `1x2` board stock | new seed rows, added in ST-01 | 0.6 |

## Stories

| ID | Title | Agent | Size | Status |
|---|---|---|---|---|
| [ST-01](ST-01_Inputs-generator-and-golden-cases.md) | File cabinet workbench inputs, parts and golden cases | Back end | L | Backlog (golden cases recomputed at 23/32 before Ready) |
| [ST-02](ST-02_Build-steps.md) | File cabinet workbench build steps | Back end | M | Backlog (after ST-01) |

## Questions for Robert
Settled 2026-12-15 (FC-D25): Robert pointed to his Dec 14 pedestal size and left the rest to Claude. One gate remains before ST-01 is Ready: recompute the golden cases at 23/32 plywood.

## Release
Built in 0.6.0, hidden: registered and configurable in UAT only. It goes on sale with every paid plan at 1.0. 

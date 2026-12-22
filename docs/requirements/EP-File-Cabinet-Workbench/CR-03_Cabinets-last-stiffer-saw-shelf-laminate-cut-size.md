# CR-03: Cabinets go in last, a stiffer saw shelf, the laminate's cut size

| Field | Value |
|---|---|
| Epic | EP-File-Cabinet-Workbench |
| Type | Change request (→ ST-01 parts and golden cases, ST-02 build steps) |
| Agent | Back end |
| Size | S |
| Status | Tracked in [epic.md](epic.md) only. Req 1 to 3 wait on Robert's pick for the saw shelf (FC-D57); Req 4 waits on the engine's trim allowance (see Depends on) |
| Depends on | ST-01 and ST-02 (built, #436, #438). Req 4: an EP-Plan-Engine change that lets a cut part carry a trim allowance, so the cut list gives the size you cut and the model the finished size (to be written by the engine cards' owner) |
| Design refs | [decisions.md](decisions.md) FC-D10, FC-D29, FC-D39, FC-D41, FC-D43, FC-D56 to FC-D58; [golden-cases.json](golden-cases.json); the 0.6 spec review of 2026-12-21 (Robert's c1x project, "Show file cabinet workbench in 3D") |

## Intent
To fix three things a review of the merged spec found, so a builder never lifts a box full of steel cabinets, the saw table stays flush with the counters, and the cut list matches what the steps tell them to cut, because each one would cost a real builder time or a do-over.

## What changes
- **Step order (FC-D56).** ST-02 had unit 1 take its cabinets (step 22) before the second unit was built and stood 30 in away (steps 23, 24), and "Build the second unit" repeated steps 10 to 22, cabinets included. Now, in `two-units-saw`, the cabinets go in last, after both boxes are set apart and level and the station is done. `one-unit` is unchanged.
- **Saw shelf (FC-D57).** ST-01 had one layer of 3/4 MDF for the saw shelf (E) across the 30 in station. It is now two layers glued face to face, 1 1/2 in thick. The shelf band (N) now covers the whole edge.
- **Laminate cut size (FC-D58).** ST-01's cut list gave the laminate tops (F) and the shelf laminate (G) at their finished size while ST-02 step 6 says to cut them 1/2 in bigger. The cut list now gives the size you cut.

## Definition of done
This change is complete when a default build's steps put every cabinet in after the units are set, level and the saw is bolted down, its saw shelf is two glued layers with the saw table still meeting the counters, and its cut list gives the laminate at the size step 6 cuts.

## Verified when
1. FC-GC-01's last step is "Slide in the cabinets", for all 6, and "Build the second unit" no longer mentions cabinets.
2. FC-GC-01's cut list has 2 saw shelves (E) at 30 x 19, and `sawShelfSurface` is still 33 1/4.
3. FC-GC-01's laminate rows (F, G) read 50 1/4 x 25 3/16 and 30 1/2 x 25 3/16, the sizes step 6 gives (once Req 4's engine change is in).

## Requirements
1. **Step order** (`two-units-saw` only; FC-D56). The steps run 1 to 21 as now, then: 22 "Build the second unit" (caption "Build the second unit the same way, steps 10 to 21." and the same hardware), 23 "Set the units apart", 24 "Screw on the shelf cleats", 25 "Make the saw shelf" (Req 3), 26 "Laminate the saw shelf", 27 "Fit the saw shelf", 28 "Bolt down the saw", 29 "Park the shop vac", 30 "Slide in the cabinets" (phase Cabinets, both units' cabinets, 2 people). Its caption: "With a helper, slide a cabinet into each of the {2n} bays, its front flush with the front of the box." plus the free-at-the-back sentence as now. The count stays 30 (28 with one cabinet per unit). Step 22's caption and steps 10 to 21 no longer hold the cabinets.
2. **Two shelf layers** (FC-D57). The saw shelf (E) is two parts, qty 2, each `G` x `cd` x `Tm` (`mdf-3-4`), ids `station-shelf-lower` and `station-shelf` (upper, unchanged), the lower directly under the upper. The shelf is `2·Tm` = 1 1/2 thick, so the band (N, 1 1/2 tall) is flush top and bottom: its Y becomes `shY`. The cleat line is `cline = down16(hs + P − Tm − sd)`, `shY = bT + cline`, the lower layer at `shY`, the upper at `shY + Tm`, and `ss = shY + 2·Tm + Tl` (still at most 1/32 low, FC-D26). The cleats (K) and the shelf laminate (G) keep their sizes; K's top is at `shY`.
3. **Fixings** (FC-D29, FC-D57). Step 25 "Make the saw shelf" (was "Nail on the shelf band"): "Lift the saw shelf layers (E) onto sawhorses. Glue them face to face, edges flush, and drive {2·S(G, 8)} screws 1 1/4" long up through the lower one, {S(G, 8)} along each long edge. Glue the front edge and nail the shelf band (N) across it with {S(G, 8)} brad nails 1 1/4" long, flush top and bottom." Hardware: `wood-screw-1-1-4in` 2·S(G, 8), `brad-1-1-4in` as now, `wood-glue` 1. Step 27 "Fit the saw shelf" drives its screws 2 1/2 in long (`screw-2-5in`, the same count), so each bites 1 in into the cleat. Step 23's spacer sentence reads "Lay one saw shelf layer (E) flat on the floor between them as a spacer, then lift it out." `wood-screw-1-5-8in` leaves the plan.
4. **Laminate cut size** (FC-D58; waits on the engine change in Depends on). The laminate tops (F) and the shelf laminate (G) declare a trim allowance of 1/4 in on each outside edge (a split half: none at the end where it meets the other half, FC-D49, FC-D54), so the cut list gives `L + 1/2` by `D + bt + 1/2` (FC-GC-01: F 50 1/4 x 25 3/16, G 30 1/2 x 25 3/16) and the model keeps the finished size. Step 6's caption is unchanged. Until the engine change is in, nothing in this requirement is built.
5. **Golden cases.** Update FC-GC-01, -05, -06 and -07 (the saw builds) for Req 1 to 4: cut list E qty 2, `sawShelfSurface`, hardware totals (FC-GC-01: `wood-screw-1-1-4in` +10, `screw-2-5in` 10, no `wood-screw-1-5-8in`), steps and FC-GC-01's step details. The `one-unit` cases change only for Req 4.
6. Not in this change: the sheet layout's plywood count (EP-Cut-Optimizer ST-02 places 4 in strips only along a strip, so the default build buys 3 plywood sheets where FC-D43 promises one per box; a change to that story, not this plan).

## Assumptions
- `screw-2-5in` has a price row (EP-Plan-Engine CR-37 keeps it, "already built").
- The MDF sheet has room for both shelf layers in the default build: each half-sheet strip holds a 48 1/4 in top and leaves 47 5/8 in, room for one 30 in layer each.

## Acceptance criteria
1. **CR-03.AC1** Given FC-GC-01, then step 30 is "Slide in the cabinets" (phase Cabinets, 2 people), step 22's caption is "Build the second unit the same way, steps 10 to 21.", and no step before 23 places a unit 2 cabinet.
2. **CR-03.AC2** Given FC-GC-02 (`one-unit`), then its steps and step order are unchanged.
3. **CR-03.AC3** Given FC-GC-01, then the cut list has E qty 2 at 30 x 19 x 3/4, the cleat line in step 24 is 24 11/16", and `sawShelfSurface` is 33 1/4.
4. **CR-03.AC4** Given FC-GC-01, then step 25 is "Make the saw shelf" with 10 `wood-screw-1-1-4in`, 5 `brad-1-1-4in` and 1 `wood-glue`; step 27 uses 10 `screw-2-5in`; and the hardware totals hold no `wood-screw-1-5-8in`.
5. **CR-03.AC5** Given FC-GC-01, then `station-shelf-lower`, `station-shelf` and the band touch face to face with no overlap, and the saw's base sits on the shelf laminate.
6. **CR-03.AC6** Given the engine's trim allowance, then FC-GC-01's F rows read 50 1/4 x 25 3/16 and G 30 1/2 x 25 3/16 in the cut list, and the model's laminate is flush with the trim.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
(filled in by the build agent)

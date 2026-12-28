# CR-03: The workbench drawn as the approved draft

| Field | Value |
|---|---|
| Epic | EP-File-Cabinet-Workbench |
| Type | Change request (→ ST-01) |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine/CR-38 (the tool library with the saw and vac, tool parts, the `metal`, `bright-metal`, `mdf` and `laminate` looks) |
| Design refs | FC-D56 (replaces FC-D48's "reference parts stay stand-ins" and ST-01's charcoal note); PE-D36 (tools are fixed library models); FC-D42; FC-D33 (every cabinet the same); `reference/file-cabinet-workbench.draft.js`, the model behind Robert's approved draft page, with its README (removed from the repo 2026-12-27 as unused (Robert); git history has it, last in commit `0cc9493`) |

## Intent
To give the workbench the approved draft's look, so the plan page, build page and step player show what Robert signed off: steel cabinets with silver pulls, a dark laminate counter on MDF, and the draft's miter saw and shop vac, because in 0.6 UAT he found the outdated charcoal stand-ins and a pale counter.

## What changes
- **ST-01 Req 7:** the MDF top (Q) and saw shelf (E) use the `mdf` look, and the laminate tops (F, and its halves) and the saw shelf laminate (G) use `laminate`. Plywood and lumber are unchanged.
- **ST-01 Req 8, the saw and vac:** the nine saw boxes and three vac boxes are replaced by one library tool each (`miter-saw-12-slider`, `shop-vac-16gal`), placed and facing the builder, plus the saw's long back stop, which the plan still builds because its length follows the station.
- **ST-01 Req 8, the cabinets:** they stay plan-built (they resize with the builder's cabinets) and take the draft's colours: steel body, fronts and drawer box, silver pulls and lock, and hanging files in the file drawer.
- **ST-01.AC12:** the first cabinet's hanging files also name the `drawer` slide.

## Already built, kept as is
Every cut part's size, position, letter, part number, explode offset and step; the golden cases; the drawer slide (FC-D14); the steps that work on the saw and vac (they match the `saw-` and `vac-` id prefixes, which stay).

## Definition of done
This change is complete when the default workbench's response draws, in the viewer, as the approved draft: steel cabinets with silver pulls, a dark laminate counter on brown MDF, the library saw on its shelf and the library vac under it.

## Verified when
1. On UAT, the workbench shows grey steel cabinets with silver pulls and a near-black laminate counter edged with pine trim.
2. The station shows the silver and orange sliding miter saw and the orange shop vac.
3. Open slides the first cabinet's file drawer out with its hanging files.

## Requirements
1. **Looks of cut parts** as "What changes" says.
2. **Cabinets.** Keep `AddCabinets`' boxes and add the hanging files from the draft's `cabinet()`: `floor((cd − 4) / 1.6)` boxes `(cw − 2.6) × 1.2 × 0.25` at X + 1.3, Y the file drawer front's bottom + its height − 1.6, Z 2.5 + 1.6·k, ids `-file-1` … `-file-N`, in **every** cabinet (FC-D33: one part number). Looks: body, fronts and drawer box `metal`; pulls and lock `bright-metal`; files `sheet`, every fourth (k = 0, 4, 8 …) `reference-accent`. In the first unit's first cabinet the files also name the `drawer` slide.
3. **Saw.** One tool part, id `saw-tool`, group `saw`, part number `M-01`, name "Miter saw", tool `miter-saw-12-slider`, facing `+z`, explode (0, 10, 0), assemble drop. Its footprint is centred across the station (X), its bottom on the saw shelf surface (`ShelfSurface`) and its front 0.2 in behind the build's front (`OverallDepth − 0.2`), as in the draft. Its table top lands at `ShelfSurface` plus the tool's `tableTop` height (3 3/4), so it meets the counter at the default saw drop.
4. **Saw back stop.** Two reference boxes in group `saw`, `M-01`, look `bright-metal`, ids `saw-stop-left` and `saw-stop-right`: the draft's `stop-±` boxes (`saw3d()`), 3.25 tall, running from 6 in over each counter (`xa − 6` on the left, `xb + 6` on the right) to the library saw's own fence ends at the station's centre ± 9, bottom at `CounterHeight`, from Z `OverallDepth − 15.6` to `OverallDepth − 15` (the draft's `zf − 0.6` to `zf`). They follow the station width, which is why they aren't part of the tool.
5. **Vac.** One tool part, id `vac-tool`, group `vac`, part number `V-01`, name "Shop vac", tool `shop-vac-16gal`, facing `+z`, explode (0, 0, 14), assemble slide-in. Its footprint is centred across the station, on the floor, its front 0.25 in behind the build's front, so it stays inside the build at every depth. It is always drawn, so the "Park the shop vac" step always has it. On very low builds (shelf underside under 27.8 in, none of the golden cases) its top pokes into the shelf, as ST-01's stand-in did: a fixed model can't shrink.
6. **Remove** `AddSaw` and `AddVac`'s stand-in boxes and the old pull and lock accent colours. Read footprints and the `tableTop` point from the catalog (CR-38 Req 5); write no tool size here.
7. **Tests.** Golden cases unchanged (the saw and vac still count one each). Add: FC-GC-01's cabinet looks per Req 2 and its MDF and laminate parts per Req 1; FC-GC-01's `saw-tool` and `vac-tool` placements per Req 3 and 5, and the stops per Req 4; in every golden case no reference part reaches past `OverallDepth` or below Z 0, and the saw's table top is within 1/32 of `CounterHeight` when the saw drop is 3 3/4.
8. Not in this change: any cut part, step text or hardware; the viewer (EP-Model-Viewer CR-19); other tools.

## Assumptions
- EP-Plan-Engine CR-38 is merged with `miter-saw-12-slider` and `shop-vac-16gal` in the catalog. EP-Model-Viewer CR-19 can merge before or after; until it does, the tools draw as their footprint boxes.
- The saw keeps a fixed 3 3/4 in table height (PE-D36: tools don't resize). At another saw drop the shelf is still cut for the builder's saw, and the drawn saw's table sits above or below the counter by the difference (FC-D56).

## Acceptance criteria
1. **CR-03.AC1** Given FC-GC-01, then every cabinet's body, fronts and drawer box are `metal`, its pulls and lock `bright-metal`, its files `sheet` or `reference-accent` per Req 2, and `u1-mdf`, `u2-mdf` and `station-shelf` are `mdf` and every laminate part `laminate`.
2. **CR-03.AC2** Given FC-GC-01, then the saw is exactly `saw-tool`, `saw-stop-left` and `saw-stop-right`, and the vac is exactly `vac-tool`, each placed per Req 3 to 5 within 0.001 in, and both tool parts pass the checker.
3. **CR-03.AC3** Given FC-GC-01, then the saw's table top (`saw-tool` min Y + 3.75) is within 1/32 of `CounterHeight`.
4. **CR-03.AC4** Given every golden case, then no reference part reaches past `OverallDepth` or below Z 0, `expected.reference` still matches, and the result passes `PlanResultChecker`.
5. **CR-03.AC5** Given FC-GC-01, then exactly the first unit's first cabinet's file drawer front, pull, box and files name the `drawer` slide, and every cabinet has the same set of part suffixes.
6. **CR-03.AC6** Given a 3 1/2 base, 24 in cabinets and a 6 in saw drop, then `vac-tool` is present, the "Park the shop vac" step adds it, and the result passes the checker.

## Questions
(none)

## Implementation notes
The generator applies the approved MDF, laminate and cabinet looks, adds hanging files to every cabinet, and moves the first cabinet's files with its drawer. The station places the fixed catalog saw and vac from their footprints and keeps two station-width stops. The reference stock labels and groups still match the golden cases. The saw's shelf height follows the entered drop, and the alignment test reads the fixed table height from the catalog's `tableTop` point.

- AC1: `CR03_AC1_TheWorkbenchUsesTheApprovedLooks` covers cabinet geometry and looks, MDF, laminate and split laminate.
- AC2: `CR03_AC2_TheStationUsesTheTwoCatalogToolsAndTwoBackStops` checks placement, facing, stops and checker results.
- AC3: `CR03_AC3_TheCatalogTableTopMeetsTheCounterAtDefaultDrop` checks the exact modeled counter surface.
- AC4: `CR03_AC4_TheGoldenReferencesStayWithinTheBuild` checks the reference bounds, golden counts and checker.
- AC5: `CR03_AC5_OnlyTheFirstFileDrawerAndItsContentsSlide` checks slide membership and cabinet parity.
- AC6: `CR03_AC6_TheLowestShelfStillHasAVacAndAParkingStep` covers the low-shelf case.

Visual verification remains for UAT with the tool renderer from EP-Model-Viewer CR-19.

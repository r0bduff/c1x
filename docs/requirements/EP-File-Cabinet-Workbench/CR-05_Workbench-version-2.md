# CR-05: File cabinet workbench version 2, built the way it's really built

| Field | Value |
|---|---|
| Epic | EP-File-Cabinet-Workbench |
| Type | Change request (→ ST-01, ST-02, CR-03) |
| Agent | Back end |
| Size | L |
| Release | 0.7.0 |
| Status | Built first, written after (#566); tracked on the board |
| Depends on | EP-Drawn-Plans ST-01, ST-04, ST-05 |
| Design refs | FC-D58 to FC-D62, PE-D41 to PE-D43; the redesign mockup's workbench plan and build boards; Robert's build step guide |

## Intent
To rebuild the workbench as a new version with the counter height as the input, the box built the way it is really built, three screws, the fewest sheets and 42 pictured steps, so it can move to the drawn plan and build pages while builds saved on version 1 keep their cuts and pages.

## What changes
- **New version `file-cabinet-workbench@2`** with `picturesFrom` 2. Version 1 stays for saved builds.
- **Counter height is the input** (FC-D58): 37 in by default, in half inches, from the cabinet's height plus 6 in up to 42 in. The feet are cut to reach it. Other sizes step in eighths.
- **The box** (FC-D59): sides stand on the bottom and carry the top, so tops and bottoms are one part (B). Plywood is 23/32 in cabinet grade, sold and counted as 3/4 in.
- **Three wood screws** (FC-D60): #10 × 3 1/2 in exterior in the base; #8 × 1 1/4 in pocket screws in the box and up into the MDF, four a bay; #8 × 2 in flat heads from the box into the base, in the cleats (five each) and in the saw shelf. No screw through the counter's face.
- **Fewest sheets** (PE-D41): two plywood sheets at the default instead of three.
- **42 steps** at the default (FC-D61), one job each with its own picture, written from the build step guide. The second box repeats every step. The saw shelf stands in the gap as the spacer. Parts built already can be hidden; the result names its drawing's height over the saw (PE-D43).
- **Before paying**, only the base frame and feet steps are `free` (FC-D62).
- **Migration** `WorkbenchVersionTwo` adds the new stock, screws and tools. No existing row changes.

## Already built, kept as is
Version 1's cuts, steps and pages for builds saved on it; the price and the "Built and tested" status (CR-04).

## Definition of done
This change is complete when `file-cabinet-workbench@2` is the plan the site opens, its 42 steps read and draw right at every size, and version 1's recorded answers are unchanged.

## Verified when
1. On UAT, the default workbench needs two plywood sheets and has 42 steps.
2. Asking for a counter the feet can't reach says which heights they can.
3. A build saved on version 1 opens with version 1's cuts and pages.

## Requirements
1. `file-cabinet-workbench@2` beside version 1 in the catalog; the latest is 2.
2. Inputs, parts, screws, layout and steps as above.
3. A counter height the feet can't reach is refused with the heights they can.
4. A frame on the floor (no feet) is drawn without feet.
5. The second box is built like the first.
6. Not in this change: the pages (EP-Drawn-Plans ST-06), version 1, which stays as released.

## Assumptions
- EP-Drawn-Plans ST-01, ST-04 and ST-05 are in place.

## Acceptance criteria
1. **CR-05.AC1** Given every size the tests try, then every step reads and draws right.
2. **CR-05.AC2** Given the defaults, then the bench matches the approved mockup: two plywood sheets and 42 steps.
3. **CR-05.AC3** Given the second box, then its steps repeat the first's.
4. **CR-05.AC4** Given a counter the feet can't reach, then the error says what they can.
5. **CR-05.AC5** Given a frame on the floor, then it has no feet.
6. **CR-05.AC6** Given an unpaid workbench, then only the base's pictures are sent.
7. **CR-05.AC7** Given the migration, then no existing row changes, and version 1's recorded answers are unchanged.

## Questions
- FC-D60 and FC-D62 are marked "Claude's call from the mockup; to confirm": the MDF screws and the count in each cleat, and what shows before paying. Built as logged; a change after UAT would be a new version (CR-42).

## Implementation notes
Built in #566, before this change was written. `src/Plans.Core/Plans/FileCabinetWorkbench/FileCabinetWorkbenchV2.cs`; migration `20261227144033_WorkbenchVersionTwo`. Checks: `FileCabinetWorkbenchV2Tests` (`EveryStepReadsAndDrawsRightAtEverySize`: AC1; `TheDefaultIsTheBenchRobertApproved`: AC2; `TheSecondBoxIsBuiltLikeTheFirst`: AC3; `ACounterTheFeetCantReachSaysWhatTheyCan`: AC4; `AFrameOnTheFloorHasNoFeet`: AC5; `BeforeItIsPurchasedOnlyTheBasesPicturesShow`: AC6), `MigrationTests`, `ReleasedPlansTests` (AC7), `FileCabinetWorkbenchApiTests`.

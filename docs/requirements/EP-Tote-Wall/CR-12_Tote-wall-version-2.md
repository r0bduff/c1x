# CR-12: Tote wall version 2, in up to 18 steps that describe their pictures

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Change request (→ CR-09, ST-02's steps) |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Status | Built first, written after (#563; the step stool wording in #565); tracked on the board |
| Depends on | EP-Drawn-Plans ST-01 |
| Design refs | TW-D40, PE-D38, PE-D40; the redesign mockup's tote wall build steps |

## Intent
To give the tote wall the redesign's steps, one job each with its own picture, as a new version, so it can move to the drawn plan and build pages while builds saved on version 1 keep their steps.

## What changes
- **New version `tote-wall@2`** with `picturesFrom` 2. Version 1 stays for builds saved on it.
- **Steps:** up to 18, one job each. Marking and transferring the rail heights are separate steps, and so are marking, cutting and screwing on the braces. Every step describes its picture and counts its screws.
- **Words:** those of the redesign mockup at all 384 sizes it covers, following the counts at every other size. A check may have up to three short sentences ("Tight?").
- **Step stool warning:** "You'll need a step stool for this layout to access any totes above 72"."

## Already built, kept as is
Version 1's parts, positions, part numbers, letters, cuts and hardware, which version 2 repeats exactly.

## Definition of done
This change is complete when `tote-wall@2` is the plan the site opens, its steps read and draw right at every size, and it is the same rack as version 1.

## Verified when
1. On UAT, the default tote wall (4 × 5) has 18 steps, each with its own picture.
2. Its cut list and shopping list match version 1's at the same size.
3. A build saved on version 1 opens with version 1's steps.

## Requirements
1. `tote-wall@2` beside `tote-wall@1` in the catalog; the latest is 2.
2. Parts, positions, part numbers, letters and hardware are version 1's at every size.
3. Up to 18 steps, one job each, as above, each with a picture that passes the checker and a screw count.
4. The frames are built lying on the floor, one on top of the other.
5. Words as above; the step stool warning reads as above.
6. Not in this change: version 1's steps, which stay as released (CR-42).

## Assumptions
- Picture steps exist (EP-Drawn-Plans ST-01).

## Acceptance criteria
1. **CR-12.AC1** Given every size from 1 × 1 to 8 × 6, every option and three totes, then every step reads and draws right.
2. **CR-12.AC2** Given the same inputs at versions 1 and 2, then the parts, positions, letters and hardware are the same.
3. **CR-12.AC3** Given the default build, then 18 steps.
4. **CR-12.AC4** Given the frame steps, then the frames are drawn lying on the floor, one on top of the other.
5. **CR-12.AC5** Given a layout with a tote above 72", then the step stool warning reads exactly as above.
6. **CR-12.AC6** Given version 1's recorded answers, then they are unchanged.

## Questions
(none)

## Implementation notes
Built in #563, before this change was written; the step stool wording came in #565. `src/Plans.Core/Plans/ToteWall/ToteWallV2.cs`. Checks: `ToteWallPictureStepsTests` (`EveryStepReadsAndDrawsRightAtEverySize`: AC1, configuring 1,152 tote walls; `ItIsTheSameRackAsVersionOne`: AC2; `TheDefaultBuildHasEighteenSteps`: AC3; `TheFramesAreBuiltLyingOnTheFloorOneOnTopOfTheOther`: AC4), `ReleasedPlansTests` (AC6), and the API and UAT tests for the tote wall. The words were compared once with the mockup's at all 384 sizes it covers (6,320 steps, no differences); that comparison isn't kept as a test.

# CR-01: Steps 3 to 5 show the pieces laid flat

| Field | Value |
|---|---|
| Epic | EP-Power-Wall |
| Type | Change request (→ ST-02 Req 6) |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine CR-40; EP-Builds-and-Guide CR-16 |
| Design refs | Follow-up #485; PW-D45, PW-D52; concept model `prototypes/power-wall-model/power-wall.js` `steps()` (`sheetLay`, `partLay`, `cleatLay`) |

## Intent
To show the cutting steps as they look on the floor, because their captions talk about strips and the cleat rip while the picture shows the finished box.

## Requirements
All sizes in inches, house coordinates (Y up). Pieces are plywood thickness `t` unless said, lie flat at y = 0, and start at z = 40, clear of the wall. Strips, pieces and their order come from the same sheet layout as the step captions and the cutting diagram. Each sheet after the first starts 52 further along z.

1. **Step 3, the sheet cut into strips.** Crosscut first: one piece per strip, strip width along x and 48 along z, side by side from x = 0 with a 0.6 gap; then the unused rest of the 96 as one offcut.
2. **Step 4, the strips cut to length.** Each strip's pieces in order along z from 40, piece length along z, 0.6 gap, each with its letter; an offcut fills what is left of the strip's 48.
3. **Rip-first racks** (wider than 48", PW-D45): the same with x and z swapped: strips 96 along x, stacked along z from 40, pieces in order along x.
4. **Step 5, cleats and lip.** The two cleats as the rack's own cleat parts (same length and 45 degree bevels), laid flat as they come off the saw (first cleat wide face up, second wide face down, so the slopes are parallel and fit back together as the step's check says), their bevels facing across a 0.8 gap; then the lip (1x2) 3 beyond them along z. Each carries its letter.
5. Offcuts use the context look. Views stay as ST-02 Req 6 sets them. No other step, caption, part, cut list, price or golden size changes.

## Acceptance criteria
1. **CR-01.AC1** Given PW-GC-01, then step 3's layout is strips 19 7/8, 9 1/4, 9 1/4, 9, 6 1/2 and 3 1/2 wide in that order, each 48 along z, plus one offcut, and no two pieces overlap.
2. **CR-01.AC2** Given each `ok` golden case, then step 4's lettered pieces are exactly the sheet layout's pieces, each at its own length and width, with no overlap.
3. **CR-01.AC3** Given PW-GC-06, then steps 3 and 4 lay the strips along x.
4. **CR-01.AC4** Given PW-GC-01, then step 5's layout is two cleats and the lip, and no other step than 3, 4 and 5 has a layout.
5. **CR-01.AC5** Given each `ok` golden case, then parts, cut list, hardware and extent are unchanged.

## Questions
(none)

## Implementation notes
Built in `Plans.Core/Plans/PowerWall`: new `PowerWallLayouts.cs`, and `PowerWallSteps.cs` gives steps 3, 4 and 5 their `Layout`. No API contract or `web/` change.

**Choices the story left open**
- Gaps between strips and pieces are 0.6 and are only for seeing them apart. Offcut sizes are the real leftover, with a 1/8 saw cut taken off for each strip or piece.
- A part narrower than its strip (rip first only) is drawn at its own width along the strip's first edge; the sliver beside it is not drawn.
- Step 4's pieces carry no slots or cord hole (not cut yet). Step 5's cleats keep their 45 degree bevel, slopes parallel (Req 4, corrected in review: both wide face down would not fit back together).

**Tests** (`tests/Plans.Core.Tests/PowerWall/PowerWallStepsTests.cs`): `CR01_AC1` to `CR01_AC5`, one per criterion. `ST02_Req2_EveryValidRack...` now also checks that no layout pieces overlap on any rack size in its sweep.

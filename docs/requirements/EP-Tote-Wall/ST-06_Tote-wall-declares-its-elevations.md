# ST-06: The tote wall declares its front elevation

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.4.0 (proposed) |
| Depends on | EP-Plan-Engine CR-15 |
| Design refs | EP-Drawings DR-D2, DR-D4; [golden-cases.json](golden-cases.json) TW-GC-01, TW-GC-13; EP-Plan-Engine CR-15 |

## Intent
To have the tote wall name the flat view it can be drawn in, with the rail heights to write on it, so the plan page can show its front drawing, because only the tote wall knows that the rail tops are the numbers a builder marks on the uprights.

## Definition of done
This story is complete when the tote wall's plan answer lists a front elevation that shows the totes and the rail heights, and every golden case still configures exactly as before.

## Verified when
1. `GET /api/v1/plans/tote-wall` lists one view: "Front elevation".
2. Both name the rail heights as their height marks, and the rail heights table in a configured result is what they point at.
3. Every tote wall golden case still passes.

## Requirements
1. **View** (DR-D4):
   - id `front`, title "Front elevation", direction `front`, totes shown, height marks from table `railHeights`, column `Rail top`.
2. The CR-15 registered-plans test passes for the tote wall (its default result has a `railHeights` table with a `Rail top` column of lengths in inches, TW-GC-01).
3. Not in this story: changing any part, summary value or rule; any other view; any `web/` change.

## Assumptions
- EP-Tote-Wall ST-02 (the generator) is released and EP-Plan-Engine CR-15 is merged.
- The summary's rail heights table keeps the key `railHeights` and its `Rail top` column is the rail top height from the floor.

## Acceptance criteria
1. **ST-06.AC1** Given the registered tote wall, when its detail is read, then `views` is exactly the one view above.
2. **ST-06.AC2** Given TW-GC-01, when configured, then the `railHeights` table's `Rail top` column reads 15 7/8, 31 7/8, 47 7/8, 63 7/8 and 79 7/8 inches (the golden case's `railTops`), proving the marks point at real heights.
3. **ST-06.AC3** Given TW-GC-13 (wall-mounted), then the same view applies and the `railHeights` table is present with the same heights.
4. **ST-06.AC4** Given every golden case TW-GC-01 to TW-GC-19, then each still produces its expected result exactly as before (no expected value changes).

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
(filled in by the build agent)

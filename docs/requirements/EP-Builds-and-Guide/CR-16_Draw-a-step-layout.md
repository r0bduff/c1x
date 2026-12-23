# CR-16: The step player draws a step's own parts

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Change request (→ ST-03 step player) |
| Agent | Front end |
| Size | S |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine CR-40 (`layout` in the configure response) |
| Design refs | Follow-up #485 |

## Intent
To draw a step's own layout when it has one, so a builder sees the plywood flat while cutting it instead of the finished box.

## Requirements
1. When the current step has `layout`, the model shows only those parts (none of the build, no ghost, no tools), from the step's view, framed to fill the model area like any other model.
2. Leaving the step restores the build as it would be had the layout step never been shown, going forward, back or jumping.
3. Layout parts are drawn with the same shapes, cuts and looks as other parts. They don't open, pull out or move.
4. No plan code in `web/`: any plan's layout draws this way.
5. Not in this change: letters or dimension lines drawn on parts.

## Acceptance criteria
1. **CR-16.AC1** Given a step with a layout, then only the layout's parts are shown.
2. **CR-16.AC2** Given the next or previous step without one, then the build for that step is shown and no layout part remains.
3. **CR-16.AC3** Given a 390 px wide screen and a desktop, then the layout fits inside the model area.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

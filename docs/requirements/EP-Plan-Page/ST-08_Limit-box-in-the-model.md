# ST-08: The model shows your max height and width

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-03 (the live answer); EP-Model-Viewer ST-02, ST-09 (the viewer and its dimension lines); EP-Plan-Engine/CR-16 (checks carry an optional `limit`: axis, value, valueText, label) and EP-Tote-Wall/CR-08 (max width) |
| Design refs | Design canvas Plan board, limit box (faint orange back plane, dashed edges, "max height X" and "max width X" labels); decisions PP-D13 |

## Intent
To draw the person's max height and max width as a box around the model, so they can see at a glance whether their rack fits the space they have, because a number in a check is easy to miss and a red edge through the model isn't.

## Definition of done
This story is complete when setting a max height or max width draws a dashed limit box with labelled edges around the model, grey when the build fits and red when it doesn't, and clearing the limit removes it.

## Verified when
1. Setting a max height on the default build draws a faint back plane and dashed edges at that height, labelled "max height" with the length.
2. Setting one below the build's height turns the box red, with a red failed check, and the model still shows.
3. Clearing the limit removes the box and its label.

## Requirements
1. **For each check that carries a `limit`** (axis Y = height, X = width, and its value), draw that limit. Sizes come from the limit's value, centred on the build's extent as the design does; the build's own size comes from the answer's extent. The page writes no fit rules and reads no input keys.
2. **Red or grey** follows the status of the check that carries the limit (failed = red, anything else = grey), not a comparison the page makes (PP-D13).
3. **What is drawn** (as the design): a faint back plane (about 7% tint, orange when fitting, red when not), dashed edges at the limit (grey, or red when failed), and a labelled dimension line for each limit: the limit's `label` and `valueText` exactly as the engine sends them (e.g. "Max height" and its length text); the page formats nothing.
4. A plan whose checks carry no `limit` shows no box.
5. **Labels are HTML**, not painted in the 3D canvas, so fractions display the same way as elsewhere (EP-Configurator ST-07 when built).
6. **Motion:** the box eases to a new limit with the model; reduced motion jumps.
7. **Phones:** labels stay readable at 375 wide and never overlap the summary pill; the box never changes the framing the viewer chose.
8. Not in this story: the 1 in clearance the prototype takes off the max height (the engine's check decides what fits), a box for depth.

## Assumptions
- CR-16 adds an optional `limit { axis, value, valueText, label }` to a check (the engine's Axis: Y height, X width), so the page needs no tote-wall words. Until it merges, the page is built against a fixture of that shape.
- A cleared limit means the engine sends no limit on that check.

## Acceptance criteria
1. **ST-08.AC1** Given a made-up answer with one check carrying a height `limit` (axis Y), then a box with a "max height" label is passed to the viewer and drawn grey; the page code contains no tote-wall words.
2. **ST-08.AC2** Given the TW-GC-04 fixture (max height 72 on the default build, failed check), then the box is red and the model is not dimmed.
3. **ST-08.AC3** Given both limits set and only the width check failed, then the width edges are red and the height edges stay grey.
4. **ST-08.AC4** Given a limit cleared, then its edges and label are removed.
5. **ST-08.AC5** Given an answer whose checks carry no `limit`, then no box code runs.
6. **ST-08.AC6** Browser tests at phone and desktop: box and labels visible, no overlap with the summary pill at 375, no console errors. PR screenshots at both sizes, grey and red.
7. **ST-08.AC7** Manual check in UAT: Robert sets a max height and width on his phone and the box matches the design board.

## Questions
(none — build agents add questions here and stop)

## Implementation notes
(filled in by the build agent)

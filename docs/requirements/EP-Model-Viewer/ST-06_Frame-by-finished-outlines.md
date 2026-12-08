# ST-06: Model size and framing from the finished parts

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-02, EP-Plan-Engine CR-11, EP-Tote-Wall ST-02 (the `tote-wall-default.json` fixture) |
| Design refs | [decisions.md](decisions.md) MV-D3, MV-D11; EP-Plan-Engine CR-11 |

## Intent
To size the camera and the floor dimension line from each part's finished shape, so the user sees the rack's true width (91½" for the default tote wall) next to the summary, because a braced part's bounding box includes the waste cut off its ends and would make the model read about 6" wider than the rack is.

## Definition of done
This story is complete when the viewer frames the model and draws the floor dimension line from the parts' finished outlines, so the default tote wall's line reads 91½" on phone and desktop.

## Verified when
1. On `/tote-wall` (phone and desktop), the orange floor line reads the same width as "91½ in wide".
2. The braces' ends sit flush with the end uprights; nothing is drawn or framed left of the rack.
3. A part that isn't turned frames exactly as before.

## Requirements
1. **Extent** (MV-D11): the viewer reads the build's overall extent from the configure result (`extent`, EP-Plan-Engine CR-11: the union of every part's finished outline, worked out by the engine). The viewer does no outline maths of its own.
2. **Framing** (amends ST-02 Req 6): the camera fit and the floor dimension line use `extent`, never the union of parts' `min`/`size`. The floor line's label is `extent`'s width text.
3. **Phone and desktop:** same rule at 375 × 812 (touch) and 1280 × 800; the dimension label stays readable and inside the canvas at both.
4. Not in this story: holes and slots (still ignored), any change to `min`/`size` (they stay bounding boxes, EP-Plan-Engine CR-A).

## Assumptions
- ST-02 is done (generic viewer draws clipped, turned parts).
- EP-Plan-Engine CR-11 is merged and the generated client has `extent`.
- EP-Tote-Wall ST-02 committed `web/src/testing/fixtures/tote-wall-default.json` (TW-GC-01), re-recorded after CR-11 so it carries `extent`.
- `min` and `size` of a turned part are its bounding box, by design (CR-A).

## Acceptance criteria
1. **ST-06.AC1** Given the ST-02 hand-made fixture with an `extent` wider than its parts' boxes, when it is framed, then the camera and floor line follow `extent`, not the parts' `min`/`size`.
2. **ST-06.AC2** Given `tote-wall-default.json` (TW-GC-01), when the viewer frames it, then the floor dimension line spans X 0 … 91.5 within 1/16 in and the label reads the API's width text.
3. **ST-06.AC3** Given `tote-wall-default.json`, when it is drawn at 375 × 812 and at 1280 × 800, then the whole rack and the dimension label are inside the canvas and no brace extends past X 0 or 91.5 by more than 1/16 in.
4. **ST-06.AC4** Given a response with no turned parts, when it is framed, then the camera and dimension line are identical to ST-02's.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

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

**What was built** (all in `web/`)
- `viewer/framing.ts` (new): `frameOf(extent)` gives the camera's centre and radius and the floor line's ends from the extent's `min`/`size`, and `cameraDistance` is ST-02's pull-back rule moved out of the scene so tests can use it. No outline maths: it only reads the extent.
- `viewer/parts-scene.ts`: `setParts(parts, extent)` frames and draws the floor line from `frameOf(extent)`. The union-of-boxes code is gone. With no parts or no extent it draws nothing.
- `viewer/parts-viewer.ts`: new required input `extent` (`Extent | null`, from the same response as `parts`). `null` shows the quiet message, never box-union framing. The floor line's label is a page element showing `extent.widthText`; the scene moves it next to the line every frame.
- `pages/home` and `pages/tote-wall` pass `response.extent`. Home keeps `{ parts, extent }` per plan; a response without an extent counts as failed.
- `Extent` added to `api/models.ts`.

**Decisions the story left open**
- **The label did not exist.** ST-02 drew a line with no text, but Req 2 and AC2 need a label. I made it a page element (not text inside the 3D scene) so it stays crisp and 14px at any size, can be read by tests, and stays inside the canvas. It sits just below the line's middle and follows the model as it turns. Colour is `--orange-ink` (the token for orange text) on a paper pill with a hairline border.
- **The pill backing.** The existing floor line is at `min.z − 8`, which is behind the rack's back (Z grows toward the room), so for part of each turn the label floats over the rack. Without a backing, orange text on the dark totes was unreadable (seen in a screenshot). I left the line's Z alone because AC4 says no-turned builds frame exactly as in ST-02. Robert: if you want the line and label in front of the rack, say so as a change; ST-09's labelled lines will likely settle it.
- **Missing extent.** `extent` is nullable in the API (null only for an invalid result). The viewer treats a missing extent like a failed load rather than falling back to the parts' boxes, since Req 2 says never to frame by them.

**Not done**
- Holes and slots (Req 4). `min`/`size` untouched.
- Safari/iPhone untested (Chromium only, like ST-05).
- The hand-made fixture `viewer-parts.json` still has `extent: null`. AC1's wider extent is built in the test from that fixture's own boxes, so the fixture file is unchanged.

**Tests that prove each AC**
- AC1: `ST06_AC1 …` in `viewer/framing.spec.ts` (an extent wider than the fixture's boxes drives the line, centre and radius).
- AC2: `ST06_AC2 …` in `framing.spec.ts` (line spans X 0 … 91.5 within 1/16 in; the parts' own boxes are wider than that, so the test could fail), `viewer/parts-viewer.spec.ts` (label text is the extent's width text; no extent shows the message and draws nothing), both page specs (the viewer is handed the response's extent), and `e2e/frame-by-extent.spec.ts` (label text in a real browser on `/tote-wall` and `/`, both sizes).
- AC3: `ST06_AC3 …` in `framing.spec.ts` (no brace is drawn outside X 0 … 91.5 ± 1/16 in; every corner of the extent and the line's ends stay inside the picture at 16 spin angles on phone, phone-sideways and desktop canvases) and `e2e/frame-by-extent.spec.ts` (the label stays inside the canvas over 12 looks while the model turns; 14px or more; `--orange-ink`), both sizes.
- AC4: `ST06_AC4 …` in `framing.spec.ts` (the default wall's unturned parts frame to exactly what ST-02's box-union gave).

**Screenshots:** `npx playwright test screenshots` writes `test-results/shots/{phone,desktop}-{home,tote-wall}.png`; the CI `browser-tests-*` artifact carries them for the PR.

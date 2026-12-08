# ST-02: Generic parts viewer

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-01 (for the part types), ST-05 (browser tests) |
| Design refs | [decisions.md](decisions.md) MV-D3, MV-D5, MV-D8, MV-D9; `docs/design/SPEC.md` "3D viewer"; `docs/design/reference/parts-viewer.js`; [paper-test.md](../EP-Plan-Engine/paper-test.md) §5.3 and §5.6; EP-Plan-Engine PE-D6, PE-D8, PE-D19 |

## Intent
To draw any plan's parts exactly as the engine returns them, so the user sees the real build (including tilted braces with angled ends) in the approved look, because the 3D model is how people judge whether a plan fits their space, and a viewer that knows one plan can't show the next.

## Definition of done
This story is complete when the viewer takes the API's part list and draws every part in the right place, size, angle and look, with the approved load animation and hero/drag behaviour, and contains no plan-specific code.

## Verified when
1. Given the recorded default tote wall response, the viewer shows the frames, rails, totes and two diagonal back braces, the braces with plumb ends, in the approved look.
2. A part turned about each of the three axes lands where its `min` and `size` say, turned the right way.
3. Searching the viewer code finds no plan names, part ids or stock ids.

## Requirements
1. **Input:** the API's part list (ST-01 types), not `ViewerBox`. Delete `ViewerBox.kind` and the hard-coded part types; the viewer reads only the generic fields.
2. **Placement** (paper test §5.6): build each part in its own frame from `length`, `width`, `thickness` and `orientation`, centred on its origin; if `rotation` is set, turn it by θ = atan2(rise, run) about its thickness axis, from `faceAxes[0]` toward `faceAxes[1]` (three.js signs: thickness Z → `rotation.z = +θ`; thickness X → `rotation.x = +θ`; **thickness Y → `rotation.y = −θ`**); place its centre at `min + size / 2`. Coordinates per CLAUDE.md (inches, Y up, origin floor back-left).
3. **Clips (MV-D3):** a part with `clip` cuts is drawn as its face outline with each clipped corner replaced by the clip line, extruded through the thickness. Holes and slots are ignored for now.
4. **Look (MV-D9)** by `appearance`; containers use `containerHints` (lip height, rim, bottom inset) for the body-and-lid shape, as the reference viewer does. Colours from the brand tokens.
5. **Load animation** by `assemble` (`grow` from the floor, `drop` from above, `slide-in` from the front), ordered by `step`, staggered, about 2 s in all. A turned part never uses a world-axis scale (`grow`): animate it in its own frame or treat it as `drop` (§5.6 item 4).
6. **Framing:** camera and the orange floor dimension line come from the bounding box of all parts, not from any plan value.
7. **Behaviour kept from SPEC:** `hero` and `drag` modes, `setView('iso' | 'front' | 'side')`, reduced motion (no spin, no animation), lazy three.js, pause off-screen, pixel ratio cap 2, dispose on destroy.
8. **Phones (MV-D10):** one-finger sideways drag turns the model; vertical swipes scroll the page (`touch-action: pan-y`); no pinch-zoom on the model; the canvas resizes on rotate and on window resize without stretching; the default build is drawn within 3 s on a mid-range phone (README "Phones first").
9. **Empty and error states (MV-D5):** with no parts, or when told the load failed, show the empty state text, never demo geometry.
10. **Fixture (MV-D8):** commit a small hand-made response with a square part, a part turned about Z with two full-width clips (a brace), and parts turned about X and Y, for the tests.
11. Not in this story: calling the API (ST-03, ST-04), labels and selection, holes and slots, the form.

## Assumptions
- `docs/design/reference/parts-viewer.js` and the current `parts-scene.ts` are the starting point for look and behaviour.
- The API's `size` and `min` for a turned part are its bounding box (EP-Plan-Engine CR-A).

## Acceptance criteria
1. **ST-02.AC1** For each part in the fixture, the drawn object's world bounding box equals the part's `min` and `size` (within 0.001 in).
2. **ST-02.AC2** For the turned parts, the drawn outline's corners match the expected turned corners (within 0.001 in), for thickness along X, Y and Z, including the −θ case for Y.
3. **ST-02.AC3** A clipped part's outline has the clip lines, not the blank corners.
4. **ST-02.AC4** Each `appearance` and `assemble` value maps to its material and animation; an unknown value falls back to `lumber` / `drop` without breaking.
5. **ST-02.AC5** No plan id, part id pattern, stock id or the word "tote" appears in the viewer code (a test greps the viewer folder).
6. **ST-02.AC6** With reduced motion set, nothing spins or animates.
7. **ST-02.AC7** With an empty part list the empty state shows and no geometry is created.
8. **ST-02.AC8** Manual check (screenshots in the PR): the fixture and, once EP-Tote-Wall ST-02 has committed it, the default tote wall fixture, in `hero` and `drag` modes, at both sizes (375 × 812 and 1280 × 800).
9. **ST-02.AC9** Browser tests (ST-05), phone project: a sideways touch drag on the canvas turns the model; a vertical swipe scrolls the page; rotating the device keeps the model in proportion. Both projects: no console errors.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes

**What was built** (all in `web/`)
- `viewer/part-shapes.ts` (new): turns one API part into three.js objects with no WebGL, so tests can measure it. Face outline from `length`/`width`/`thickness`/`orientation`/`faceAxes`, clips replace corners, extruded through the thickness, centred on `min + size / 2`, turned by θ = atan2(rise, run) about the thickness axis (Y gets −θ). Looks by `appearance`; containers get a body that narrows toward the bottom and a full-size lid from the lip up, from `containerHints`. `motionFor` maps `assemble` to a motion (unknown → `drop`; a turned `grow` → `drop`).
- `viewer/parts-scene.ts`: `setBoxes(boxes, overallWidth)` is now `setParts(parts)`. Arrival is ordered by `step`, spread evenly so the whole build lands in about 2 s. The floor dimension line and the camera framing come from the box around every part's `min`/`size`; the golden-wall tuning constants are gone. `grow` scales about the floor, so an upright that starts above it rises with it.
- `viewer/parts-viewer.ts`: inputs are `parts` (the API's list), `failed`, `mode`, `label`, `offsetX`, `hidden`. No parts or `failed` shows "The model is taking a break. Try again in a moment." and draws nothing (the canvas is never asked for a drawing context). If the drawing can't start (no WebGL, or three.js doesn't download) it shows the same message instead of a blank box; it doesn't retry until the page is reloaded. The canvas carries `data-ready` once the model is up, for browser tests (and a later 3-second load check).
- `viewer/viewer-box.ts` is deleted (`ViewerBox`, `kind`); `ViewerMode`/`ViewerPreset` moved to `viewer/viewer-types.ts`. `Axis` added to `api/models.ts`.
- `pages/demo-tote-wall.ts` (moved out of the viewer folder so AC5 can hold) now hands the viewer `Part`s instead of boxes. It is still stand-in data and ST-03/ST-04 delete it. The home page and `/tote-wall` only changed to pass `[parts]`.
- Fixture `src/testing/fixtures/viewer-parts.json` (MV-D8): a square part, a brace turned about Z (3-4-5 slope, two full-width clips), parts turned about X (negative rise) and Y, and a container.

**Decisions the story left open**
- **ST-02.AC1 for clipped parts.** AC1 says every part's drawn bounding box equals its `min` and `size`. For a turned part with full-width clips that cannot be true: `size` is the box around the turned blank, including the corners the clips cut off (paper test §5.3), so the drawn brace is smaller. I tested it as: an unclipped part equals `min`/`size` exactly; a clipped part's blank (cuts removed) equals them exactly, and its clipped drawing stays inside them with the same centre. The clipped shape itself is proved by AC2 (corners) and AC3 (outline). Robert: if you meant something else, say so; the finished-outline extent is EP-Model-Viewer ST-06.
- **Container shape.** Hints don't say how the body narrows. Body = footprint minus `rim` on each side, from the floor to the lip, narrowing a further `bottomInsetX`/`bottomInsetZ` per side at the bottom; lid = full footprint from the lip to the top. Only applies to an upright, unturned container whose hints leave a body and lid with real size; anything else is drawn as a plain charcoal block.
- **Colours** for `lumber-treated` (pine with a faint green tint) and `sheet` (paler pine) are new values in `part-shapes.ts`; the rest are the existing token values.
- **Framing** now fits the bounding sphere of the parts at any aspect ratio (a general rule, replacing numbers tuned on the old demo wall), so the default rack sits a little smaller and lower in its frame than the old demo did. ST-06/ST-07 own further framing.
- **AC5 test** is a node test (`web/scripts/viewer-generic.test.mjs`, run by `npm run api:test`, which CI already runs) because the Angular unit tests can't read files. It scans the viewer folder's code, not its `.spec.ts` files (those read the fixtures). It bans the word "tote", part id patterns like `upright-` and stock ids like `2x4`.

**Not done**
- Holes and slots are ignored (MV-D3). Calling the API, labels, selection and the form are later stories.
- **AC8 screenshots:** the pages still draw stand-in data, so the two fixtures can't be shown by any page yet. I took them with a temporary local patch (hand-made fixture and the default build, hero and drag, phone and desktop, plus a rear view showing both diagonal braces with plumb ends); they are not committed. The CI screenshot job (`browser-tests-*` artifact) shows the pages at both sizes. ST-03/ST-04 will show the default build for real.
- Safari/iPhone untested (Chromium only, like ST-05).

**Tests that prove each AC**
- AC1: `ST02_AC1 …` ×3 in `viewer/part-shapes.spec.ts` (fixture, clipped parts, every part of the default tote wall fixture).
- AC2: `ST02_AC2 …` ×5 there (corners for Z, X, Y; the −θ case for Y; the other-way case). Checked by flipping the Y sign: two tests fail.
- AC3: `ST02_AC3 …` ×3 there.
- AC4: `ST02_AC4 …` ×6 there (including hints that don't fit the container).
- AC5: `ST02_AC5 …` ×2 in `web/scripts/viewer-generic.test.mjs`.
- AC6: `ST02_AC6 …` ×2 in `web/e2e/parts-viewer.spec.ts` (picture unchanged with reduced motion; changes without it).
- AC7: `ST02_AC7 …` ×4 in `viewer/parts-viewer.spec.ts` (no parts; load failed; drawing can't start; parts and no failure).
- AC9: `ST02_AC9 …` in `web/e2e/parts-viewer.spec.ts`: sideways touch drag turns the model; vertical swipe scrolls and doesn't turn it; rotating the phone keeps the drawing in proportion (all phone only); both pages load with no console errors at both sizes.

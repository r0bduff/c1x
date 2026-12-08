# ST-07: The model changes smoothly and stays centred

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-02, ST-06 |
| Design refs | [decisions.md](decisions.md) MV-D11, MV-D13; EP-Tote-Wall TW-D21 (stable part ids) |

## Intent
To let the viewer take a new set of parts and morph to it while re-centring on the new build, so the user always sees the whole model in the middle of the view when it changes, because the home showcase (ST-08) now and the configurator (0.4.0) later both change the model, and a rack that grows off-screen or jumps looks broken.

## Definition of done
This story is complete when giving the viewer a new result animates the change part by part and eases the camera to centre and fit the new build, on phone and desktop.

## Verified when
1. Swapping the default build for a 5 × 5 build: shared parts slide and stretch, new parts appear, the rack stays centred and fully in view.
2. Swapping back to a smaller build re-centres and zooms in again; nothing is left cut off or off-centre.
3. With reduced motion on, the model switches instantly and is centred.

## Requirements
1. **Update in place** (MV-D13): the viewer accepts a new part list without being rebuilt. Parts are matched by `id`. Kept parts move and resize to their new place and size; new parts enter with their `assemble` animation; removed parts fade out. About 0.8 s in all, eased.
2. **Re-centre** (MV-D11): on every change, the camera's target eases to the centre of the new `extent` (ST-06) and its distance eases to fit the new extent in the canvas with the same margin as the first load, over the same 0.8 s. The user's current rotation angle is kept.
3. A new update arriving mid-animation starts from where the model is now (no jump, no queue).
4. **Phone and desktop:** same behaviour at 375 × 812 and 1280 × 800; the model never leaves the canvas during the animation; drag-to-turn keeps working during and after.
5. Reduced motion: no animation; parts and camera jump to the end state, centred.
6. Not in this story: what triggers updates (ST-08 home, EP-Configurator form), selection, dimension lines.

## Assumptions
- ST-02 (viewer) and ST-06 (`extent` framing) are done.
- Part ids are stable across sizes (TW-D21).

## Acceptance criteria
1. **ST-07.AC1** Given the default fixture drawn, when a 5 × 5 result is given, then after the animation every part matches the new result's placement (within 0.001 in) and no old-only part remains.
2. **ST-07.AC2** Given any update, when the animation ends, then the camera target is the new extent's centre (within 0.01 in) and the whole extent is inside the canvas at 375 × 812 and 1280 × 800.
3. **ST-07.AC3** Given an update mid-animation, then no part or the camera jumps by more than its normal per-frame step.
4. **ST-07.AC4** Given reduced motion, when updated, then the end state is drawn in one frame, centred.
5. **ST-07.AC5** Browser tests (ST-05), both projects: after an update the model's screen bounds are centred in the canvas within 5 % of its size; on the phone project a sideways drag still turns it; no console errors. PR screenshots before and after, both sizes.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

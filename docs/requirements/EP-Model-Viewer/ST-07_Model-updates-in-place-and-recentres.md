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
**Built:** giving the viewer a new `parts` + `extent` now changes the drawn model in place instead of rebuilding it. Parts are matched by `id`: kept parts move and resize to their new place, new parts arrive with their own `assemble` style, removed parts fade out, and the camera centre, its fit and the orange floor line ease to the new extent, keeping the user's spin. About 0.8 s, same cubic ease as the arrival animation. A first build still arrives part by part over about 2 s, as in ST-02. With reduced motion, a change (and the first build) lands in one frame.

- `web/src/app/viewer/model-stage.ts` (new): `ModelStage` holds the part holders and does the matching, morphing, fading and the framing blend. It has no renderer, so unit tests step it frame by frame. Only `parts-scene.ts` imports it.
- `web/src/app/viewer/framing.ts`: `blend(from, to, k)` for the eased framing.
- `web/src/app/viewer/parts-scene.ts`: the part bookkeeping moved out to the stage; the floor line is now one geometry whose ends follow the eased framing; the camera follows `stage.framing` every frame.
- `web/src/app/viewer/parts-viewer.ts`: no new input (changing `parts` / `extent` already re-ran the scene's `setParts`); doc comment, and the test hook below.
- `web/e2e/helpers.ts`: `giveModel`, `modelBounds`. `web/e2e/model-update.spec.ts` (new). `web/e2e/screenshots.spec.ts`: a before/after screen.

**Decisions the story left open**
- **A hook for browser tests.** No page changes the model yet (ST-08 and the configurator will), so AC5's browser tests need some way to hand the drawn model a new build. `PartsViewer` listens for a `c1x:set-model` event on its canvas and calls the scene with the event's `parts` and `extent`. Nothing in the app sends it. If you'd rather not ship it, ST-08's showcase can replace it as the way tests change the model; say so and I'll move the tests to that.
- **Morph by the drawn shape, not the part's box.** A turned part's `min`/`size` box includes the waste cut off its ends, so the drawn shape is smaller than the box. Carrying the box over made a turned part pop by about 1.5 in when a second update arrived mid-animation (the AC3 unit test caught it). The stage now measures each part's drawn shape once (on a parentless clone, so no scene is needed) and morphs that.
- **Which parts are "kept".** A part whose old drawing hasn't started arriving yet (an update that came straight after the last) is treated as new and arrives again, so nothing is carried from an invisible state.
- **Fade.** A fading part gets its own transparent copies of its materials, so the shared materials every other part uses are never touched. Container pieces are shared per size; they are freed when nothing on stage uses them (a cycling test proves they don't pile up).
- **Mid-animation update:** every kept part and the framing start from where they are drawn now; parts already fading carry on fading. No queue.
- **Browser-test tolerance is 2 %, not the story's 5 %.** The real result is within 1 %; with 5 % a camera that never re-centred still passed on desktop (it misses by 4 to 6 % on the 5 × 5 swap). Checked by breaking the camera on purpose: both sizes now fail.

**Not done / known limits**
- `shortcut:` a turned part that changes size skews a little while it morphs (scale follows the world's axes); it ends exact. Seen only on one angled piece when going to 5 × 5. A cross-fade would remove it if it ever looks wrong.
- New parts arrive from outside the picture by their own style (drop, slide, grow), as in ST-02. "Never leaves the canvas" is therefore checked for the parts already there, and for new parts once they have landed.
- The floor-line label's text comes from the page's `extent` input, so the test hook (which skips the inputs) doesn't change it. Real updates through the inputs do.
- Not in this story, per its Requirement 6: what triggers updates, selection, dimension lines.
- The full browser suite is flaky on this machine when all 8 workers run at once (the canvas isn't ready within 5 s; different tests each run, also without the new spec). With 3 workers it passed (65 passed). CR-13 is the follow-up for faster model tests.

**Proof**
- AC1: `ST07_AC1 …` in `web/src/app/viewer/model-stage.spec.ts` (default → 5 × 5 ends where the result says, within 0.001 in; kept parts slide and stretch on the way; back to the smaller build fades the extras and leaves none; materials aren't shared into the fade; no piling up of pieces; empty clears).
- AC2: `ST07_AC2 …` in `model-stage.spec.ts` (camera centre within 0.01 in and fit end on the new extent, eased on the way; back to the smaller build; kept and landed parts stay inside a 375 × 812 and a 1280 × 800 canvas at 8 spins for the whole change, both directions). Browser: `ST07_AC5 a bigger build ends centred …` in `web/e2e/model-update.spec.ts`.
- AC3: `ST07_AC3 …` in `model-stage.spec.ts` (a second update starts from the drawn state with no jump; the frames after it move no further than one normal step).
- AC4: `ST07_AC4 …` in `model-stage.spec.ts` (every change drawn at once, centred, nothing left fading) and in `model-update.spec.ts` (two frames after the change the picture is the final one).
- AC5: `web/e2e/model-update.spec.ts`, both projects: centred within 2 % and not touching the edges after a change and after the way back; the change really changes the picture; reduced motion; phone: a sideways drag still turns the model after a change; console errors fail every test (`fixtures.ts`). Screenshots: `npx playwright test screenshots` writes `phone-tote-wall-change-before.png` / `-after.png` and the desktop pair to `test-results/shots/`.

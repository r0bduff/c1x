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
**Built.** The plan page turns each check that carries a `limit` into a viewer limit (`limits` in `plan.ts`: the engine's axis, value, label and valueText, plus `failed` when that check's status is `fail`) and hands it to the viewer's new `limits` input. The viewer's scene (`parts-scene.ts`) draws a faint plane (7%, orange, or red when any limit failed) at the back of the build and dashed edges (grey, or red when that limit's check failed): the height limit as the top edge, the width limit as the two side edges. Labels are HTML (`.limit` spans in `parts-viewer.ts`) showing the engine's `label` and `valueText` through `app-length`, moved onto their edges by the scene and kept inside the canvas. No limit means no box is built and no label shows.

**Decisions the story left open.**
- Box size: a limit sets its own axis; the other axis uses the build's extent, centred on the extent (width centred on the build, height from the floor).
- The edges draw over the model (no depth test), so a red edge crosses the rack; the faint plane stays behind it. Labels sit on their edges (height: top edge middle; width: right edge middle) and are not hidden when the rack is in front, since they have their own backing.
- Easing: a changed limit eases at the model's rate; a new limit appears at once; reduced motion jumps.
- Depth limits (`axis` z) are ignored (story non-goal).
- The 5th argument to `createPartsScene` holds the two limit label elements.

**Not done / not checked.** AC7 is Robert's check in UAT. The box's colours are proved in unit tests (what the viewer is given) and screenshots; the browser tests read the labels (WebGL pixels aren't asserted). No recorded answer has a width limit, so AC3 is proved with a made-up answer in `plan.spec.ts`.

**Tests.** ST08_AC1–AC5 in `web/src/app/pages/plan/plan.spec.ts` ("limit box"); ST08_AC6 (phone and desktop, red and grey, inside the frame, clear of the summary, no console errors) and AC4/AC5 (no label without a limit) in `web/e2e/limit-box.spec.ts`. "No tote-wall words in the page code" is the existing ST01_AC3 check in `scripts/viewer-generic.test.mjs`.

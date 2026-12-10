# ST-09: Height, width and depth lines on the tote wall page

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-04, ST-06, ST-07, EP-Plan-Engine CR-11 |
| Design refs | [decisions.md](decisions.md) MV-D11, MV-D14; brand tokens (orange dimension line) |

## Intent
To draw the build's overall height, width and depth as dimension lines on the model, each labelled along its line, so the user can see at a glance how much floor and wall the rack takes, because size is the first thing someone checks against their space.

## Definition of done
This story is complete when `/tote-wall` shows three labelled dimension lines (width, height, depth) on the model from the API's extent, readable on phone and desktop, in every view.

## Verified when
1. On `/tote-wall`, the default rack shows `91 1/2"` along the floor at the front, `84 1/2"` up one front corner and `31 1/2"` along the floor at the side.
2. Turning the model, the labels stay upright, readable and on their lines.
3. In Front view the width and height lines show; in Side view the depth and height lines show.

## Requirements
1. **Lines** (MV-D14), from `extent` (CR-11), in the orange dimension style already used for the floor line: **width** along the floor at the front edge (X), **height** up the front-right corner (Y), **depth** along the floor at the right side (Z). Each has end ticks and sits a small fixed gap outside the model so it never touches a part. The front of the model is defined by the side opposite the back bracing. 
2. **Labels** along each line, centred on it, using `extent`'s `widthText`, `heightText` and `depthText` (plus " in" if the text has no unit); always face the camera and stay upright. If the labels ever disappear behind the model, they are hidden. The labels do not show through every object, only when in view. 
3. Lines and labels follow ST-07's updates (they move with the extent).
4. Front view hides the depth line; Side view hides the width line; 3D shows all three.
5. On `/tote-wall` (`drag` mode) only. The home hero keeps its single floor line (MV-D14). The single floor line should be on the front of the model, opposite side of the back bracing. 
7. **Phones:** labels at least 12 px tall at 375 × 812 and never clipped by the canvas; tapping a label does nothing.
8. Not in this story: dimensions of single parts, metric.

## Assumptions
- ST-04, ST-06 and ST-07 are done; the fixture carries `extent`.

## Acceptance criteria
1. **ST-09.AC1** Given the default fixture on `/tote-wall`, then three lines are drawn spanning the extent's width, height and depth (within 0.01 in) with labels `91 1/2"`, `84 1/2"` and `31 1/2"`, exactly as the API texts them (drawn fractions come in EP-Configurator ST-07, 0.4.0).
2. **ST-09.AC2** Given Front view, then only width and height lines are visible; given Side view, only depth and height.
3. **ST-09.AC3** Given an update to the 5 × 5 fixture, then the width label reads the new extent's text after the animation.
4. **ST-09.AC4** Given the home hero, then only the floor width line is drawn.
5. **ST-09.AC5** Browser tests (ST-05): on both projects all three labels are inside the canvas and at least 12 px tall; no console errors. PR screenshots in 3D, Front and Side at both sizes.

## Questions
(none)

## Implementation notes

**Built.** `/tote-wall` draws three orange dimension lines just outside the finished build, each with end marks and a label centred on it. Width runs along the floor at the front, height up the front-right corner, depth along the floor at the right side. Labels use the API's `widthText`, `heightText` and `depthText` (plus " in" if the text ends in a digit, i.e. has no unit). The home hero draws only its width line, now at the front too.

**Where the code is** (all in `web/src/app/viewer/`):
- `framing.ts`: `Framing` now carries the extent's `min` and `max` corners instead of the old back-side floor `line`; new `dimensionLines()` and `DIMENSION_GAP` (8 in) work out the three lines. Pure maths, unit-tested.
- `parts-scene.ts`: draws the three lines, shows them by view (3D all; Front hides depth; Side hides width; hero width only), and places each label every frame.
- `parts-viewer.ts`: three label elements instead of one; text from the extent.

**Decisions the story left open.**
- *Which side is the front.* The viewer can't know plan parts (ADR 1), so it uses the engine's coordinate rule (Z points out of the wall, the back bracing is at low Z): front = the high-Z side. The old floor line was at low Z, which put it behind the rack. A wall-mounted build (no back brace) gets the same front.
- *Hidden behind the model.* Each frame a ray goes from the camera to the label's anchor on its line; if any visible part mesh is in the way, the label is hidden. This is on `/tote-wall` only: the home hero's width label always shows, as before (requirement 5; review fix). It also hides when its line isn't shown in the current view. The lines themselves hide through the normal depth test.
- *Kept inside the canvas.* Label positions are clamped so a label's whole box stays in the canvas.
- *Ticks.* Floor lines get a short post up from each end; the height line gets a diagonal mark across it. Both read from the front and from the side.
- *Preset-driven.* Front/Side hide a line by the button chosen, not by how far the model is turned afterwards.
- *Test hook.* The `c1x:set-model` event used by ST-07's tests now also hands the labels their extent, so AC3 can be proved in the browser before a page changes the model through inputs.
- *Browser test helper.* `modelBounds` now ignores orange-hued pixels: the new lines are orange and lie outside the rack, so counting them moved the measured centre by about 3 %. Tote lids are orange but inside the rack, so the bounds are unchanged.

**Not done.** Nothing from the story. Drawn fractions (ST-07, 0.4.0), part dimensions and metric are out of scope as written.

**Tests that prove each AC.**
- AC1: `framing.spec.ts` `ST09_AC1` (lines span the extent within 0.01 in, sit at the front/right, gap fixed); `parts-viewer.spec.ts` `ST09_AC1` (labels read `91 1/2"`, `84 1/2"`, `31 1/2"`); `e2e/dimension-lines.spec.ts` `ST09_AC1` (in the browser, and a label behind the model is hidden then returns).
- AC2: `e2e/dimension-lines.spec.ts` `ST09_AC2`.
- AC3: `framing.spec.ts` `ST09_AC3` (lines follow the 5 × 5 extent); `e2e/dimension-lines.spec.ts` `ST09_AC3` (label reads `114"`).
- AC4: `e2e/dimension-lines.spec.ts` `ST09_AC4`.
- AC5: `e2e/dimension-lines.spec.ts` `ST09_AC5` (3D, Front, Side at both sizes: inside the canvas, at least 12 px tall; the fixture fails any console error). Screenshots: `e2e/screenshots.spec.ts`, "tote-wall dimensions".

**Also changed:** `ST06` and `ST07` unit tests that read the old `line` now read `min`/`max` or the new lines.

# CR-36: One turn about any of a part's three axes

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, CR-A in-plane turn) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | 0.6.0 dev review (2026-12-16, A: "the engine can't tilt the lid"); concept model `cold-frame.js` (lids modelled flat, then turned down to the slope); `Plans.Core/Results/InPlaneRotation.cs`, `Part.Size`, `FinishedOutline`, `PlanResultChecker.CheckFloor`; viewer `part-shapes.ts`, `build-watch.ts`, `drawing/drawing-layout.ts` |

## Intent
To let a plan tilt a part about its length or width axis, not only spin it flat in its own face, so the cold frame's lids can lie at the slope of the box, because today a part can only turn about its thickness axis and a sloped lid can't be described at all.

## What changes
- **CR-A** gave a part an optional turn within its face plane (`InPlaneRotation`, about the thickness axis, as a slope run and rise). The turn gains **`About`**: `Thickness` (today's turn and the default), `Length` or `Width`. Still one turn per part, still a slope, still placement only.

## Already built, kept as is
`InPlaneRotation`'s run and rise (decimal, no sine or cosine), `Min` as the turned part's bounding box minimum, the blank's centre at `Min + Size / 2`, and numbering (a turn is placement, not identity: PE-D7). Every existing part turns about its thickness axis, so the tote wall's braces and every golden case are unchanged.

## Definition of done
This change is complete when a part can carry one turn about any of its three axes, its size, outline and floor check follow it, the configure response carries the axis, and the viewer and drawings draw it in the right place.

## Verified when
1. A 3/4 × 3 1/2 × 48 in board turned about its length axis at 3 in 4 reports a size of 48 × 2.7 × 3.25 in (PE-GC-62) and draws at that slope in the model.
2. A 1 1/2 × 1 1/2 × 30 in stile turned about its width axis at 3 in 4 reports 1.5 × 19.2 × 24.9 in (PE-GC-63).
3. The tote wall's response is unchanged apart from `about: "thickness"` on its braces' turns, and every golden case passes.

## Requirements
1. **The turn.** `InPlaneRotation` becomes a turn with `About` (enum `Thickness`, `Length`, `Width`; default `Thickness`), `Run` and `Rise` as today. **About thickness, nothing changes** (Robert, 2026-12-21): the turn keeps today's direction, from the first face axis toward the second in X, Y, Z order (`FaceAxes.U` toward `FaceAxes.V`), whichever of them the part's length lies along. The two new turns follow the part's own axes: about length, the width edge rises toward the thickness axis; about width, the thickness edge rises toward the length axis. A negative rise turns the other way. The record may be renamed `Turn` if the build agent keeps `InPlaneRotation` as an alias for the tote wall; either way the API name is `rotation`.
2. **Size.** `Part.Size` turns the two dimensions on the plane the turn is in and leaves the axis it turns about alone. With a, b the dimensions on those two axes, c = Run / h, s = |Rise| / h: extent along the first = a·c + b·s, along the second = a·s + b·c. About thickness this is today's formula.
3. **Outline and floor.** `FinishedOutline.TurnedPoints` covers the plane of the turn. For a turn about length or width, the outline is the blank's cross-section in that plane (no cut changes it: CR-29's clips stay in the face plane), so the floor check takes the lowest of its four corners. For a turn about thickness it stays as today, clipped corners and all. A turned part may dip below Y = 0 by at most the existing tolerance (1e-20 in).
4. **Checker.** A turn about length or width on a part with cuts other than clips fails the check (a hole or slot in a tilted part waits for a plan that needs it). Container hints still require an upright, unturned container.
5. **API.** `rotation` on a part gains `about` (`thickness`, `length`, `width`); missing means `thickness`. The OpenAPI document and the generated client follow. The build may also re-record the tote wall responses in `web/src/testing/fixtures/` in this card, so the exact-match tests stay in place (as ST-06 of EP-Builds-and-Guide, Robert, 2026-12-21); only `about` may differ.
6. **Viewer.** `part-shapes.ts` turns the mesh about the world axis that the part's own length, width or thickness lies along (from its orientation), keeping the sign rule of Req 1, so the model matches the engine's size. `build-watch.ts` undoes any of the three turns when it lays a part flat. `drawing/drawing-layout.ts` draws a part turned about length or width by its turned bounding box and shows its slope as a note, as the build page's drawings are 2D.
7. **Golden cases.**
   - PE-GC-62: a 3/4 × 3 1/2 × 48 in board, length along X, width along Z, thickness along Y, turned about its length axis with run 4, rise 3: size 48 × 2.7 × 3.25 in.
   - PE-GC-63: a 1 1/2 × 1 1/2 × 30 in stile, length along Z, width along X, thickness along Y, turned about its width axis with run 4, rise 3: size 1.5 × 19.2 × 24.9 in.
   - PE-GC-64: PE-GC-63's stile with `Min.Y` = 0 passes the floor check; with `Min.Y` = −0.01 it fails naming the part.
8. Not in this change: more than one turn on a part, free rotation by angle, turns about world axes, and any plan's own parts (the cold frame's lids are its own story).

## Assumptions
- A slope is enough for every tilt a 1.0 plan needs: the cold frame's lids sit at the box's slope, given as run and rise or derived from its angle input by the plan.

## Acceptance criteria
1. **CR-36.AC1** Given PE-GC-62 and PE-GC-63, when their parts are built, then `Size` equals the golden case to 1e-20 in.
2. **CR-36.AC2** Given PE-GC-64, then the floor check passes at `Min.Y` 0 and fails at −0.01 naming the part.
3. **CR-36.AC3** Given a part turned about its width axis with a hole, then the result check fails naming the part; with a clip it passes.
4. **CR-36.AC4** Given the tote wall, then its configure response is unchanged apart from `about: "thickness"` on each turn, and every golden case passes.
5. **CR-36.AC5** Given the committed OpenAPI document, then `rotation.about` is described and the generated client compiles.
6. **CR-36.AC6** Given a recorded response with PE-GC-62's board, when the viewer draws it, then the mesh's world bounding box equals the part's `min` and `size` to 1e-6 in, and Watch it build lays it flat along X.

## Questions
(none)

## Implementation notes
Retained `InPlaneRotation` and reused `PartDimension` for `About`. The engine maps the ordered turn plane through the part's orientation. The floor check uses the clipped face for thickness turns and the blank cross-section for length and width turns. The checker restricts those tilts to clips and requires containers with hints to stand upright without a turn.

The configure response sends the selected axis. The generated client accepts older responses with no `about` field, which the viewer reads as a thickness turn. The mesh and Watch it build share the same rotation. Flat drawings show each tilt's bounding rectangle and list its signed rise and run below the drawing.

| Acceptance criterion | Proof |
|---|---|
| CR-36.AC1 | `CR36_AC1_TurnedSizeMatchesTheGoldenCase` loads PE-GC-62 and PE-GC-63 by ID. |
| CR-36.AC2 | `CR36_AC2_FloorCheckMatchesTheGoldenCase` loads PE-GC-64 and checks the named floor failure. |
| CR-36.AC3 | `CR36_AC3_AWidthTurnAllowsClipsAndRejectsHolesAndSlots` exercises the checker. |
| CR-36.AC4 | `CR36_AC4_CR31_AC4_ST02_Req7_TheDefaultBuildMatchesTheRecording`, the other exact-match fixture tests and the golden-case suite. The tote wall fixture diff only adds `about: "thickness"` to its turns. |
| CR-36.AC5 | `CR36_AC5_OpenApiDescribesTheOptionalTurnAxis`, client generation and the web build. |
| CR-36.AC6 | `CR36_AC6_RecordTheGoldenTurnsForTheViewer` records the two golden parts through the configure endpoint. `part-shapes.spec.ts` checks world bounds to 1e-6 in, signed direction and the flat pose. `turned-parts.spec.ts` checks the model, Watch it build, drawing and slope notes at 375 × 812 and 1280 × 800. |

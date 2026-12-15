# CR-29: Angled cuts: bevels along and across a board

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, CR-A clipped corners) |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | Release plan items 28 and 60 (merged here, MAP-to-1.0 "Angled cuts"); concept models `power-wall.js` (45 degree French cleat), `cold-frame.js`, `firewood-rack.js`; plan writing guide §3 (cut list notes) |

## Intent
To let a plan cut a board with the saw blade tilted, along its edge or across its end, so the power tool wall's 45 degree French cleat and the 0.9 garden plans' angled cuts all use one cut type, because today the engine can only cut square through the thickness and every angled plan would otherwise need its own workaround.

## What changes
- **ST-03** gave cuts three kinds: `Hole`, `Slot` and `Clip`. A fourth kind, **`Bevel`**, removes a wedge through the thickness along one whole edge of the face: the blade tilted, not turned.
- Square-blade angles stay as they are: an angled end or a taper is a `Clip` (CR-A), and the 0.9 plans use it for raked sides and plumb cuts.

## Already built, kept as is
`Cut`, `Hole`, `Slot`, `Clip`, the face frame (u, v) on the blank before any turn, and the cut checks in `PlanResultChecker`. `Bevel` is added beside them in `src/Plans.Core/Results/Cut.cs`; it doesn't change how the other kinds are placed or checked.

## Definition of done
This change is complete when a plan can put a bevel on any edge of a part at an angle from 1 to 60 degrees, the configure response and cut list carry it, and the checker refuses one that can't be cut.

## Verified when
1. A test plan with a 3/4 plywood strip beveled 45 degrees along one long edge returns that bevel in its configure response and the note "Rip one edge at 45°" in its cut list row.
2. A 2x4 with a 30 degree bevel across one end lists "Bevel one end at 30°".
3. A bevel of 0 or 61 degrees, or one that would leave less than 1/8 in of the face, fails the result check with a message naming the part.

## Requirements
1. **The cut.** `Bevel(Edge, Angle, LongFace)`: `Edge` is the face edge it runs along (`UMin`, `UMax`, `VMin`, `VMax`, the same edges as `Slot`); `Angle` is degrees from square, 1 to 60, a whole or half degree; `LongFace` says which face keeps the long point (`Front` = the face the (u, v) frame is on, `Back` = the other). A bevel always runs the whole length of its edge.
2. **Two bevels per part at most,** on different edges. A bevel and a clip may share a corner; the checker allows it when the clip's line stays inside the face left after the bevel.
3. **Checks.** The result checker refuses a bevel whose angle is out of range, two bevels on one edge, or a bevel that leaves less than 1/8 in of face across the part (thickness × tan(angle) must stay under the width across that edge minus 1/8 in).
4. **Cut list note.** The cut list row gets a plain note from the cut, never typed by the plan: "Rip one edge at 45°" for a bevel along the part's length, "Bevel one end at 30°" across it, "both edges" or "both ends" when two match. The blank's length, width and thickness stay the blank's (the cut list lists the board you start from).
5. **Part numbers.** Two parts that are the same blank with the same bevels are the same part number. A part with its bevel's long point on the other face is a mirror of it; it shares the part number when the plan says the builder can flip it over (`Mirrored: true` on the part), otherwise it gets its own (the power tool wall's two cleats are one part flipped, so they share a letter).
6. **API.** Cuts in the configure response gain kind `bevel` with `edge`, `angle` and `longFace`. The OpenAPI document and the generated client follow.
7. **Golden case.** PE-GC-58: the test plan's 3/4 in × 3 1/2 in × 48 in strip with a 45 degree bevel along `VMax`, long point on the front: cut list note "Rip one edge at 45°", blank unchanged.
8. Not in this change: drawing the bevel (EP-Model-Viewer CR-18), compound cuts (a bevel and a miter in one pass), curved cuts (0.9) and recessed cuts such as dados and half laps (one 0.8 change, MAP-to-1.0).

## Assumptions
- A blank is still a rectangle; a bevel only removes material from it.
- The cut list and Cut Optimizer place parts by their blank, so the board layout (EP-Cut-Optimizer ST-01) needs no change.

## Acceptance criteria
1. **CR-29.AC1** Given the test plan's strip with a 45 degree bevel along `VMax`, when configured, then its cut is `{ kind: bevel, edge: VMax, angle: 45, longFace: Front }` and its cut list note is "Rip one edge at 45°" (PE-GC-58).
2. **CR-29.AC2** Given a 2x4 with a 30 degree bevel along `UMin` (across an end), then the note is "Bevel one end at 30°".
3. **CR-29.AC3** Given angles 0, 60.5 and 61, then 0 and 61 fail the check naming the part and 60.5 passes.
4. **CR-29.AC4** Given a 1/2 in thick part 5/8 in wide with a 45 degree bevel across that width, then the check fails because less than 1/8 in of face is left.
5. **CR-29.AC5** Given two strips with the same bevel, one with its long point on the back and `Mirrored: true`, then both get one part number; without `Mirrored`, two.
6. **CR-29.AC6** Given the tote wall, then its configure response and golden cases are unchanged.
7. **CR-29.AC7** Given the committed OpenAPI document, then it describes the `bevel` cut and the generated client compiles.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

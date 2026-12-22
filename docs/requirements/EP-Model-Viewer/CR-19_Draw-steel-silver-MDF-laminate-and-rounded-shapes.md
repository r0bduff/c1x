# CR-19: Draw steel, silver, MDF, laminate and rounded shapes

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-02, CR-18) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine/CR-38 (the new looks, `radius`, `profile` and its recorded test response) |
| Design refs | Robert's approved workbench draft (EP-File-Cabinet-Workbench `reference/`, and its scene `c1x-scene.js`: rounded boxes, profiles, MDF); MV-D9 (look by appearance); PE-D8; design system §9.3 Model viewer |

## Intent
To draw the new looks and shapes the engine sends, so file cabinets read as grey steel, the saw as silver with black grips, the counter as a dark laminate top on MDF, and rounded or outlined parts keep their shape, because Robert's approved workbench draft looks like that and the UAT build doesn't.

## What changes
- **ST-02 / CR-18** drew every part as a box or a cylinder in one of the CR-18 colours, and drew `metal` only on hardware (a reference part asking for it fell back to wood). The viewer now draws four new looks, `metal` on reference parts, rounded boxes and profile shapes.

## Already built, kept as is
`part-shapes.ts` (boxes, slots, holes, clips, bevels, cylinders, outlines), `container-shape.ts`, the colour table, framing, Watch it build, the exploded view and moving parts. Parts with none of the new values draw exactly as today.

## Definition of done
This change is complete when every new look and shape in the recorded test plan draws correctly with its outline, at phone and desktop size, and every other plan draws as before.

## Verified when
1. In the recorded test plan, the steel cabinet is mid grey, its pulls are bright silver, the grip is near black, the counter top is dark laminate over brown MDF.
2. The rounded saw base shows soft edges, and the profile fence and the D-shaped handle with its hole show their outlines.
3. The tote wall's screenshots match today's.

## Requirements
1. **Colours.** New rows in the colour table in `part-shapes.ts`, each with its source in a comment, as the existing rows have (values from the approved draft, `c1x-scene.js` and `file-cabinet-workbench.draft.js`):
   | Look | Colour | Finish |
   |---|---|---|
   | `mdf` | #B39672 | flat, like the other wood looks |
   | `laminate` | #2B2D31 | roughness 0.35 |
   | `metal` on a reference part | the existing metal row (#8A8C90) | as hardware |
   | `bright-metal` | #C3C6CA | metalness 0.55, roughness 0.4 |
   | `reference-dark` | #232325 (`--blade`) | roughness 0.6 |
2. **Metal on reference parts.** A reference part with `metal` draws in metal; the fallback to wood stays only for cut and context parts.
3. **Rounded.** A `rounded` part draws as its box with all edges rounded by `radius` (three.js `RoundedBoxGeometry` from `three/addons`, 3 segments), clamped to just under half its smallest size. Its outline is the box's twelve edges, drawn inset by the radius, so it doesn't show a wire on every facet.
4. **Profile.** A `profile` part draws as its outline in `profile.plane`, with its holes cut through, extruded across the part's box on the third axis (a three.js `Shape` with `holes` and `ExtrudeGeometry`, no bevel). Its outline is the outline and holes at both faces plus the edges where the sides meet at more than 30 degrees (`EdgesGeometry` with a 30 degree threshold).
5. **Everything else still works** for parts of the new looks and shapes: tap and hover highlight, "new this step" orange in Watch it build and the step player, the exploded view, moving parts (a profile or rounded part on a slide moves with it) and the morph when the size changes.
6. **2D drawings.** `drawing-layout.ts` draws a cut part with `mdf` or `laminate` with the `sheet` paint (both are sheet goods), not lumber.
7. **Performance.** Rounded and profile geometries are built once per distinct size and outline and reused (like cylinders, CR-18 Req 8). The default workbench (EP-File-Cabinet-Workbench CR-03, about 200 parts) still draws within 3 s on a mid-range phone (README, Phones first).
8. **Generic.** Nothing names a plan or a part id.
9. **Tests.** Unit tests: each new look's colour; a rounded part's bounding box equals its blank; a profile part's bounding box and that its hole is open; an `mdf` cut part in the drawing gets the sheet paint. Playwright screenshots of the recorded test plan at 375 × 812 with touch and 1280 × 800; the tote wall's screenshot tests pass unchanged.
10. Not in this change: see-through reference parts (the draft's smoky lower blade guard draws as `reference-dark`), textures, the workbench's own parts (EP-File-Cabinet-Workbench CR-03).

## Assumptions
- EP-Plan-Engine CR-38 is merged with its recorded test response and the regenerated client.

## Acceptance criteria
1. **CR-19.AC1** Given the recorded test plan, then the parts with `mdf`, `laminate`, `bright-metal` and `reference-dark` use materials of exactly Req 1's colours, and a reference part with `metal` uses the metal material.
2. **CR-19.AC2** Given a rounded reference part 20 × 4 × 17 with radius 0.5, then its mesh's bounding box is 20 × 4 × 17 at the part's min, within 0.01 in, and a vertex at a box corner is absent (the corner is rounded).
3. **CR-19.AC3** Given a profile part in plane `zy` with one hole, then its mesh's bounding box equals the part's box within 0.01 in, and a ray through the hole's centre across the extrusion hits nothing.
4. **CR-19.AC4** Given a profile or rounded part in the step that is playing, then it draws in the "new this step" orange, like a box would.
5. **CR-19.AC5** Given a cut part with `mdf` or `laminate`, then the build page's drawing fills it with the sheet paint.
6. **CR-19.AC6** Given 375 × 812 with touch and 1280 × 800, then the recorded test plan's screenshots are committed and the draw finishes within the existing time limit.
7. **CR-19.AC7** Given the tote wall's recorded response, then its browser screenshots match the committed ones.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

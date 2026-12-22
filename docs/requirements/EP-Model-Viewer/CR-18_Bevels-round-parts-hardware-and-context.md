# CR-18: Bevels, round parts, hardware, glazing and context

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-02, CR-12) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine/CR-29 (bevel cut), EP-Plan-Engine/CR-30 (hardware, cylinders, context parts, the `Clear` look, optional step) |
| Design refs | Release plan items 28 and 30; concept scene and textures (`concept-models/src/lib/c1x-scene.js`, `c1x-textures.js`); `docs/design/brand/BRAND.md` "Drawings and the 3D viewer"; design system, Model viewer; PE-D8 (no per-plan colours); 0.6.0 dev review (2026-12-16: glazing drawn clear, parts with no step) |

## Intent
To draw beveled boards, round things, metal hardware and the wall behind a build the way they look, so the power tool wall's cleats show their 45 degree edge, its drills read as drills, the cold frame's hinges read as metal and its polycarbonate roof panels read as clear, because the 0.6 plans are paid and the first look has to make people say "woah".

## What changes
- **ST-02** drew each part as a box with its slots, holes and clipped corners. It now also draws **bevels** (the wedge taken off an edge), **cylinders**, the **metal** look for hardware, the see-through **clear** look for glazing and the faint **wall** look for context parts.
- **CR-12**'s tote look is unchanged; reference objects that aren't containers keep the reference body and accent looks.

## Already built, kept as is
`part-shapes.ts` (boxes, slots, holes, clips, part outlines), `container-shape.ts`, the brand colours table, framing and outlines. New shapes are added to the same functions; parts with none of the new fields draw byte for byte as today.

## Definition of done
This change is complete when any part with a bevel, a cylinder shape, the metal look or the context role draws correctly with its outline, at phone and desktop size, and every plan without them draws as before.

## Verified when
1. A recorded test plan's 45 degree cleat shows its sloped edge from the side, with the long point on the face the response says.
2. Its drill grip and lag heads are round, its hinge is grey metal, its glazing panel shows the parts behind it, and its studs and wall are a faint outline behind the build that never hides a part.
3. The tote wall's screenshots match today's.

## Requirements
1. **Bevel.** The part's blank with a wedge removed through the thickness along the cut's edge at its slope (`rise` over `run`, EP-Plan-Engine CR-29), long point on the given face, so any angle from 1/2 to 45 degrees draws; outline edges follow the slope. Works with clips and slots on the same part.
2. **Cylinder.** A round solid inside the blank along its length, diameter the smaller of width and thickness, 24 segments, with its outline at both ends and its two silhouette lines.
3. **Metal.** A light grey with a little shine (a new colour row matched to a brand token, as the table in `part-shapes.ts` does for wood), for hardware only.
4. **Clear.** A `clear` part draws as a pale see-through panel (about 30% opacity, a faint tint from the brand table, no shadow cast) with its outline at full strength and fine lines along its length every 2.6 in on the top face for the ribs of a corrugated roof panel, so the frame below reads through it. It is still tapped, framed and shown in steps like any cut part.
5. **Context.** Drawn first, at 15% opacity with a thin graphite outline, never casting or catching shadows, never picked by a tap, never framed (EP-Plan-Engine CR-30 leaves context out of the overall size).
6. **Parts with no step.** `step` may be missing (EP-Plan-Engine CR-30 Req 4). Every reader of it (Watch it build, the step highlight, the build page's step lists) treats a missing step as always shown and never animated, so hardware with no step and context parts sit in place from the start. Hardware with a step appears with that step like a cut part.
7. **Generic.** Nothing names a plan or part id.
8. **Phone performance.** The default power tool wall (its parts as recorded) still draws within 3 s on a mid-range phone (README, Phones first); cylinders share one geometry per size.
9. **Tests.** Unit tests measure a beveled box's vertices, a cylinder's radius and axis, a clear part's opacity, context parts' opacity and draw order, and that a part with no step is shown before step 1. Playwright screenshots at 375 × 812 and 1280 × 800 for the recorded test plan; the tote wall's existing screenshot tests pass unchanged.
10. Not in this change: tilted parts (EP-Plan-Engine CR-36 draws its own turn), rounded corners, textures beyond today's wood grain, labels on reference objects, curved cut parts.

## Assumptions
- EP-Plan-Engine CR-29 and CR-30 are merged and a recorded response holding every new kind is committed with this change.

## Acceptance criteria
1. **CR-18.AC1** Given a 3/4 in strip with a 45 degree bevel along `VMax`, long point on the front, then the drawn mesh's top face is 3/4 in narrower on the back than on the front, within 0.01 in.
2. **CR-18.AC2** Given a cylinder hardware part 0.75 × 0.75 × 0.3 along z, then it draws round with radius 0.375 about a z axis through the blank's centre.
3. **CR-18.AC3** Given a hardware part, then it draws in the metal colour; given a cut part, never.
4. **CR-18.AC4** Given context studs, then they draw at 15% opacity before every other part, a tap on them selects nothing, and framing ignores them.
5. **CR-18.AC5** Given the tote wall's recorded response, then its browser screenshots match the committed ones.
6. **CR-18.AC6** Given 375 × 812 with touch and 1280 × 800, then the test plan's screenshots are committed and the draw finishes within the existing time limit.
7. **CR-18.AC7** Given a clear panel over a frame, then the panel draws at about 30% opacity with full-strength outlines, and the frame behind it is visible in the screenshot.
8. **CR-18.AC8** Given a hardware part and a context part with no step, when Watch it build starts, then both are shown before step 1 and neither animates.

## Questions
(none)

## Implementation notes
**What was built**

- The viewer trims the clip and slot profile against the sloped bevel faces and follows the finished edges with graphite lines. Round parts follow the API's length axis. Each scene reuses the 24-sided cylinder mesh for equal diameters and lengths and places the silhouette lines for the current view.
- Hardware uses the brand's border grey with a slight metallic finish. Glazing uses paper tint at 30% opacity, graphite edges at full strength and ribs at 2.6 in intervals. Context uses the hairline token at 15% opacity with faint graphite edges, draws before the rest of the build and is excluded from picking and framing.
- The viewer and the build guide treat null and omitted steps alike. Those parts are in place before the first step and stay out of the arrival animation and step highlights. Hardware with a step joins that step.

**Decisions made during the build**

- Front is the positive side of the thickness axis before the part's turn. The bevel uses the slope from the response. The new geometry path uses `polyclip-ts` to intersect the finished profile with each face of the bevel.
- The recorded configure response combines the engine's context test plan with the PE-GC-58 bevel loaded by ID. The same response has a short assembly with the roof in step 2. The original release had screenshot capture tests but no tracked pixel baselines. The tote wall snapshots were captured from the release code before the viewer changes.
- The sent-back browser checks differed on text and on thin edges after the browser scaled the phone image. The pixel checks keep the settled WebGL frame readable in the test browser and capture it directly. They keep the 0.1% pixel tolerance, while the page captures still show the complete interface. The tote wall baselines were recaptured from release commit `5740940` and then compared against the story build.

**Proof**

- **AC1** `CR18_AC1` measures the 45-degree strip and checks its outline. It also checks a half-degree back bevel over a slot and a clipped corner.
- **AC2** `CR18_AC2` measures the lag's radius, axis and centre and checks the segment count and shared geometry.
- **AC3** `CR18_AC3` checks hardware, cut and reference materials.
- **AC4** `CR18_AC4` checks opacity, draw order, picking and framing with a stud in the ray's path.
- **AC5** `CR18_AC5` compares the recorded tote wall with the release snapshots at both sizes.
- **AC6** `CR18_AC6` checks the three-second limit at both sizes. The 3D and side snapshots are under `web/e2e/bevels-and-hardware.spec.ts-snapshots/`.
- **AC7** `CR18_AC7` checks glazing opacity, outlines and rib spacing. The 3D snapshots show the frame beneath the roof.
- **AC8** `CR18_AC8` checks that fixed parts stay at home through playback and out of the Uses list. The browser test also opens the guide and advances the step player.

**Verification limits**

The three-second check uses the recorded test plan in Chromium. This branch has no recorded default power tool wall, and a physical mid-range phone was unavailable.

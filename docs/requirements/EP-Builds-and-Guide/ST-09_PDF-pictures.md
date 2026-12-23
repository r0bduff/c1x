# ST-09: Pictures in the PDF

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story (→ ST-08) |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | ST-08, ST-06 (views); EP-Plan-Engine CR-29, CR-30, CR-31, CR-36 (bevels, roles and looks, moving parts, turned parts) and CR-40 (step layouts), all built in 0.6.0 |
| Design refs | `Build.dc.html` (a still per step); release plan item 35 |

## Intent
To draw a picture of the build on the PDF's cover and one per step, made on the server from the parts, so a printed plan shows what each step adds the way the build page does, because step text alone is hard to follow and the server can't run the browser's 3D viewer.

## What changes
- **ST-08**'s PDF gains a cover picture and a picture beside each step.

## Already built, kept as is
The PDF endpoint and its pages (ST-08), parts, steps, views and offsets. No browser, no headless renderer.

## Definition of done
This change is complete when every released plan's PDF has a cover picture of the whole build and a picture beside every step showing the parts built so far, with that step's parts picked out (or, for a step with a layout, only its pieces laid out), all drawn as vector line art.

## Verified when
1. TW-GC-01's PDF cover shows the whole rack; step 1's picture shows only its own parts in orange.
2. Each step's picture adds the parts of that step to the ones before.
3. The cold frame's default PDF shows its lids sloped and closed, and the power tool wall's shows its tilted charger shelf.
4. In the power tool wall's PDF, the pictures of steps 3 to 5 show the pieces laid flat, as the step player shows them.

## Requirements
1. **Drawing.** Each part is drawn as its box (or cylinder as a box, CR-30) projected parallel along the view (the step's `view`, else the plan's `defaultView`, ST-06), with Y up. A turned part (CR-36, `InPlaneRotation`) is drawn from its turned outline, not its bounding box. Moving parts are drawn closed, as generated (CR-31). Visible faces are filled white with a dark grey outline and drawn far to near, so nearer faces hide farther ones. Angled ends (`Clip`, `Bevel`) are drawn on the face they cut; holes and slots are left out. A `Clear` panel (CR-30) is drawn as its outline with no fill, so the parts behind it show.
2. **Step picture.** Parts from earlier steps in grey outline; parts this step adds in orange outline (the brand orange); parts it works on in orange dashed outline; later parts not drawn. Context parts (CR-30: wall, studs) in light grey; reference parts (totes, tools, cabinets) drawn like any part; hardware parts (screw heads, hinges) are left out, since the step text names them.
3. **Step with a layout** (EP-Plan-Engine CR-40). The picture draws only the layout's parts, none of the build, from the step's view, as the step player does (CR-16). They are drawn in dark grey outline, not the light grey of other context parts. The next step without a layout draws the build as Req 2 says.
4. **Cover picture.** Every part, assembled, at the default view, grey outline.
5. **Size.** Pictures fit a 2.5 × 2.5 in box beside the step text (the cover picture 6 × 5 in), scaled to fit with the same scale for every step of one PDF that draws the build; a layout picture has its own scale, so it fills the box.
6. **Vector.** Pictures are vector paths in the PDF, not images, so they print sharp and keep the file small: every released plan's default PDF stays under 2 MB, which ST-12 also needs to email it.
7. Not in this change: shading, perspective, dimension lines on pictures, exploded pictures.

## Assumptions
- Painter's ordering by face depth is good enough for boxy furniture; a few overlapping faces on odd parts are acceptable in v1.

## Acceptance criteria
1. **ST-09.AC1** Given TW-GC-01, then the PDF has one picture per step and one on the cover, all vector.
2. **ST-09.AC2** Given step 1 of TW-GC-01, then its picture draws only that step's parts, in orange.
3. **ST-09.AC3** Given a later step, then earlier parts are grey and this step's are orange.
4. **ST-09.AC4** Given a test plan with a step view of (1, 0, 0), then that step's picture is a side view.
5. **ST-09.AC5** Given the default build of each released plan, then its PDF is under 2 MB.
6. **ST-09.AC6** Given a test plan with a part turned 15 degrees about its length (CR-36), a `Clear` panel and a hardware part, then the turned part is drawn from its turned outline, the panel has no fill, and the hardware part isn't drawn.
7. **ST-09.AC7** Given a test plan whose step 2 has a two-part layout, then step 2's picture draws those two parts and none of the build, and step 3's picture draws the build so far.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

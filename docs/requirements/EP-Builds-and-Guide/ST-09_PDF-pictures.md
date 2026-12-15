# ST-09: Pictures in the PDF

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story (→ ST-08) |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | ST-08, ST-06 (views) |
| Design refs | `Build.dc.html` (a still per step); release plan item 35 |

## Intent
To draw a picture of the build on the PDF's cover and one per step, made on the server from the parts, so a printed plan shows what each step adds the way the build page does, because step text alone is hard to follow and the server can't run the browser's 3D viewer.

## What changes
- **ST-08**'s PDF gains a cover picture and a picture beside each step.

## Already built, kept as is
The PDF endpoint and its pages (ST-08), parts, steps, views and offsets. No browser, no headless renderer.

## Definition of done
This change is complete when the tote wall PDF has a cover picture of the whole build and a picture beside every step showing the parts built so far, with that step's parts picked out, all drawn as vector line art.

## Verified when
1. TW-GC-01's PDF cover shows the whole rack; step 1's picture shows only its own parts in orange.
2. Each step's picture adds the parts of that step to the ones before.

## Requirements
1. **Drawing.** Each part is drawn as its box (or cylinder as a box, CR-30) projected parallel along the view (the step's `view`, else the plan's `defaultView`, ST-06), with Y up. Visible faces are filled white with a dark grey outline and drawn far to near, so nearer faces hide farther ones. Angled ends (`Clip`) are drawn on the face they cut; holes and slots are left out.
2. **Step picture.** Parts from earlier steps in grey outline; parts this step adds in orange outline (the brand orange); parts it works on in orange dashed outline; later parts not drawn. Context parts (CR-30) in light grey; reference parts (totes, drills) drawn like any part.
3. **Cover picture.** Every part, assembled, at the default view, grey outline.
4. **Size.** Pictures fit a 2.5 × 2.5 in box beside the step text (the cover picture 6 × 5 in), scaled to fit with the same scale for every step of one PDF.
5. **Vector.** Pictures are vector paths in the PDF, not images, so they print sharp and keep the file small: the default tote wall PDF stays under 2 MB.
6. Not in this change: shading, perspective, dimension lines on pictures, exploded pictures.

## Assumptions
- Painter's ordering by face depth is good enough for boxy furniture; a few overlapping faces on odd parts are acceptable in v1.

## Acceptance criteria
1. **ST-09.AC1** Given TW-GC-01, then the PDF has one picture per step and one on the cover, all vector.
2. **ST-09.AC2** Given step 1 of TW-GC-01, then its picture draws only that step's parts, in orange.
3. **ST-09.AC3** Given a later step, then earlier parts are grey and this step's are orange.
4. **ST-09.AC4** Given a test plan with a step view of (1, 0, 0), then that step's picture is a side view.
5. **ST-09.AC5** Given TW-GC-01, then the PDF is under 2 MB.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

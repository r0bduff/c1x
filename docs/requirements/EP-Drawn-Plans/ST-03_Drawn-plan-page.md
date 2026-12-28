# ST-03: The drawn plan page

| Field | Value |
|---|---|
| Epic | EP-Drawn-Plans |
| Type | Story (a second plan page beside EP-Plan-Page's) |
| Agent | Front end |
| Size | L |
| Release | 0.7.0 |
| Status | Built first, written after (#565; the fixes in #566, #567, #569); tracked on the board |
| Depends on | ST-01, ST-02 (Watch it build plays its scene), EP-Ink-Look ST-01 |
| Design refs | SS-D28; the redesign mockup's tote wall plan board |

## Intent
To give a plan whose steps describe their pictures a plan page drawn entirely from the engine's answer, so a builder can size it and see the model, its dimensions and how it goes together at any size.

## Definition of done
This story is complete when the tote wall at version 2 opens on the new plan page, every part of the page follows a change of size, and nothing on it is wider than the screen.

## Verified when
1. On UAT, the tote wall's plan page shows the model with its measurements, the exploded view, Watch it build, the size card, dimensions, how it goes together, the shopping list in Lumber and Hardware, and what to do next.
2. Changing a size updates the model, the address and the build link.
3. On a laptop screen the size card fits; if it can't, only its options scroll and a "More below" button shows.

## Requirements
1. **The route** picks this page only for a plan version marked `picturesFrom`; the other plans keep today's page.
2. **The page** (`pages/plan/drawn-plan`): the live model with its measurements, the exploded view, "Watch it build" (playing the step player's own scene), the size card, dimensions, how it goes together, the shopping list split into Lumber and Hardware, and what to do next (the PDF and Start building). Its three pictures are drawn by `ink/model-scene.ts` and `pages/plan/ink-drawing.ts`.
3. **New looks over existing code:** `settings/size-card` over the settings, `shopping/receipt` over the shopping list, `pages/plan/take-it` over the PDF box (EP-Builds-and-Guide ST-13).
4. **A changed size** goes to the engine, the address and the build link.
5. **How it goes together** shows only the parts you cut. Context parts (the file cabinet, the saw, the vac, a single tote) stay out of it; the other drawings keep them.
6. **The size card fits short screens.** Its rows sit closer; if it still doesn't fit, only the options scroll and a "More below" button brings the rest into view.
7. **Drawing fixes shared with the build page:** the floor shadow sits under the build; thin parts don't turn black; MDF steps back behind laminate so it never shows through (DF-009).
8. **Legal** adds: "Please don't resell the plans or copy the site or its 3D models.", with its "last updated" date.
9. Not in this story: buying on this page (ST-06; the tote wall is free).

## Assumptions
- ST-01's pictures and the shopping list's lumber and hardware groups are in the configure answer.

## Acceptance criteria
1. **ST-03.AC1** Given the tote wall at 4 × 5, then the model, its sizes, the front view and the pulled-apart parts are drawn, and nothing is wider than the page at 375 and 1280.
2. **ST-03.AC2** Given the model, then it pulls apart, zooms and plays its steps.
3. **ST-03.AC3** Given a changed size, then the engine is asked again and the address and the build link follow it.
4. **ST-03.AC4** Given how it goes together, then no context part is drawn in it.
5. **ST-03.AC5** Given a short laptop screen, then the size card says there is more and brings it into view.
6. **ST-03.AC6** Given the workbench's open saw shelf, then no MDF shows through its laminate.
7. **ST-03.AC7** Given the page's code, then the generic-code check finds no plan id or name in it.

## Questions
(none)

## Implementation notes
Built in #565, before this story was written; the shadow and thin-part fixes came in #566, the MDF fix in #567 (DF-009), and the cut-parts-only drawing and short-screen size card in #569. Checks: `drawn-plan.spec.ts` ("SSD28 the model, its sizes…": AC1; "SSD28 the model pulls apart…": AC2; "SSD28 a changed size…": AC3; "on a short screen the size card says there is more…": AC5; "DF009…": AC6), `viewer-generic.test.mjs` (AC7). AC4 was looked at on the tote wall and workbench pages. Looked at on phone and desktop at 4×5, 4×6, 1×1, 8×2, 8×5, 3×4 on the wall, and an address over the limit.

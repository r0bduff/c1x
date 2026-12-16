# ST-11: Cutting diagram

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Size | M |
| Depends on | ST-01 (the build page and its draft "Cutting diagram" section); EP-Cut-Optimizer ST-01 (`boardLayout`, 0.5.0) and ST-02 (`sheetLayout`, 0.6.0) |
| Design refs | `docs/design/revised/Build.dc.html` and `BuildPhone.dc.html`, the cutting diagram; Home's FIG_02 (HA-D3); release plan items 23 and 53; 0.6.0 dev review (2026-12-16: an all-plywood plan has no build page; ripped pieces); `web/src/app/pages/plan/plan-top.ts` (`buildLive`) |

## Intent
To draw the cutting diagram for the build a person sized, every board and sheet with each cut labelled, on the build page and as the home page's example figure, so a builder can mark and cut their stock without working out a layout, because the build guide is the product (Robert, 2026-12-14). Robert moved it from 0.5.0 to 0.6.0 on 2026-12-15 ("Its home is the build page"); 0.5.0's build page holds a sample in its place (ST-01 Req 9).

## Definition of done
This story is complete when the build page's "Cutting diagram" section draws every board in `boardLayout` and every sheet in `sheetLayout` from the configure response, in production as well as UAT, and the home page's FIG_02 draws the tote wall's default layout the same way.

## Verified when
1. On UAT, the tote wall's build page at its default size shows each board with its lettered cuts and offcuts, and the boards match the shopping list's board lines.
2. The home page's figure shows the same drawing for the default tote wall, not a fixed picture.

## Requirements
1. **Replaces ST-01's draft.** This story swaps ST-01 Req 9's sample section for the real drawing; the heading, position and the rest of the page don't change.
2. **The drawing.** For each board in `boardLayout` and each sheet in `sheetLayout` (EP-Cut-Optimizer ST-02), a scaled drawing: the stock outline, each cut as a box labelled with its letter and length (fraction display), offcuts hatched with their length, the kerf shown as gaps, and the caption the board gives. Drawn as SVG from the layout's numbers; the front end does no layout. Boards and sheets with identical cuts are drawn once with "× N".
3. **Home's figure.** The home page's FIG_02 (a fixed example "until the cut layout ships", HA-D3) is replaced by the same drawing component, fed by the tote wall's default build, so the home page shows a real layout.
4. **Ripped pieces.** A board piece that yields more than one part (EP-Cut-Optimizer ST-01 Req 3, `parts` greater than 1) draws as one full-length piece split along its length into that many equal strips, each labelled with the part's letter, with the kerf between strips as a gap and any leftover width hatched along the far edge. The piece's length label is drawn once. A piece with `parts` 1 draws as today.
5. **Live with either layout.** `buildLive` in `plan-top.ts` today needs captioned steps and a non-empty `boardLayout`, so a plan cut only from sheets (the power tool wall is all plywood) never gets a build page in production. It changes to captioned steps and a non-empty `boardLayout` **or** `sheetLayout`. Every caller (plan page, build page, home) keeps using the one function.
6. **Missing data.** When the server leaves `boardLayout` or `sheetLayout` out (a plan with no sheets, or the 0.7.0 lock for a visitor who hasn't bought a paid plan), that part draws nothing instead of failing.
7. Not in this story: how parts are packed (EP-Cut-Optimizer), mixed or chosen stock lengths (after 1.0), the PDF's copy of the diagram (ST-08, ST-09).

## Acceptance criteria
1. **ST-11.AC1** Given TW-GC-01, then the cutting diagram draws every board in `boardLayout` with each cut's letter and length, and its offcuts.
2. **ST-11.AC2** Given a response with a `sheetLayout`, then each sheet is drawn with its strips and cuts the same way.
3. **ST-11.AC3** Given the home page, then FIG_02 draws the tote wall's default cutting diagram from the response, not a fixed picture.
4. **ST-11.AC4** Given a response with no `sheetLayout`, then no sheet drawing or empty heading shows and the boards still draw.
5. **ST-11.AC5** Given production, then the section is no longer a draft: it draws for every live plan.
6. **ST-11.AC6** Given TW-GC-01's rails (two to a ripped piece), then each such piece draws as one piece split into two lettered strips with the kerf between them, and the piece count matches `boardLayout`.
7. **ST-11.AC7** Given a recorded response with captioned steps, a `sheetLayout` and an empty `boardLayout`, then `buildLive` is true, and the build page shows in production with the sheets drawn; given one with neither layout, it is false.

## Questions
None.

## Implementation notes
Moved out of ST-01 (Req 9, Req 11, AC4, AC7) by Robert's 2026-12-15 call, with no change to their content.

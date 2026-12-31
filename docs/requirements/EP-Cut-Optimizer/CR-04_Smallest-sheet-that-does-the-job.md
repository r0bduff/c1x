# CR-04: Buy the smallest plywood that does the job → ST-02, CR-03

| Field | Value |
|---|---|
| Epic | EP-Cut-Optimizer |
| Type | Change request |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.7.2 |
| Depends on | ST-02, CR-03 |
| Design refs | EP-Power-Wall PW-D45, PW-D51 |

## Intent
To lay plywood out tightly and tell the builder to buy a 4x4 when everything fits one, so they spend less, or keep a clean 4x4 half for another project, instead of using an awkward 5 ft of a full sheet.

## What Robert said (2026-12-30)
- "The customer can buy just a 4x4 plywood sheet which makes the project wayyy cheaper. Or they can use the other half much easier for another project."
- "A 4x4 is always cheaper than a 4x8." Prices of different grades are never compared to decide this.

## Requirements
1. **4x4 first.** Plywood the shops sell as a 4x4 (3/4" cabinet plywood today) is bought as one when the parts fit it. When a build needs more than one sheet, the last one is a 4x4 if its parts fit.
2. **No price test.** The smaller sheet wins because it is smaller.
3. **Tightest layout.** The parts are tried in several fixed orders and ways of splitting the sheet. The fewest sheets win, then the smallest last sheet. For a plan cut across first, the layout using the least of that sheet's length wins, so the rest stays in one piece. Same parts, same layout, every time.
4. **Still easy to cut.** Every cut runs edge to edge of the piece being cut, with 1/8" for the saw.
5. **Undersize panels.** Small panels are sold up to 1/4" short, so a 4x4 is only chosen when the parts fit 47 3/4" x 47 3/4". (Claude's call.)
6. **The steps, diagram and PDF follow the layout.** The Power tool shelf's cutting steps name the strips to cut and send the builder to the sheet layout for the parts. A tip tells someone holding a full 4x8 to halve it first and keep the other half.
7. **`cutFirst` is gone** from the API (CR-03 Req 5): the strips themselves show which way they run.
8. **Every plan uses this layout; the older strip layout is removed** (Robert, 2026-12-30: "Every plan must use the optimized cut list. This should replace the old one"). Plans no longer ask for it. Roof panels are packed the same way but never turned, so their ribs run down the slope.
9. Not in this change: 2x4 and 2x8 ft panels, and 4x4s in MDF, laminate and other stocks.

## Acceptance criteria
1. **CR-04.AC1** Given the default Power tool shelf (6 tools), then it buys one 4x4, cut into a 27" and a 20" strip.
2. **CR-04.AC2** Given parts that don't fit a 4x4, then it buys 4x8s, no more of them than before.
3. **CR-04.AC3** Given any mix of parts, then none overlap or run past the sheet, and every cut runs edge to edge.
4. **CR-04.AC4** Given the default File cabinet workbench, then its sheets are unchanged.

5. **CR-04.AC5** Given any plan with sheets, then every part says where it lies on its sheet, and the default Cold frame still buys two 8 ft roof panels.

## Implementation notes
- `Plans.Core/Layout/FewestSheets.cs` does the packing for every plan. `SheetLayouter` and the `FewestSheets` plan setting are removed. In the API every sheet part has `at`, and each sheet has one strip of its full width. A stock bought in two sizes is two entries in `sheetLayout` and two buy lines, so the response shape is otherwise the same.
- The 4x4 is a seeded stock length (`cabinet-plywood-3-4`, 48") with its own price and store links, added by the `HalfSheetPlywood` migration. It is listed as sanded plywood, a different panel from the cabinet 4x8, so a workbench that buys both mixes panels.
- Live bug fixed on the way: the build page drew the shelf's across-first sheet the wrong way round, with parts running off it.
- Released plans' parts, steps and recordings are unchanged. A saved build shows the new layout when it is reopened.

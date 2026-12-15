# ST-02: Sheets to buy, from a simple strip layout

| Field | Value |
|---|---|
| Epic | EP-Cut-Optimizer |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 (Robert, 2026-12-15: the cutting diagram moves to 0.6; the workbench, the first sheet plan, is 0.6) |
| Depends on | EP-Plan-Engine/CR-23 (sheets as stock); ST-01 (the layout shape and kerf rules) |
| Design refs | Release plan, Risks 4 (plywood diagram waits for 0.8); C1X plan writing guide §3 |

## Intent
To tell the builder how many plywood, hardboard or pegboard sheets to buy for their size, from a layout they could actually cut, so the file cabinet workbench's shopping list is right, because counting by area alone under-buys, and the full plywood cutting diagram doesn't come until the cabinet plans in 0.8.

## Already built, kept as is
Uses ST-01's layout step in `Plans.Core` and its kerf rule; it adds sheets beside the board layout rather than a second layout step.

## Definition of done
This story is complete when every configure response that has sheet parts includes, for each sheet stock, how many sheets to buy and which parts come from each sheet, using rip-then-crosscut strips with the saw kerf allowed for.

## Verified when
1. A test plan with six 24 × 30 in parts of 3/4 plywood buys 2 sheets, though by area they would fit one, with the parts listed per sheet.
2. A test plan with four full-length 11 3/4 in strips buys 1 sheet.
3. Plans with no sheet parts (the tote wall) have no sheet layout and are otherwise unchanged.

## Requirements
1. **Strips.** Each sheet is cut the way most people cut plywood with a circular or table saw: rip full-length strips along the 96" length first, then crosscut parts from each strip. A strip is as wide as the widest part placed in it.
2. **Placement.** Parts sorted by width, widest first (then longest). Each part goes, long side along the strip, in the first strip with room along its length and width; else a new strip on the first sheet with room across its 48"; else a new sheet. A part longer than 96" in both directions can't happen (EP-Plan-Engine CR-23 refuses it). A part may be turned so its short side runs along the strip when that's the only way it fits (grain isn't tracked yet, CR-23 Req 6).
3. **Kerf.** 1/8" between strips and between parts in a strip, as ST-01. No kerf at the sheet's edges.
4. **Same every time.** No randomness: the same parts give the same layout.
5. **Result.** The configure response gains a `sheetLayout`: for each sheet stock, the sheet size, the sheet count, and each sheet's strips with their width and parts (part number, letter when declared, width, length, turned or not). Its buy lines (stock id, kind `sheet`, sheet size, count) go in ST-01's single `buyList`. Reference parts and board parts are not in the sheet layout.
6. **Partial sheets.** A last sheet that is mostly unused still counts as one whole sheet; no half sheets yet.
7. **Locked plans.** As ST-01 Req 7.
8. **Golden cases.** No released plan uses sheets yet. This story's tests use test plans only; the file cabinet workbench's own golden cases will carry its sheet count.
9. Not in this story: the drawing of a sheet (release 0.8), mixing sheet sizes, offcut reuse across stocks, grain direction, and prices.

## Assumptions
- EP-Plan-Engine CR-23 is merged: sheets exist as stock with kind `sheet`, 48 × 96 in.
- A strip layout is good enough for counting; the 0.8 diagram may improve it.

## Acceptance criteria
1. **ST-02.AC1** Given six 24 × 30 in parts of `plywood-3-4`, then the layout uses 2 sheets, each with one 24" strip holding three 30" parts (90 1/4" with kerfs), because a second 24" strip plus the kerf needs 48 1/8". (By area alone the six parts would fit one sheet.)
2. **ST-02.AC2** Given four 11 3/4 × 96 in parts, then they fit one sheet as four strips (47 3/8" with kerfs).
3. **ST-02.AC3** Given two 47 × 60 in parts of one sheet stock, then each takes its own sheet (two 47" strips plus a kerf exceed 48").
4. **ST-02.AC4** Given a part of `plywood-3-4` and a part of `pegboard-1-4`, then each stock has its own sheets.
5. **ST-02.AC5** Given TW-GC-01, then there is no `sheetLayout` and the rest of the response is unchanged.
6. **ST-02.AC6** Given the same inputs twice, then the layout is identical.
7. **ST-02.AC7** Given the committed OpenAPI document, then it describes `sheetLayout` and the sheet lines of `buyList`, and the generated client compiles.
8. **ST-02.AC8** Given AC1's six parts, then `buyList` has one line `plywood-3-4`, kind `sheet`, 48 × 96, count 2.

## Questions
- None yet. The workbench's sheet count becomes a golden case in its own story.

## Implementation notes
(filled in by the build agent)

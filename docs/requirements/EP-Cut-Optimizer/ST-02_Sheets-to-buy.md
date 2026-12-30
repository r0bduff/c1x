# ST-02: Sheets to buy, from a simple strip layout

| Field | Value |
|---|---|
| Epic | EP-Cut-Optimizer |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 (Robert, 2026-12-15: the cutting diagram moves to 0.6; the workbench, the first sheet plan, is 0.6) |
| Depends on | EP-Plan-Engine/CR-23 (sheets as stock), CR-37 (the `Glazing` mark); ST-01 (the layout shape and kerf rules) |
| Design refs | Release plan, Risks 4 (plywood diagram waits for 0.8); C1X plan writing guide §3 |

> **Changed by [CR-04](CR-04_Smallest-sheet-that-does-the-job.md) (0.7.2):** Req 1, 2 and 6 no longer hold.

## Intent
To tell the builder how many plywood, hardboard or pegboard sheets to buy for their size, from a layout they could actually cut, so the power tool wall's and the file cabinet workbench's shopping lists are right and the cutting diagram (EP-Builds-and-Guide ST-11) can draw each sheet, because counting by area alone under-buys.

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
2. **Placement.** Parts sorted by width, widest first (then longest). Each part goes, long side along the strip, in the first strip with room along its length and width; else a new strip on the first sheet with room across its width (48" for plywood); else a new sheet. A part longer than 96" in both directions can't happen (EP-Plan-Engine CR-23 refuses it). A part may be turned so its short side runs along the strip (grain isn't tracked yet, CR-23 Req 6), in this order: for each existing strip in turn, try the part as given, then turned; only when no existing strip takes it either way, start a new strip, as given if its width fits across the sheet's remaining width, else turned; only then a new sheet. So a part is turned into an existing strip before a new strip is started. A part on a stock marked `Glazing` (EP-Plan-Engine CR-37) is never turned, so a roof panel's ribs keep running along its length.
3. **Kerf.** 1/8" between strips and between parts in a strip, as ST-01. No kerf at the sheet's edges.
4. **Same every time.** No randomness: the same parts give the same layout.
5. **Result.** The configure response gains a `sheetLayout`: for each sheet stock, the sheet size, the sheet count, and each sheet's strips with their width and parts (part number, letter when declared, width, length, turned or not). Its buy lines (stock id, kind `sheet`, sheet size, count) go in ST-01's single `buyList`. Reference parts and board parts are not in the sheet layout.
6. **Partial sheets.** A last sheet that is mostly unused still counts as one whole sheet; no half sheets yet.
7. **Locked plans.** As ST-01 Req 7.
8. **Golden cases.** No released plan uses sheets yet. This story's tests use test plans only; the power tool wall's and the workbench's own golden cases carry their sheet counts.
9. Not in this story: the drawing of a sheet (EP-Builds-and-Guide ST-11, also 0.6.0), mixing sheet sizes, offcut reuse across stocks, grain direction, and prices.

## Assumptions
- EP-Plan-Engine CR-23 is merged: sheets exist as stock with kind `sheet`, 48 × 96 in for wood sheets; CR-37's roof panels are 26 in wide.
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
9. **ST-02.AC9** Given a 24 × 75 7/8 in part and then a 10 × 22 in part of one sheet stock, then the second part goes turned into the first strip (10" along it, using the 20" left) and no second strip is started; given the same two parts on a 48 × 96 test stock marked `Glazing`, then the second part starts a new 10" strip, unturned. Given four 47 15/16 × 26 in parts on `poly-corrugated-8ft` (26 × 96), then the layout uses 2 panels, each one 26" strip with two parts (95 15/16" with the kerf), the cold frame's default build.

## Questions
- None yet. The workbench's sheet count becomes a golden case in its own story.

## Implementation notes
**Built**
- `Plans.Core/Layout/SheetLayout.cs`: the strip layout, called from `BoardLayouter.Build`, so there is still one layout step, one kerf and one buy list.
- `BuyKind.Sheet`; a sheet's buy line also has `Width` (48 × 96 is `width` × `length`). Board lines are unchanged.
- `ConfigureResponseDto.sheetLayout` (stock, sheet size, sheet count, sheets → strips → parts), left out when there are no sheet parts; generated client updated.
- Sheets are now on the shopping list too, priced from the seeded sheet prices (id e.g. `plywood-3-4@96`).

**Decisions where the story was silent**
- A part's `width` and `length` in `sheetLayout` are as it lies on the sheet (across and along the strip); `turned` means its short side runs along the strip.
- "As given" is long side along the strip (Req 2's first words), for `Glazing` parts too.
- A part that fits on no sheet throws, as a too-long board does (ST-01). So the CR-23 sheet-fit tests now check the plan's generated result without going through the engine; what they assert is unchanged.
- AC9's "95 15/16" with the kerf" is 96" exactly (47 15/16 × 2 + 1/8). Two parts still fit one panel, so the result is as written.

**Not done**
- No page changes. The build steps' "Do you have everything?" would word a sheet line as a board (`plywood 3 4 × 8 ft`). No released plan has sheets.

**Tests** (`SheetLayoutTests`, `SheetLayoutApiTests`)
- AC1–AC6, AC8, AC9: `ST02_AC<n>_…`; AC5 and AC8 also through the API.
- AC7: `ST02_AC7_…` for the OpenAPI document; the client compiling is the web build in the checks.

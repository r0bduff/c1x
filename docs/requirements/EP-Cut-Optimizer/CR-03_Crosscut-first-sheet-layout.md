# CR-03: A plan can have its sheets cut across first → ST-02

| Field | Value |
|---|---|
| Epic | EP-Cut-Optimizer |
| Type | Change request |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Depends on | ST-02 |
| Design refs | EP-Power-Wall decisions PW-D45; concept model `prototypes/power-wall-model/power-wall.js` `plan()` |

> **Changed by [CR-04](CR-04_Smallest-sheet-that-does-the-job.md) (0.7.2):** Req 2, 3 and 5 no longer hold. A plan can still ask for crosscuts first.

## Intent
To let a plan break its plywood down the way its build steps say, so the power tool wall's sheet drawing shows short crosscuts first (easier with a circular saw) instead of 8 ft rips.

## What changes
ST-02 always rips strips along the sheet's length. That stays the default, so no other plan's layout changes.

## Requirements
1. **Plan choice.** A plan can ask for "crosscut first" for its sheet stock.
2. **Strips.** Strips run across the sheet's 48" width; a strip's width is measured along the 96" length. Pieces are taken in the order the plan gives them, with no sorting. A piece joins the first strip whose width equals one of its two sides exactly and has room for its other side within 48"; otherwise it starts a strip with its long side across the 48" width. A strip goes on the first sheet with room along its length, else a new sheet. Kerf is 1/8" between pieces and between strips, none at the edges.
3. **Fallback.** If any sheet piece of that stock has a side longer than 48", the whole stock is laid out as ST-02 does (rip first).
4. **One blank for two parts.** A plan can mark parts that are cut from one blank (the power wall's two bevel cleats): the layout holds one piece of the blank's size, with the parts' part number and letter. This applies in both directions of cutting.
5. **Result.** Each `sheetLayout` stock says which way it is cut first: `cutFirst` is `across` or `along`. Buy lines and counts are worked out as before.
6. Not in this story: the drawing (EP-Builds-and-Guide CR-14) and the power wall's generator (EP-Power-Wall ST-01).

## Acceptance criteria
1. **CR-03.AC1** Given a test plan that asks for crosscut first with PW-GC-01's eight pieces (in the order C, A, B, F, D, E, G, H), then the layout equals PW-GC-01's `expected.sheets.layout` and `cutFirst` is `across`.
2. **CR-03.AC2** Given PW-GC-06's pieces, then `cutFirst` is `along` and the layout equals its `expected.sheets.layout`, 2 sheets.
3. **CR-03.AC3** Given a plan that doesn't ask, then its layout is what ST-02 gives today, with `cutFirst` `along`.
4. **CR-03.AC4** Given the committed OpenAPI document, then it describes `cutFirst` and the generated client compiles.

## Implementation notes
- Plans opt in through `IPlanGenerator.CrosscutSheetsFirst`. Each sheet stock reports its actual direction. OpenAPI allows older payloads to omit the field, which implies the previous lengthwise layout. Narrower stock uses its own width as an additional fit limit, and glazing keeps the ST-02 grain-preserving layout.
- Parts from the same blank share a `SheetBlank` ID, dimensions, part number and letter within their stock. The blank enters the sheet layout at its first member's position in plan order. The original parts still drive the cut list and build model.
- `CR03_AC1_…` and `CR03_AC2_…` configure test plans and compare the complete layout and buy count to PW-GC-01 and PW-GC-06. `CR03_AC3_…` checks the default ST-02 layout. `CR03_AC4_…` checks both OpenAPI documents, and the web build compiles the generated client.
- The sheet drawing and Power Wall generator are covered by their own cards.

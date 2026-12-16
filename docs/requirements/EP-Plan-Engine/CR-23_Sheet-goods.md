# CR-23: Plywood and other sheets as stock

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-07) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Depends on | none |
| Design refs | PE-D17, PE-D27; release plan "What it needs first" for the file cabinet workbench (sheet goods); C1X plan writing guide §3 (shopping list groups sheet goods separately) |

## Intent
To let a plan cut its parts from plywood, hardboard and pegboard sheets as well as from boards, so the file cabinet workbench and the cabinet plans after it can be built, because the stock catalog today only knows boards like a 2x4, sold by length.

## What changes
- **ST-07** seeded lumber stock: a thickness, a width and the lengths a store sells. Stock now has a **kind**: `board` (as today) or `sheet`. A sheet is sold whole, by its width and length (4 by 8 ft), and the catalog gains the common sheets.

## Already built, kept as is
Sheets go in the existing stock catalog: `StockSpec` (Core) and the `LumberStock` / `LumberStockLength` tables (Data) gain a `Kind`, with `board` as the column default. No table or type is renamed or split, existing seed rows aren't rewritten (PE-D12), and `Appearance.Sheet` on a part already exists for the viewer.

## Definition of done
This change is complete when the catalog holds the common sheets with their real thickness, a plan can name a sheet as a part's stock, and a part too big for its sheet is refused by the plan's tests.

## Verified when
1. The reference data lists the seeded sheets with their trade names, real thicknesses and 48 by 96 in size.
2. A test plan that cuts a part from 3/4 plywood configures, and the part's stock is the plywood.
3. Existing boards and the tote wall's output are unchanged.

## Requirements
1. **Kind.** Every stock has a kind, `board` or `sheet`. Every existing row is `board`. The migration is additive (PE-D18): a new column with a default.
2. **Sheet size.** A sheet stock has a real thickness, a width and one or more lengths, like a board; for a sheet the width is the sheet's width (48 in) and each length is a whole sheet (96 in). A half sheet (24 by 48 in) is not seeded now.
3. **Seeded sheets** (proposed; Robert confirms the list and the real thicknesses, see Questions), each 48 × 96 in:
   - `plywood-3-4`, "3/4 plywood", real thickness 23/32 in.
   - `plywood-1-2`, "1/2 plywood", real thickness 15/32 in.
   - `plywood-1-4`, "1/4 plywood", real thickness 7/32 in.
   - `hardboard-1-4`, "1/4 hardboard", real thickness 1/4 in.
   - `pegboard-1-4`, "1/4 pegboard", real thickness 1/4 in.
4. **Trade names stay names** (PE-D27): "3/4 plywood" is the display name; the real thickness is a number written in the Cut style wherever a size is shown.
5. **Parts from a sheet.** A cut part may name a sheet stock. Its thickness must equal the sheet's real thickness, and its face (width by length) must fit within the sheet, either way round. A part that doesn't fit fails the plan's tests with a message naming the part; a plan must stop a size that would need it (with a validation error, PE-D14) before it is generated.
6. **Grain is not tracked yet.** Either way round is allowed in requirement 5. Plans that care about grain direction say so in their step text for now.
7. **Reference data API.** Stock entries in the reference data and the configure response's reference snapshot gain `kind`. The OpenAPI document and the generated client follow.
8. Not in this story: how many sheets to buy and how to lay parts out on them (EP-Cut-Optimizer ST-02 counts sheets; the full plywood cutting diagram is release 0.8); prices; edge banding.

## Assumptions
- Reference rows are immutable once seeded (PE-D12); a wrong thickness is fixed by a new row.
- The file cabinet workbench is the first plan to use a sheet (release plan, 0.5).

## Acceptance criteria
1. **CR-23.AC1** Given the seeded catalog, when the reference data is read, then each sheet in requirement 3 is present with kind `sheet`, width 48, lengths [96] and its real thickness, and every existing stock has kind `board`.
2. **CR-23.AC2** Given a test plan with a 24 × 30 in part of `plywood-3-4` at thickness 23/32, when configured, then the part is returned with that stock.
3. **CR-23.AC3** Given a test plan with a 50 × 50 in part of `plywood-3-4`, then the plan's sheet-fit check fails, naming the part.
4. **CR-23.AC4** Given a test plan with a `plywood-3-4` part at thickness 3/4 instead of 23/32, then the check fails, naming the part.
5. **CR-23.AC5** Given TW-GC-01, then the tote wall's configure response is unchanged apart from `kind: board` on its reference stock.
6. **CR-23.AC6** Given the migration applied to a database from the previous release, then existing rows read as `board` and the previous release's code still runs against it.

## Questions
- The seeded sheets and real thicknesses in requirement 3: are these the ones you buy, and do you want any others (MDF, OSB, 1/2 in hardboard)? Proposed from what the 14 plans' concept models use.

## Implementation notes
Built on `release/0.5.0`. Back end only.

- **Core.** `StockSpec` gains `Kind` (`StockKind.Board` default, or `Sheet`). `PlanResultChecker.Check` takes an optional second argument, the configure call's `ReferenceValues`; when given, a new rule `CheckRule.SheetFit` checks every cut part whose stock is a sheet: its thickness must equal the sheet's real thickness, and its face must fit one sheet either way round (short side within the width, long side within the longest length). The message names the part. Without the argument the checker behaves as before, so no existing caller changed.
- **Data.** `LumberStock.Kind`, stored as text in a new `lumber_stock.kind` column (`board` by default). Migration `SheetStock` adds the column (existing rows read `board`), widens `actual_thickness` from `numeric(8,4)` to `numeric(9,5)`, and seeds the five sheets of Req 3 (48 in wide, one 96 in length each).
- **API.** `StockSpecDto` gains `kind` (`"board"` / `"sheet"`). The OpenAPI document, the generated client and the recorded tote wall fixtures were regenerated; the only change in them is `kind: "board"` on each stock.
- **Decision the story left open: the thickness column.** 23/32 is 0.71875, which needs five decimal places, and `numeric(8,4)` would store it as 0.7188 (the same issue raised in ST-07 question 1). I widened `actual_thickness` only, to `numeric(9,5)`. Widening a numeric is compatible with the previous release (it reads the same decimals), so PE-D18's intent holds, but it is a retype in the letter of PE-D18; flagged for review. `actual_width` and the length columns stay `numeric(8,4)`.
- **Not done.** The seeded sheet list is the story's proposal; Robert's answer to the Questions section is still open, and a different list is a later migration (PE-D12). No plan uses a sheet yet, so no plan has the "validation error before generation" of Req 5; the check is what a plan's own tests call. Grain, sheet counts and prices are out of scope.
- **Tests.** AC1 `CR23_AC1_...` (Plans.Data.Tests, seeded rows); AC2 to AC4 `CR23_AC2/AC3/AC4_...` and Req 5 either-way-round cases (`SheetGoodsTests`, on the test-only plan `TestSheetPlan`); AC5 `CR23_AC5_...` plus the tote wall fixture tests, which compare the full response; AC6 `CR23_AC6_...` (Plans.Data.Tests, PostgreSQL via Docker: migrates a database to the previous migration, inserts a row the way the previous release does, migrates, and reads `board`). The Docker tests skip locally without Docker and run in CI.

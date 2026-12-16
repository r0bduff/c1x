# DF-006: A typed lumber price carries over to a different board length

| Field | Value |
|---|---|
| Status | Fixed |
| Severity | Major |
| Found in | EP-Plan-Engine/CR-25 (shopping line ids), seen through EP-Plan-Page/CR-12 (prices kept by line id) |
| Found in build | PR #356 (CR-12), before merge into `release/0.5.0` |
| Fixed in build | 0.5.0-rc.25 |
| Found by | Review of PR #356, 2026-12-16 (read from the code) |
| Golden case that should have caught it | none: no golden case has two builds whose lumber differs only in board length. Add one (see Fix notes) |
| Card fields | Back end · Sonnet · Size S · Release 0.5.0 · Depends on: EP-Plan-Page/CR-12 |

## Steps to reproduce
1. Open `/tote-wall` (4 bays, 8 ft boards). In the shopping list, change the 2x4 line's price to 3.50.
2. Change bays to 8 (TW-GC-05: the stringers and braces need 16 ft boards).

## Expected
The 2x4 line for 16 ft boards shows the server's 16 ft price, because the visitor's 3.50 was for an 8 ft board. A typed price applies only to the same item: the same stock at the same length.

## Actual
The 16 ft 2x4 line shows 3.50. The line total and the estimate drop by about $11 per board, with no sign that the price came from a different item. It works the same way in reverse: a price typed for 16 ft boards shows on 8 ft boards.

## Why
CR-12 keeps typed prices by line `id` (req 4). CR-25 makes a lumber line's `id` the stock id only (`src/Plans.Core/Shopping/ShoppingList.cs:57`, `new(buy.Stock, …)`), so every length of `2x4` shares the id `2x4`. When one list buys a stock in two lengths (TW-GC-05 may: 8 ft uprights, 16 ft braces), the two lines also share an id (one typed price for both, and a repeated key in the page's list).

## Fix notes
- `ShoppingListBuilder.Build`: give each lumber line an id unique to its stock and length, for example `2x4@96` (stock and length in inches). Hardware and tote ids stay as they are. The `use` text keeps looking up the plain stock id.
- Update the shopping golden case's lumber line ids in `EP-Tote-Wall/golden-cases.json` to the new form (ids only; no price, quantity or estimate changes), and the web test fixtures regenerated from it.
- Tests: `DF006_AC1`: two configures of the tote wall that differ only in board length give lumber lines with different ids. `DF006_AC2`: within one list, every line id is unique. A typed price saved under an old `2x4` id simply no longer matches any line, so the visitor sees the server's price again (no migration needed).

Built: lumber line ids are now stock and length in inches (`2x4@96`, `2x4-treated@96`) via `ShoppingListBuilder.LumberId`; hardware and tote ids unchanged. TW-GC-25's lumber ids updated in the golden file (ids only). Tests: `DF006_AC1` (TW-GC-01 gives `2x4@96`, TW-GC-05 gives `2x4@192`), `DF006_AC2` (ids unique in each list); `CR25_AC1` now expects the new ids. No web change: the page keys prices by the server's id and no web fixture used a bare `2x4` line id.

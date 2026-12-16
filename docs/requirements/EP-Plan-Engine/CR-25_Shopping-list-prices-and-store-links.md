# CR-25: Shopping list with prices and store links

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-07, ST-08) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | M |
| Depends on | EP-Cut-Optimizer ST-01 (it reads ST-01's `buyList`; ST-02's sheet lines join the same list when they land) |
| Design refs | `docs/design/revised/Plan.dc.html`, "Shopping list"; release plan item 16; Robert, 2026-12-14: no Amazon for lumber, a Home Depot / Lowe's toggle, editable price guesses, one disclosure line; foundational decision 5 (reference data in the database) |

## Intent
To have the configure response carry a ready-to-show shopping list, every board, sheet, screw and reference item with a quantity, a best-guess price and links to Home Depot and Lowe's, so the user can see what to buy and roughly what it costs before they go to the store, because the shopping list is the second thing Robert's plans promise after the size, and the page must not work out quantities or prices itself.

## What changes
- **ST-07** keeps lumber and totes as reference data. It gains, per stock length, sheet and hardware item, a price guess in cents and a product link for each store, in the same reference tables.
- **ST-08**'s configure response gains `shopping`. Nothing else in the response changes.

## Definition of done
This change is complete when every configure response that builds includes a shopping list made from its buy list, hardware and reference parts, each line with a quantity, a price in cents and its store links, plus an estimate, and the default tote wall's list matches a new golden case.

## Verified when
1. Configuring TW-GC-01 returns a `shopping` list whose board lines match ST-01's `buyList` and whose screw line matches the result's hardware.
2. Every line has a price in cents and a Home Depot and a Lowe's link (totes may have other stores).
3. A build that fails validation has no `shopping`.

## Requirements
1. **Shape.** `shopping` is `{ groups, estimate, affiliate }`:
   - `groups`: in this order, `materials` (boards and sheets, then hardware) and `reference` (items the build holds but you don't cut, like totes; absent when there are none). Each group has `key`, `title` ("Lumber and hardware", or the plan's own title for its reference items, e.g. "Totes"), an optional `note` ("Skip if you have totes"), and `lines`.
   - each line: `id` (the stock, hardware or reference id), `item` (display name, e.g. "2x4 8 ft", plain ASCII per PE-D26), `use` (what it's for, from the plan: "Uprights and rails"; optional), `quantity`, `unit` (`each`, `box`), `priceEach` in cents, and `links`: a list of `{ store, url }` with `store` one of `home-depot`, `lowes`, or another store id for reference items.
   - `estimate`: the sum of the `materials` lines in cents, reference items left out (they are "skip if you have them").
   - `affiliate`: true only when the store links carry C1X's affiliate tag (requirement 5).
2. **Sources.** Board and sheet lines come from `buyList` (EP-Cut-Optimizer ST-01, ST-02), one line per stock and length. Hardware lines come from the result's hardware, with boxes rounded up to whole boxes when the reference data gives a box size. Reference lines come from the reference parts, one line per catalog item. No line is invented by the generator.
3. **Prices.** In cents (Robert, 2026-12-15: prices carry cents). They are guesses kept in the reference data with the date they were checked; the response doesn't carry the date.
4. **No Amazon for lumber** (Robert, 2026-12-14): board and sheet lines have only Home Depot and Lowe's links.
5. **Affiliate tag.** Each store's tag is configuration (environment variables `Stores__HomeDepot__Tag`, `Stores__Lowes__Tag`), appended to that store's links by the API, never written in the reference data. With no tag configured the links are plain product links and `affiliate` is false. Robert sets the tags when he has the accounts.
6. **Missing data.** A stock, hardware or reference item with no price or link in the reference data fails the plan's tests with a message naming it, so a new plan can't ship a line with no price.
7. **Golden case.** Add the next free tote wall golden case (TW-GC-25 at the time of writing; take the next number if another card used it): the default tote wall's `shopping` lines and quantities. Its prices are the reference data's at the time; the case checks quantities and ids exactly and that every price is above zero, so a price update doesn't break it.
8. **API.** The OpenAPI document and the generated client describe `shopping`.
9. Not in this change: the page (EP-Plan-Page CR-12), price history, live prices from the stores, a paid plan's lock (0.7.0 withholds the shopping list from an unpaid visitor in the same place CR-20 checks).

## Assumptions
- EP-Cut-Optimizer ST-01 is merged; ST-02 and EP-Plan-Engine CR-23 may land later and add their sheet lines with no change here.
- The tote wall's hardware list (screws) is already in the result.

## Acceptance criteria
1. **CR-25.AC1** Given TW-GC-01, when configured, then `shopping.groups[0].lines` has one line per `buyList` entry with the same stock and count, then the hardware lines.
2. **CR-25.AC2** Given TW-GC-01, then the `reference` group lists the totes once with the build's tote count and its note.
3. **CR-25.AC3** Given TW-GC-01, then every line has `priceEach` above 0, in cents, and every board line has exactly a `home-depot` and a `lowes` link.
4. **CR-25.AC4** Given TW-GC-01, then `estimate` equals the sum of `quantity × priceEach` over the `materials` lines.
5. **CR-25.AC5** Given no store tags configured, then `affiliate` is false and no link carries a tag; given both tags set, then each store's links carry its tag and `affiliate` is true.
6. **CR-25.AC6** Given a test plan whose stock has no price in the reference data, then its tests fail naming that stock.
7. **CR-25.AC7** Given a request that fails validation, then the response has no `shopping`.
8. **CR-25.AC8** Given the committed OpenAPI document, then it describes `shopping` and the generated client compiles.

## Questions
(none)

## Implementation notes
Built on `story/EP-Plan-Engine/CR-25`, off `release/0.5.0` after EP-Cut-Optimizer ST-01 and CR-23.

- **Core** (`Plans.Core/Shopping/ShoppingList.cs`, `Reference/Offer.cs`). `ShoppingListBuilder.Build` makes the list from what the engine already has: the layout's `BuyList` (one line per stock and length), the result's hardware (whole boxes when the catalog gives a box size) and the reference parts (one line per catalog tote, counted the way `PlanResult.QuantityOf` counts). `PlanEngine` calls it after the layout, so `ConfigureResult.Shopping` is set only for an `Ok` result (AC7). The estimate is the `materials` group only.
- **Prices and links are reference data.** `StockSpec.Offers` (per length), `ToteSpec.Offer` and a new `HardwareSpec` (served by `IReferenceDataProvider.HardwareById`, a default interface member returning none, so older fakes still compile). An `Offer` is a price in cents, the store links and, for boards, the line's name ("2x4 8 ft").
- **Database.** Migration `ShoppingPrices` is additive (PE-D18): nullable price/link/date columns on `lumber_stock_lengths` and `tote_models`, and a new `hardware_products` table, all seeded from `ReferenceSeed`. The price date is kept (`price_checked_on`) and never sent. A length with a price but not both store links counts as unpriced, so a line can't ship with one store only.
- **Plan wording.** `IPlanGenerator.Shopping` (default member, declared on `ToteWallV1`) holds the reference group's title and note ("Totes", "Skip if you have totes") and the `use` text per stock or hardware code. Left open by the CR, so I chose this over putting the words in the engine.
- **API.** `ConfigureResponseDto.Shopping` (`ShoppingDto`: groups, estimate, affiliate); null when `invalid`. Tags come from `StoresOptions` (`Stores__HomeDepot__Tag`, `Stores__Lowes__Tag`) and are added by `ShoppingDto.From` as `tag=<value>`; `affiliate` is true when any link got one. Only Home Depot and Lowe's links are tagged; the tote's Costco link never is. `docs/deployment.md` lists the two variables.
- **Choices the CR left open.** (1) Links are each store's search page for the item, not product pages, because I can't check real product numbers from here, and a search link can't go stale. (2) The query parameter name `tag` is a guess; each program may want its own, and it changes in one place. (3) The seeded prices (2x4 8 ft $4.28, treated 8 ft $6.98, a 100-count box of 3 in screws $11.98, a tote $7.99 and so on) are my guesses as of 2026-12-15, for Robert to adjust with a new migration. (4) A custom tote makes no `reference` group (it has no catalog row to buy). (5) A build that needs an unpriced stock, hardware code or tote throws `InvalidOperationException` naming it, like a missing stock does today.
- **Golden case.** TW-GC-25 added (`sameOutputAs` TW-GC-01, like TW-GC-07, plus its `shopping`): ids, quantities and units exactly, every price above zero. The "24 cases" count in `ToteWallValidationTests` is now 25.
- **Other files.** `web/src/app/api/openapi.json` and `schema.ts` regenerated; the eight `web/src/testing/fixtures/tote-wall-*.json` re-recorded (they gain `"shopping"`), as their test asks. The in-memory test provider carries prices; the `OpenApiTests` required-fields list gained `shopping`; `MigrationTests` lists the new migration.
- **Not done:** the page (CR-12), price history, live prices, the paid-plan lock, and sheet lines (the layout makes none until ST-02).

Tests:
- AC1: `ShoppingListTests.CR25_AC1_TheMaterialsLinesAreTheBuyListThenTheHardware`, `ShoppingApiTests.CR25_AC1_AC2_…`
- AC2: `CR25_AC2_TheTotesAreOneReferenceLineWithTheTotalAndTheNote`, `CR25_AC2_ACustomToteHasNoReferenceGroup`
- AC3: `CR25_AC3_EveryLineHasAPriceAndEveryBoardLineBothStores`, `ShoppingPriceTests.CR25_AC3_EverySeededBoardAndSheetLengthHasAPriceAndBothStoreLinks`
- AC4: `CR25_AC4_TheEstimateIsTheMaterialsLinesOnly`
- AC5: `ShoppingApiTests.CR25_AC5_…` (no tags, both tags, one tag), `ShoppingPriceTests.CR25_Req5_NoSeededLinkCarriesATag`
- AC6: `CR25_AC6_AStockLengthWithNoPriceFailsNamingTheStock`, `CR25_AC6_HardwareAndTotesWithNoPriceOrLinkFailNamingThem`, `ShoppingPriceTests.CR25_AC6_EveryRegisteredPlansBuildsHaveAPriceAndLinksForEveryLine` (the seeded data, every registered plan, no database needed)
- AC7: `ShoppingListTests.CR25_AC7_…`, `ShoppingApiTests.CR25_AC7_…`
- AC8: `ShoppingApiTests.CR25_AC8_…`; the `api client` check regenerates the client with no diff.
- Req 7: `CR25_Req7_TheGoldenCaseMatchesTheDefaultTotesWallsList`.
- The database tests (`ReferenceDatabaseTests`, which need Docker) were updated, not run here: they expect the new migration, three hardware rows and the tote's price guess.

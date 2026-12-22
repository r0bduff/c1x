# CR-37: Stock and price rows for the 0.6 plans

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-07 reference data, CR-23 sheet stock, CR-25 prices) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | CR-25 (price rows and store links) |
| Design refs | 0.6.0 dev review (2026-12-16, B: "new materials have no price rows", one seed card for all three plans; A: the cold frame's outdoor materials move from 0.9); FC-D25 (`4x4` and `1x2` in 8 ft lengths, #8 wood screws, saw bolts); FC-D17, FC-D29, FC-D38 to FC-D40 and FC-D43 (birch plywood boxes, an MDF counter faced with laminate in contact cement, feet on 3 1/2 in structural screws; Robert's notes on the workbench, 2026-12-16); PW-D26, PW-D27 (glue, #8 × 1 5/8 and 1 1/4 in wood screws, stud screws; codes from the power wall's own card, 2026-12-16); the plan threads' lists (2026-12-16: power wall PR #379, workbench PR #387, cold frame PR #383 and `c1x-research/cold-frame/engine-needs.md`); `Plans.Data/Reference/ReferenceSeed.cs` |

## Intent
To seed, in one migration, every board, sheet and bought item the power tool wall, the file cabinet workbench and the cold frame list, with a price guess and store links, so their shopping lists and cutting diagrams work the day their generators merge, because today the catalogue holds only 2x4s, five sheets and three screws.

## What changes
- **ST-07**'s reference tables gain new stock rows (boards, three wood sheets and two glazing panels) and their lengths; **CR-25**'s hardware table gains new items. All additive, in one migration (PE-D12: released rows are never edited).
- Stock rows gain **`Glazing`** (bool, default false). It marks a clear sheet or panel the viewer draws see-through (CR-30's `Clear` look) and the sheet layout lays out like any sheet.

## Already built, kept as is
The `2x4`, `2x4-treated` and sheet rows, their prices, the `screw-3in`, `screw-2-5in` and `wall-screw` items, the store-search links and the price-guess dates. The power wall's stud screw and the workbench's 3 1/2 in frame and foot screws are the same item as `wall-screw` (PW-D27, TW-D18, FC-D40): both plans use the code `wall-screw`, and no second row is added. `hardboard-1-4` and `screw-3in` stay seeded for the plans that use them; the workbench no longer does (FC-D38, FC-D40).

## Definition of done
This change is complete when every stock id and hardware code the three plans' ST-01 and ST-02 name has a seeded row with a price (the weatherstrip has none, Req 3), the migration applies on an empty database and on the 0.5.0 database, and nothing already seeded changes except `wall-screw`'s store searches and checked date (Req 4).

## Verified when
1. The migration tests list every row in Req 1 to 3 with its price, and only the two roof panel rows say they are glazing. On UAT, each 0.6 plan's shopping list shows its own materials with prices once that plan is there. No endpoint lists the whole catalogue (Robert, 2026-12-21).
2. The tote wall's shopping list and prices are unchanged.

## Requirements
1. **Board stock** (kind `board`, each with 8 ft lengths; real sizes are the trade's dressed sizes):
   | Id | Display name | Actual | Treated | For |
   |---|---|---|---|---|
   | `4x4` | 4x4 (untreated pine) | 3 1/2 × 3 1/2 | no | workbench feet (FC-D25) |
   | `1x2` | 1x2 (untreated pine) | 3/4 × 1 1/2 | no | workbench bands (FC-D25) |
   | `cedar-1x6` | 1x6 cedar | 3/4 × 5 1/2 | no | cold frame walls and bed (FR-D3) |
   | `cedar-2x2` | 2x2 cedar | 1 1/2 × 1 1/2 | no | cold frame corner posts and lid frames |
   | `cedar-2x4` | 2x4 cedar | 1 1/2 × 3 1/2 | no | cold frame joint posts and rafters (FR-D6) |
   | `cedar-1x2` | 1x2 cedar | 3/4 × 1 1/2 | no | cold frame lid pulls |
   Cedar is rot-resistant untreated wood, so `Treated` stays false.
2. **Sheet stock** (kind `sheet`, priced per sheet or panel; 48 × 96 in unless the row says otherwise):
   | Id | Display name | Actual thickness | Glazing | For |
   |---|---|---|---|---|
   | `birch-plywood-3-4` | 3/4 birch plywood | 23/32 (0.71875) | no | workbench boxes (FC-D43) |
   | `mdf-3-4` | 3/4 MDF | 3/4 | no | workbench counter and saw shelf (FC-D38) |
   | `laminate` | Plastic laminate | 1/16 (0.0625, nominal; sheets measure about 0.04 to 0.05) | no | workbench counter and saw shelf faces (FC-D39) |
   | `poly-corrugated-6ft` | Corrugated polycarbonate roof panel, 26 in × 6 ft | 1/2 (0.5, over the ribs) | yes | cold frame lids, 6 ft panels (FR-D8) |
   | `poly-corrugated-8ft` | Corrugated polycarbonate roof panel, 26 in × 8 ft | 1/2 (0.5, over the ribs) | yes | cold frame lids, 8 ft panels (FR-D8) |
   `birch-plywood-3-4` is a separate row from `plywood-3-4` because it is a different product with a different price, though the same thickness. **The roof panels:** `poly-corrugated-6ft` and `poly-corrugated-8ft`, clear corrugated polycarbonate roof panels, kind `sheet`, 26 in wide and 72 or 96 in long (one length each), real thickness 0.5 in over the ribs, `Glazing` true. They are two rows, not one row with two lengths, because the plan picks the panel by its input and each length has its own price. Their ribs run along the length, so pieces laid unturned keep the ribs down the slope (EP-Cut-Optimizer ST-02). Both are seeded now; 10 and 12 ft panels are not (FR-D8).
3. **Hardware items** (CR-25 shape: code, box size or none, price guess, Home Depot and Lowe's search links). The codes are the ones the plans' ST-02 cards use; a plan card that still names a placeholder code changes to these.
   | Code | What | Sold as | For |
   |---|---|---|---|
   | `wood-glue` | Waterproof wood glue, 8 fl oz | bottle | power wall, workbench, cold frame (one glue suits indoors and out) |
   | `wood-screw-1-5-8in` | #8 × 1 5/8 in wood screws | box of 100 | power wall, workbench |
   | `wood-screw-1-1-4in` | #8 × 1 1/4 in wood screws | box of 100 | power wall, workbench (MDF top, FC-D29) |
   | `pocket-screw-1-1-4in` | #8 × 1 1/4 in coarse-thread pocket screws | box of 100 | workbench box joints (FC-D50; added Robert, 2026-12-21) |
   | `wood-screw-2in` | #8 × 2 in flat-head wood screws | box of 100 | workbench |
   | `brad-1-1-4in` | 18 ga × 1 1/4 in brads | box of 1,000 | workbench |
   | `contact-cement` | Contact cement, 1 gallon can | can | workbench laminate (FC-D29: one can per build; a gallon covers both faces of the largest build's two tops and saw shelf) |
   | `saw-bolt` | 5/16 × 3 in hex bolt with two flat washers and a nylon lock nut | piece (priced as the set) | workbench miter saw |
   | `exterior-screw` | #8 × 1 5/8 in exterior screws | box of 100 | cold frame box (FR-D24) |
   | `exterior-screw-3in` | #10 × 3 in exterior screws | box of 50 | cold frame rafters and lid frames (FR-D24) |
   | `roofing-screw` | #10 × 1 1/2 in washered roofing screws (for polycarbonate panels) | box of 100 | cold frame roof panels (FR-D8) |
   | `strap-hinge` | 4 in galvanized T-hinge, with screws | piece | cold frame lids (FR-D24) |
   | `closure-strip` | Foam closure strip to match corrugated polycarbonate panel, 36 in | piece | cold frame lids, under the panels (FR-D8) |
   | `foam-weatherstrip` | Closed-cell foam weatherstrip, 3/8 in wide | feet needed, no price | cold frame lid seal (FR-D11, FR-D17) |
   **The weatherstrip shows the feet needed, with no price** (Robert, 2026-12-21): the plan lists it in whole feet (unit `ft`), and its shopping line shows that same number of feet, its store links and no price. It has no box size, is not rounded to rolls, and is left out of the estimate. It is the only item allowed no price; any other item without one still fails the plan's tests (CR-25 Req 6). The cold frame's codes and sizes are confirmed by its ST-02 (EP-Cold-Frame, draft 2, approved 2026-12-17). Draft 1's `exterior-screw-3-4in`, `glazing-screw`, `tie-plate` and the two glazing tapes are not seeded: draft 2 has no tie plates and no twin-wall glazing.
   The 3 in construction screws (`screw-3in`) and the 3 1/2 in structural screw (`wall-screw`) already exist and aren't added again. The workbench's earlier `hardboard-screw` and `structural-screw-5in` are dropped: no 0.6 plan uses them (FC-D38, FC-D40).
4. **Wall screw searches.** `wall-screw`'s Home Depot and Lowe's searches become "1/4 x 3 1/2 in flat head structural screws", since the power wall needs flat heads and they suit the tote wall too. The migration updates the existing row's two searches and its checked date; its id, box size and price stay. This row is the one exception to Req 6 (Robert, 2026-12-21).
5. **Prices.** Every new row except the weatherstrip has a price guess in cents and the date checked, like CR-25: guesses linked to the stores' searches, never quotes. Boards are priced per 8 ft piece and sheets (birch plywood, MDF, laminate) per 4 × 8 sheet; roof panels per panel.
6. **One migration.** All rows go in one migration, `ZeroSixStock`, after 0.5.0's. Nothing seeded before changes, except `wall-screw` as Req 4 says (a correction is a new row and a retired old row, as ReferenceSeed says).
7. **API.** Stock rows in the reference data gain `glazing`, and shopping list lines gain the unit `ft`; `priceEach` is null on a line with no price (Req 3). The OpenAPI document and the generated client follow. The build may make the small change this needs in `web/src/app/shopping/` and the plan page's shopping list: a line with no price shows its feet and links, no price box and no line total, and adds nothing to the estimate.
8. Not in this change: pressure-treated sizes other than the 2x4, metal or composite stock, the 0.8 and 0.9 plans' materials, and any plan's quantities.

## Assumptions
- The three plans' ST-02 cards list their hardware by these codes (Req 3).

## Acceptance criteria
1. **CR-37.AC1** Given a fresh database, when migrations run, then every row in Req 1 to 3 exists with both store links and a price, and `foam-weatherstrip` has both links and no price.
2. **CR-37.AC2** Given a database at 0.5.0, when the migration runs, then every earlier row is unchanged except `wall-screw`'s two searches and checked date, and the new rows are added.
3. **CR-37.AC3** Given `poly-corrugated-6ft` and `poly-corrugated-8ft`, then each is a `sheet` 26 wide and 0.5 thick, 72 and 96 long, with `glazing` true; `birch-plywood-3-4` is a sheet 0.71875 thick, `mdf-3-4` 0.75 and `laminate` 0.0625; every other stock row has `glazing` false.
4. **CR-37.AC4** Given the tote wall's default build, then its shopping list and total are unchanged.
5. **CR-37.AC5** Given the committed OpenAPI document, then it describes `glazing`, the unit `ft` and a `priceEach` that can be null, and the generated client compiles.
6. **CR-37.AC6** Given a test plan that needs 18 ft of `foam-weatherstrip`, then its shopping line says 18, unit `ft`, with store links and no price, the estimate leaves it out, and the page shows the line with no price box. A test plan with any other unpriced item still fails, naming it.

## Questions
(none)

## Implementation notes
**Built**
- Migration `ZeroSixStock`: 11 stock rows and lengths, 14 hardware items, the `glazing` column on `lumber_stock` (default false), and `wall-screw`'s two searches and checked date. EF also scaffolded seven empty `UpdateData` calls for the old stock rows; they were removed by hand.
- **The new prices are estimates from general knowledge. Nobody looked them up on a store page** (web search was not available in the build session), although their checked date reads 2026-12-21. The links are store searches, as in CR-25.
- **No price is stored as 0 cents**, only on `foam-weatherstrip`. A NULL would have needed the column made nullable, and the previous release would fail to read it after a rollback (PE-D18). The API sends `priceEach: null`.
- The shopping list shows a no-price line only for `foam-weatherstrip` listed in `ft`. Any other unpriced item, or the weatherstrip listed by the piece, still fails and is named.
- Display names are plain ASCII (PE-D26): "26 in x 6 ft".
- On the page, a no-price line shows "18 ft" and the store link; the price and total cells are empty.
- The tote wall's recorded responses in `web/src/testing/fixtures/` were re-recorded: they only gain `"glazing": false`.

**Previous image against the migrated database (PE-D18):** it ignores `glazing` and lists none of the new codes, so it runs as before. Its `wall-screw` links use the new search words.

**Not done:** the database tests (`DockerFact`) did not run locally; CI runs them.

**Tests**
- AC1: `CR37_AC1_EveryNewSeedRowHasBothLinksAndAPrice`, `CR37_AC1_AFreshDatabaseHasEveryRow`
- AC2: `CR37_AC2_A050DatabaseKeepsEveryRowExceptTheWallScrewsSearches`
- AC3: `CR37_AC3_OnlyTheRoofPanelsAreGlazingAndTheSheetsHaveTheirRealSizes`
- AC4: `CR37_AC4_TheToteWallsDefaultListAndTotalAreUnchanged`
- AC5: `CR37_AC5_TheOpenApiDocumentDescribesGlazingFeetAndALineWithNoPrice`, plus the web build
- AC6: `CR37_AC6_TheWeatherstripShowsTheFeetNeededWithLinksAndNoPrice`, `CR37_AC6_AnyOtherUnpricedItemFailsNamingIt`, and `CR37_AC6` in `web/e2e/shopping.spec.ts` (phone and desktop)

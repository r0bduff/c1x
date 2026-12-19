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
- **ST-07**'s reference tables gain new stock rows (boards, three wood sheets and one glazing sheet) and their lengths; **CR-25**'s hardware table gains new items. All additive, in one migration (PE-D12: released rows are never edited).
- Stock rows gain **`Glazing`** (bool, default false). It marks a clear sheet the viewer draws see-through (CR-30's `Clear` look) and the sheet layout lays out like any sheet.

## Already built, kept as is
The `2x4`, `2x4-treated` and sheet rows, their prices, the `screw-3in`, `screw-2-5in` and `wall-screw` items, the store-search links and the price-guess dates. The power wall's stud screw and the workbench's 3 1/2 in frame and foot screws are the same item as `wall-screw` (PW-D27, TW-D18, FC-D40): both plans use the code `wall-screw`, and no second row is added. `hardboard-1-4` and `screw-3in` stay seeded for the plans that use them; the workbench no longer does (FC-D38, FC-D40).

## Definition of done
This change is complete when every stock id and hardware code the three plans' ST-01 and ST-02 name has a seeded row with a price, the migration applies on an empty database and on the 0.5.0 database, and nothing already seeded changes.

## Verified when
1. On UAT, the reference data endpoint lists `4x4`, `1x2`, `cedar-1x6`, `cedar-2x2`, `cedar-1x2`, `birch-plywood-3-4`, `mdf-3-4`, `laminate` and `polycarbonate-8mm` with prices, and only the polycarbonate row says it is glazing.
2. The tote wall's shopping list and prices are unchanged.

## Requirements
1. **Board stock** (kind `board`, each with 8 ft lengths; real sizes are the trade's dressed sizes):
   | Id | Display name | Actual | Treated | For |
   |---|---|---|---|---|
   | `4x4` | 4x4 (untreated pine) | 3 1/2 × 3 1/2 | no | workbench feet (FC-D25) |
   | `1x2` | 1x2 (untreated pine) | 3/4 × 1 1/2 | no | workbench bands (FC-D25) |
   | `cedar-1x6` | 1x6 cedar | 3/4 × 5 1/2 | no | cold frame front, back and sides |
   | `cedar-2x2` | 2x2 cedar | 1 1/2 × 1 1/2 | no | cold frame posts, rafters and lid frames |
   | `cedar-1x2` | 1x2 cedar | 3/4 × 1 1/2 | no | cold frame lid pulls |
   Cedar is rot-resistant untreated wood, so `Treated` stays false.
2. **Sheet stock** (kind `sheet`, 48 × 96 in, priced per sheet):
   | Id | Display name | Actual thickness | Glazing | For |
   |---|---|---|---|---|
   | `birch-plywood-3-4` | 3/4 birch plywood | 23/32 (0.71875) | no | workbench boxes (FC-D43) |
   | `mdf-3-4` | 3/4 MDF | 3/4 | no | workbench counter and saw shelf (FC-D38) |
   | `laminate` | Plastic laminate | 1/16 (0.0625, nominal; sheets measure about 0.04 to 0.05) | no | workbench counter and saw shelf faces (FC-D39) |
   | `polycarbonate-8mm` | 8 mm twin-wall polycarbonate | 5/16 (0.3125) | yes | cold frame lids |
   `birch-plywood-3-4` is a separate row from `plywood-3-4` because it is a different product with a different price, though the same thickness. **The glazing sheet:** `polycarbonate-8mm`, "8 mm twin-wall polycarbonate", kind `sheet`, clear, actual thickness 0.3125 in (8 mm is 0.315; the trade calls it 5/16), 48 × 96 in, `Glazing` true. Its flutes run along its 96 in length, so panels laid unturned keep the flutes down the slope (EP-Cut-Optimizer ST-02).
3. **Hardware items** (CR-25 shape: code, box size or none, price guess, Home Depot and Lowe's search links). The codes are the ones the plans' ST-02 cards use; a plan card that still names a placeholder code changes to these.
   | Code | What | Sold as | For |
   |---|---|---|---|
   | `wood-glue` | Waterproof wood glue, 8 fl oz | bottle | power wall, workbench, cold frame (one glue suits indoors and out) |
   | `wood-screw-1-5-8in` | #8 × 1 5/8 in wood screws | box of 100 | power wall, workbench |
   | `wood-screw-1-1-4in` | #8 × 1 1/4 in wood screws | box of 100 | power wall, workbench (MDF top, FC-D29) |
   | `wood-screw-2in` | #8 × 2 in flat-head wood screws | box of 100 | workbench |
   | `brad-1-1-4in` | 18 ga × 1 1/4 in brads | box of 1,000 | workbench |
   | `contact-cement` | Contact cement, 1 gallon can | can | workbench laminate (FC-D29: one can per build; a gallon covers both faces of the largest build's two tops and saw shelf) |
   | `saw-bolt` | 5/16 × 3 in hex bolt with two flat washers and a nylon lock nut | piece (priced as the set) | workbench miter saw |
   | `exterior-screw` | #8 × 1 5/8 in exterior screws | box of 100 | cold frame box (FR-D24) |
   | `exterior-screw-3in` | #10 × 3 in exterior screws | box of 50 | cold frame rafters and lid frames (FR-D24) |
   | `exterior-screw-3-4in` | #8 × 3/4 in exterior pan-head screws | box of 100 | cold frame tie plates (FR-D11) |
   | `glazing-screw` | #10 × 1 1/4 in washer-head polycarbonate screws with EPDM washers | box of 50 | cold frame glazing (FR-D8) |
   | `strap-hinge` | 4 in galvanized T-strap hinge, with screws | piece | cold frame lids (FR-D24) |
   | `tie-plate` | Galvanized tie plate, about 3 × 5 in | piece | cold frame hold-down (FR-D11) |
   | `glazing-tape-solid` | Solid polycarbonate end tape | roll | cold frame glazing top edges |
   | `glazing-tape-vented` | Vented polycarbonate end tape | roll | cold frame glazing bottom edges |
   | `foam-weatherstrip` | Closed-cell foam weatherstrip, 3/8 in wide | roll | cold frame lid seal (FR-D11) |
   A row sold by the roll has its box size in feet, the length of the roll priced (for example 17 for a 17 ft roll of weatherstrip); a plan lists it in whole feet (unit `ft`), and the shopping list's box rounding turns those feet into rolls the same way it turns screws into boxes. The cold frame's codes and sizes are confirmed by its ST-02 (EP-Cold-Frame, 2026-12-16).
   The 3 in construction screws (`screw-3in`) and the 3 1/2 in structural screw (`wall-screw`) already exist and aren't added again. The workbench's earlier `hardboard-screw` and `structural-screw-5in` are dropped: no 0.6 plan uses them (FC-D38, FC-D40).
4. **Wall screw searches.** `wall-screw`'s Home Depot and Lowe's searches become "1/4 x 3 1/2 in flat head structural screws", since the power wall needs flat heads and they suit the tote wall too. This is a new price guess in the same migration, as CR-25 allows; its id, box size and price stay.
5. **Prices.** Every new row has a price guess in cents and the date checked, like CR-25: guesses linked to the stores' searches, never quotes. Boards are priced per 8 ft piece and sheets (birch plywood, MDF, laminate, polycarbonate) per 4 × 8 sheet.
6. **One migration.** All rows go in one migration, `ZeroSixStock`, after 0.5.0's. Nothing seeded before changes (a correction is a new row and a retired old row, as ReferenceSeed says).
7. **API.** Stock rows in the reference data gain `glazing`, and shopping list lines gain the unit `ft` for items sold by the roll (Req 3). The OpenAPI document and the generated client follow.
8. Not in this change: pressure-treated sizes other than the 2x4, metal or composite stock, the 0.8 and 0.9 plans' materials, and any plan's quantities.

## Assumptions
- The three plans' ST-02 cards list their hardware by these codes (Req 3).

## Acceptance criteria
1. **CR-37.AC1** Given a fresh database, when migrations run, then every row in Req 1 to 3 exists with a price and both store links.
2. **CR-37.AC2** Given a database at 0.5.0, when the migration runs, then every earlier row is unchanged and the new rows are added.
3. **CR-37.AC3** Given `polycarbonate-8mm`, then its kind is `sheet` and `glazing` is true; `birch-plywood-3-4` is a sheet 0.71875 thick, `mdf-3-4` 0.75 and `laminate` 0.0625; every stock row but the polycarbonate has `glazing` false.
4. **CR-37.AC4** Given the tote wall's default build, then its shopping list and total are unchanged.
5. **CR-37.AC5** Given the committed OpenAPI document, then it describes `glazing` and the generated client compiles.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

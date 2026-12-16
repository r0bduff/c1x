# CR-37: Stock and price rows for the 0.6 plans

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-07 reference data, CR-23 sheet stock, CR-25 prices) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | CR-25 (price rows and store links) |
| Design refs | 0.6.0 dev review (2026-12-16, B: "new materials have no price rows", one seed card for all three plans; A: the cold frame's outdoor materials move from 0.9); FC-D25 (`4x4` and `1x2` in 8 ft lengths, #8 wood screws, saw bolts); PW-D26, PW-D27 (glue, #8 × 1 5/8 and 1 1/4 in wood screws, stud screws; codes from the power wall's own card, 2026-12-16); the plan threads' lists (2026-12-16: power wall PR #379, workbench PR #387, cold frame PR #383 and `c1x-research/cold-frame/engine-needs.md`); `Plans.Data/Reference/ReferenceSeed.cs` |

## Intent
To seed, in one migration, every board, sheet and bought item the power tool wall, the file cabinet workbench and the cold frame list, with a price guess and store links, so their shopping lists and cutting diagrams work the day their generators merge, because today the catalogue holds only 2x4s, five sheets and three screws.

## What changes
- **ST-07**'s reference tables gain new stock rows (boards and one glazing sheet) and their lengths; **CR-25**'s hardware table gains new items. All additive, in one migration (PE-D12: released rows are never edited).
- Stock rows gain **`Glazing`** (bool, default false). It marks a clear sheet the viewer draws see-through (CR-30's `Clear` look) and the sheet layout lays out like any sheet.

## Already built, kept as is
The `2x4`, `2x4-treated` and sheet rows, their prices, the `screw-3in`, `screw-2-5in` and `wall-screw` items, the store-search links and the price-guess dates. The power wall's stud screw is the same item as `wall-screw` (PW-D27, TW-D18): the plan uses the code `wall-screw`, and no second row is added.

## Definition of done
This change is complete when every stock id and hardware code the three plans' ST-01 and ST-02 name has a seeded row with a price, the migration applies on an empty database and on the 0.5.0 database, and nothing already seeded changes.

## Verified when
1. On UAT, the reference data endpoint lists `4x4`, `1x2`, `1x6-cedar`, `2x2-cedar`, `1x2-cedar` and `polycarbonate-8mm` with prices, and the polycarbonate row says it is glazing.
2. The tote wall's shopping list and prices are unchanged.

## Requirements
1. **Board stock** (kind `board`, each with 8 ft lengths; real sizes are the trade's dressed sizes):
   | Id | Display name | Actual | Treated | For |
   |---|---|---|---|---|
   | `4x4` | 4x4 (untreated pine) | 3 1/2 × 3 1/2 | no | workbench feet (FC-D25) |
   | `1x2` | 1x2 (untreated pine) | 3/4 × 1 1/2 | no | workbench bands (FC-D25) |
   | `1x6-cedar` | 1x6 cedar | 3/4 × 5 1/2 | no | cold frame front, back and sides |
   | `2x2-cedar` | 2x2 cedar | 1 1/2 × 1 1/2 | no | cold frame posts, rafters and lid frames |
   | `1x2-cedar` | 1x2 cedar | 3/4 × 1 1/2 | no | cold frame lid pulls |
   Cedar is rot-resistant untreated wood, so `Treated` stays false.
2. **Glazing sheet.** `polycarbonate-8mm`, "8 mm twin-wall polycarbonate", kind `sheet`, clear, actual thickness 0.3125 in (8 mm is 0.315; the trade calls it 5/16), 48 × 96 in, `Glazing` true. Its flutes run along its 96 in length, so panels laid unturned keep the flutes down the slope (EP-Cut-Optimizer ST-02).
3. **Hardware items** (CR-25 shape: code, box size or none, price guess, Home Depot and Lowe's search links). The codes are the ones the plans' ST-02 cards use; a plan card that still names a placeholder code changes to these.
   | Code | What | Sold as | For |
   |---|---|---|---|
   | `wood-glue` | Wood glue, 8 fl oz | bottle | power wall, workbench |
   | `wood-screw-1-5-8in` | #8 × 1 5/8 in wood screws | box of 100 | power wall, workbench |
   | `wood-screw-1-1-4in` | #8 × 1 1/4 in wood screws | box of 100 | power wall |
   | `wood-screw-2in` | #8 × 2 in wood screws | box of 100 | workbench |
   | `wood-screw-1in` | #6 × 1 in flat-head wood screws | box of 100 | workbench (hardboard top, FC-D23) |
   | `structural-screw-1-4x5in` | 1/4 × 5 in structural wood screws | box of 25 | workbench |
   | `brad-18ga-1-1-4in` | 18 ga × 1 1/4 in brad nails | box of 1,000 | workbench |
   | `bolt-5-16x3in` | 5/16 × 3 in hex bolts | piece | workbench miter saw |
   | `washer-5-16in` | 5/16 in flat washers | piece | workbench miter saw |
   | `locknut-5-16in` | 5/16 in nylon lock nuts | piece | workbench miter saw |
   | `exterior-wood-glue` | Exterior wood glue, 8 fl oz | bottle | cold frame |
   | `ext-screw-1-1-4in` | 1 1/4 in exterior wood screws | box of 100 | cold frame |
   | `ext-screw-1-5-8in` | 1 5/8 in exterior wood screws | box of 100 | cold frame |
   | `ext-screw-2-1-2in` | 2 1/2 in exterior wood screws | box of 100 | cold frame |
   | `ext-screw-3in` | 3 in exterior wood screws | box of 100 | cold frame |
   | `poly-screw-10x1-1-4in` | #10 × 1 1/4 in washer-head polycarbonate screws with EPDM washers | box of 50 | cold frame glazing |
   | `t-hinge-4in` | 4 in galvanized T-strap hinge | piece | cold frame lids |
   | `tie-plate-3x5in` | Galvanized tie plate, about 3 × 5 in | piece | cold frame lid joints |
   | `end-tape-solid-8mm` | Solid end tape for 8 mm polycarbonate | roll | cold frame glazing, top edge |
   | `end-tape-vented-8mm` | Vented end tape for 8 mm polycarbonate | roll | cold frame glazing, bottom edge |
   | `weatherstrip-3-8in` | Closed-cell foam weatherstrip, 3/8 in wide | roll | cold frame lid seal |
   The 3 in construction screws (`screw-3in`) and the stud screw (`wall-screw`) already exist and aren't added again.
4. **Wall screw searches.** `wall-screw`'s Home Depot and Lowe's searches become "1/4 x 3 1/2 in flat head structural screws", since the power wall needs flat heads and they suit the tote wall too. This is a new price guess in the same migration, as CR-25 allows; its id, box size and price stay.
5. **Prices.** Every new row has a price guess in cents and the date checked, like CR-25: guesses linked to the stores' searches, never quotes. Cedar and polycarbonate are priced per piece at 8 ft and per 4 × 8 sheet.
6. **One migration.** All rows go in one migration, `ZeroSixStock`, after 0.5.0's. Nothing seeded before changes (a correction is a new row and a retired old row, as ReferenceSeed says).
7. **API.** Stock rows in the reference data gain `glazing`. The OpenAPI document and the generated client follow.
8. Not in this change: pressure-treated sizes other than the 2x4, metal or composite stock, the 0.8 and 0.9 plans' materials, and any plan's quantities.

## Assumptions
- The three plans' ST-02 cards list their hardware by these codes (Req 3).

## Acceptance criteria
1. **CR-37.AC1** Given a fresh database, when migrations run, then every row in Req 1 to 3 exists with a price and both store links.
2. **CR-37.AC2** Given a database at 0.5.0, when the migration runs, then every earlier row is unchanged and the new rows are added.
3. **CR-37.AC3** Given `polycarbonate-8mm`, then its kind is `sheet` and `glazing` is true; every other stock row has `glazing` false.
4. **CR-37.AC4** Given the tote wall's default build, then its shopping list and total are unchanged.
5. **CR-37.AC5** Given the committed OpenAPI document, then it describes `glazing` and the generated client compiles.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

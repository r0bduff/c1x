# CR-04: Built and tested, at full price

| Field | Value |
|---|---|
| Epic | EP-File-Cabinet-Workbench |
| Type | Change request (→ ST-01) |
| Agent | Back end |
| Size | XS |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | FC-D57; EP-Plan-Engine CR-33 Req 2 (build state is a reviewed code change in the plan's identity); Robert, 2026-12-15 (half off until his own build or 5 customer builds) |

## Intent
To mark the file cabinet workbench as built and tested, so it sells at its full $15 with the "Built and tested" badge, because Robert has built this bench himself and the 0.6 UAT build shows it at the first-build half price of $7.50.

## What changes
- **ST-01** (its implementation note, from CR-33 Req 9) set the workbench's build state to first build, so the price charged now was $7.50. It is now built and tested: the price charged now is $15.00 and the plan detail sends no price notes.

## Already built, kept as is
The half-off rule itself (CR-33), every other plan's build state, the buy panel, the cards and checkout, which all read the price from the catalog.

## Definition of done
This change is complete when the workbench is listed, shown and charged at $15.00 as built and tested, and the half-off price still works for plans Robert hasn't built.

## Verified when
1. On UAT, the workbench's card and plan page show $15.00 with no "first build" or half-off line.
2. The plan page's buy button reads "Buy the plan · $15.00".
3. The power tool wall and the cold frame still show their first-build prices.

## Requirements
1. `FileCabinetWorkbenchV1.Identity.Build` is `PlanBuild.BuiltAndTested`.
2. The API's list and detail for the workbench give `build: builtAndTested`, `priceCents` 1500, `priceNowCents` 1500 and empty `priceNotes` (CR-33 Req 4, 5).
3. Tests that expected the workbench at 750 cents are updated; a new API test pins Req 2. Web tests that use recorded first-build plans keep them (they test the half-off display, not this plan).
4. Not in this change: any other plan's build state, the price itself, a "built N times" count.

## Assumptions
- EP-Plan-Engine CR-33 and EP-Paid-Plans' checkout read `PriceNowCents` (they do in `release/0.6.0`).

## Acceptance criteria
1. **CR-04.AC1** Given the plans list and the workbench detail, then the workbench has `build` `builtAndTested`, `priceCents` 1500 and `priceNowCents` 1500, and `priceNotes` is empty.
2. **CR-04.AC2** Given a checkout started for the workbench (with the checkout tests' fake payment client), then the amount it asks for is 1500 cents.
3. **CR-04.AC3** Given the power tool wall and the cold frame (where registered), then their build state and prices are unchanged.

## Questions
(none)

## Implementation notes
The workbench identity now marks the plan as built and tested. The catalog and checkout use the existing pricing rule to return and charge $15.00, and the detail returns an empty price note list.

- AC1 uses `CR04_AC1_TheListAndDetailShowTheBuiltAndTestedWorkbenchAtFullPrice` against the registered plan.
- AC2 uses `CR04_AC2_WorkbenchCheckoutAsksStripeForFullPrice` with the fake Stripe client.
- AC3 uses `CR04_AC3_ThePowerToolWallKeepsItsFirstBuildPrice` against the wall's announced plan identity. The wall has no public catalog entry yet, and the cold frame has no registration in this release branch.

The visual checks on the UAT card, plan page and buy button are pending deployment.

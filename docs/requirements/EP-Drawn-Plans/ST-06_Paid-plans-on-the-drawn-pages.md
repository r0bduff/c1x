# ST-06: A paid plan on the drawn pages

| Field | Value |
|---|---|
| Epic | EP-Drawn-Plans |
| Type | Story (extends ST-02 and ST-03) |
| Agent | Front end |
| Size | M |
| Release | 0.7.0 |
| Status | Built first, written after (#566); tracked on the board |
| Depends on | ST-02, ST-03, ST-04, ST-05 |
| Design refs | FC-D62, PE-D40 (`free` pictures), EP-Paid-Plans PA-D4 (the lock); the redesign mockup's workbench plan and build boards |

## Intent
To show a paid plan on the drawn pages without giving its cut list away before purchase, and to draw sheet goods, tools and close-ups on its build page, so the file cabinet workbench can move to the new pages.

## Definition of done
This story is complete when an unpaid workbench shows its overall sizes, letters, counts, price and shopping list and never a part's size, and a purchased one shows every size, the PDF and Start building.

## Verified when
1. On UAT, an unpaid workbench plan page shows the overall sizes, the parts' letters and counts, the price and the shopping list, and no part's size anywhere.
2. "Watch it build" before purchase plays only the base frame and feet.
3. After a test purchase, the same page shows every size, the PDF and Start building, and the build page shows the sheet layouts, the tools in the pictures and the close-ups.

## Requirements
1. **Before paying** (FC-D62): the overall sizes, the parts' letters and counts, the shopping list and the buy button; never a part's size. "Watch it build" plays only the steps the engine marks `free`.
2. **After paying:** the same page with every size, the PDF and Start building.
3. **The build page** draws sheet layouts from each part's place (`SheetPart.At`, ST-04), the tools in the pictures (ST-05), and close-ups with their words on their own page.
4. **Letters** stay clear of measurements in the pictures.
5. Not in this story: the lock itself (EP-Paid-Plans ST-01) and the checkout (EP-Paid-Plans ST-02), which are unchanged.

## Assumptions
- The server sends an unpaid plan no part sizes and only `free` pictures (EP-Paid-Plans ST-01, ST-01 here).

## Acceptance criteria
1. **ST-06.AC1** Given an unpaid paid plan, then the page shows its overall sizes, letters and price, and never a part's size.
2. **ST-06.AC2** Given an unpaid paid plan, then "Watch it build" plays only its `free` steps.
3. **ST-06.AC3** Given a purchased plan, then every size, the PDF and Start building show.
4. **ST-06.AC4** Given a step on a sheet, then its layout is drawn from each part's place.

## Questions
(none)

## Implementation notes
Built in #566, before this story was written. Checks: `drawn-plan.spec.ts` ("PE40 a paid plan shows its overall sizes, letters and price, never a part's…": AC1), `FileCabinetWorkbenchV2Tests.BeforeItIsPurchasedOnlyTheBasesPicturesShow` (AC2), `FileCabinetWorkbenchApiTests` (AC3), `sheet-rows.spec.ts` and `step-poses.spec.ts` (AC4). Looked at all 42 workbench steps on phone and desktop, and at boxes of 1 and 6 and a 24" saw station.

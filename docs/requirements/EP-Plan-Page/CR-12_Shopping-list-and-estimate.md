# CR-12: Shopping list and estimate

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Change request (→ ST-07, CR-09) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | M |
| Depends on | EP-Site-Shell CR-13 (draft sections, until EP-Plan-Engine CR-25 lands) |
| Design refs | `docs/design/revised/Plan.dc.html` and `PlanPhone.dc.html`: "Shopping list" and the "Your estimate" bar; design system: Segmented, tables, the estimate bar; release plan item 16; PP-D14, PP-D15 |

## Intent
To show the build's shopping list with a best-guess price on every line, prices the user can change, a Home Depot or Lowe's link per line and a running estimate, so the user can see what to buy and what it will roughly cost for their size, because a plan sized to your space should also tell you what to bring home, and Robert wants editable guesses instead of claimed prices.

## What changes
- **ST-07** built a "coming soon" outline of this list; **CR-09** took it out. The real list arrives here, drawn from the configure response's `shopping` (EP-Plan-Engine CR-25).
- **New:** the "Your estimate" bar from the board, with "Start building →" (same link as CR-10).

## Definition of done
This change is complete when the plan page shows the shopping list in the board's layout from the server's `shopping`, the visitor can switch stores and change any price, the estimate follows their prices, and the list hides when the build fails.

## Verified when
1. On UAT, the tote wall's list matches the board at phone and desktop size, with a "Sample" tag until CR-25 lands and without it after.
2. Switching to Lowe's changes every link to the Lowe's one; changing a price updates its line total, the estimate, the bar and At a glance's Cost.
3. Making the build fail (an input out of range) replaces the list with "Fix the problem under Size your … to see this list."

## Requirements
1. **Store switch.** A Segmented control, "Home Depot" and "Lowe's", above the table. The choice is kept in the browser (local storage, key `c1x-store`) and applies on every plan page. Default Home Depot.
2. **Groups and lines.** One table per group in `shopping.groups`, titled as sent, with the group's note beside the title. Columns: Qty, Item (with its use under it in the secondary style), Price each, Line total, Store link. On phones each line is a stacked row (item and use, then quantity × price = total, then the link), as `PlanPhone` shows.
3. **Store link.** The line's link for the chosen store, opening in a new tab ("↗", with "(opens in a new tab)" for screen readers). A line with no link for that store shows its first link with the store's name, or nothing.
4. **Editable prices.** Each "Price each" is a small money input (dollars and cents, e.g. 7.50). An edit is kept in the browser (local storage, key `c1x-prices`, by line `id`), applies on every plan page that has that line, and can be set to 0 ("I have it"). A "Reset prices" link restores the server's guesses. The note under the table reads: "Prices are our guesses. Change any to match your store, or set it to 0 if you already have the materials on hand."
5. **Estimate.** Without edits, the estimate is `shopping.estimate`. With edits, it is the sum of quantity × price over the `materials` lines, with the visitor's prices where set. This is the only sum the page makes, and only because the visitor's prices are their own input. Shown as "About $N" (whole dollars, rounded) at the end of the table, in the bar, and in At a glance's Cost cell (CR-10).
6. **Disclosure.** The line "C1X earns a small commission from these store links." shows above the table only when `shopping.affiliate` is true (Robert, 2026-12-14: one line, because it's legally required; and only when it's true).
7. **Estimate bar.** On phones, a bar fixed to the bottom of the screen with "Your estimate", the amount and "Start building →", shown once the visitor scrolls past the model and hidden while the size panel's inputs have focus (so it never covers the keyboard). On desktop it sits at the end of the right column. "Start building →" follows CR-10's rule for when it shows.
8. **Failed build.** When the response is a failure, the tables are replaced by "Fix the problem under {the size panel's heading} to see this list." The bar hides.
9. **Draft.** The whole section is a draft (SS-D18) until `shopping` is in the response; its sample is the board's tote wall list.
10. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800; price inputs are at least 44 px tall and open the number keypad (`inputmode="decimal"`).
11. Not in this change: prices or links worked out in the front end, saving a list to an account, printing (the build guide prints).

## Assumptions
- EP-Plan-Engine CR-25 lands in 0.5.0 with the shape its Requirement 1 gives.
- CR-10 is merged or builds alongside: the Cost cell and "Start building →" are CR-10's; this card fills the Cost value.

## Acceptance criteria
1. **CR-12.AC1** Given a response with `shopping`, then one table per group shows its lines in order with quantity, item, use, price, line total and link.
2. **CR-12.AC2** Given the store switch set to Lowe's, then every line with a `lowes` link links to it, and the choice is still Lowe's after reloading the page.
3. **CR-12.AC3** Given the visitor changes a line's price to 0, then its line total reads $0.00, the estimate drops by that line's former total, and the change is still there after reloading.
4. **CR-12.AC4** Given no edits, then the estimate shown equals `shopping.estimate`, rounded to whole dollars.
5. **CR-12.AC5** Given `affiliate` false, then no disclosure line shows; given true, then it shows once.
6. **CR-12.AC6** Given a failed response, then the tables and the bar are replaced by the fix line.
7. **CR-12.AC7** Given 375 × 812, when the visitor scrolls past the model, then the estimate bar shows at the bottom; when a size input has focus, then it hides.
8. **CR-12.AC8** Given production and no `shopping` in the response, then no shopping list section and no bar show.

## Questions
(none)

## Implementation notes
**Built** (front end)
- `web/src/app/shopping/`: `ShoppingState` (the store and the visitor's prices, kept in `c1x-store` and `c1x-prices`; the estimate sum), and `ShoppingList` (store switch, one table per group, price boxes, the estimate, the commission line, the "Fix the problem under …" line). Phones stack each line (item and use, then quantity × price = total, then the link).
- The plan page (`pages/plan/`) shows the list under both columns on desktop and last on phones, and the estimate bar: fixed to the bottom on phones once the model has scrolled off and hidden while an input in the settings panel has focus; at the end of the right column on desktop.
- `api/models.ts` names `Shopping` and `ShoppingLine`. `SETTINGS_HEADING` is exported by the settings panel so the fix line names its heading.

**Decisions the story left open**
- No sample file (req 9): the generated client already has `shopping` (EP-Plan-Engine CR-25 is merged), so by SS-D18 the sample is deleted. With no `shopping` in the response nothing shows in any environment, which also covers AC8.
- "Start building →" in the bar and the Cost cell in At a glance are **not** built: both belong to CR-10, which isn't merged, and there is no build page route yet. CR-10 adds the link to this bar (`.estimate-bar` in `plan.html`) and reads `ShoppingState.estimateText` for Cost.
- The list runs under both columns on desktop (five columns don't fit the 380 px side column); the bar is the piece in the right column.
- A typed price equal to the server's guess is not kept as an edit. A box that isn't dollars and cents goes back to the current price. "Reset prices" shows only while an edit is on the page.
- The estimate bar is hidden, with the list, while the latest answer fails; the list shows from the last good answer's `shopping`.

**Changes to existing tests**
- `plan.spec.ts` (unit and browser): the button list now includes the two store buttons; CR09_AC2 checks for no greyed outline (the real list is allowed now); the right column is `.column:nth-child(2)` (the list is the last child of `.layout`), also in `figures.spec.ts`.

**Not done**
- Verified-when items on UAT are Robert's.

**Tests that prove each AC**
- AC1–AC6, AC8: `plan.spec.ts` `CR12_AC1` … `CR12_AC8` (and `shopping-state.spec.ts` for price parsing).
- AC7: `plan.spec.ts` `CR12_AC7` (the observer and focus logic) and `e2e/shopping.spec.ts` `CR12_AC7` at phone and desktop (the bar's place, fixed to the bottom, hidden while an input has focus).
- Layout, 44 px targets, no sideways scroll and screenshots at both sizes: `e2e/shopping.spec.ts` (`test-results/shots/{phone,desktop}-plan-shopping.png`, `phone-plan-estimate-bar.png`).

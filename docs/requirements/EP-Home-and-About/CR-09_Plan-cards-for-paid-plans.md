# CR-09: Plan cards for paid plans: prices with cents and first-build badges

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Change request (→ CR-07, ST-06) |
| Agent | Front end |
| Size | S |
| Release | 0.7.0 |
| Depends on | EP-Plan-Engine CR-33 |
| Design refs | Robert, 2026-12-15: first-build plans sell at half off with cents ($7.50); "Built and tested" and "First build" (BUILD-ORDER money notes); design system (price pill, status pill); `docs/design/revised/Home.dc.html` (plan cards) |

## Intent
To show each plan card's price with cents, the full price struck through while a plan sells at its first-build price, and a "First build" badge, so a visitor sees the real price and why it's lower before opening the plan, because the price on the card must match what checkout charges.

## What changes
- **CR-07**'s price pill showed `$` and whole dollars from `price`. It now shows `priceNowCents` as dollars and cents, and the full price struck through beside it when `priceCents` is higher.
- **New:** a shared money formatter in `web/src/app/core/` that every page uses for prices (plan page buy panel, shopping list estimates).
- **New:** a "First build" pill on paid cards whose `build` is `firstBuild`.

## Already built, kept as is
The card's layout, link, 3D still, area, skill and time; the free card's "Free plan" / "Free" pill.

## Definition of done
This change is complete when every paid plan card shows its price with cents from the server, a first-build plan shows the struck full price and the "First build" pill, and every price on the site goes through one formatter.

## Verified when
1. On UAT, the power tool wall's card shows "$5.00", "$10.00" struck through and "First build".
2. The tote wall card still shows "Free plan".

## Requirements
1. **Formatter.** `formatMoney(cents)` → `$7.50`, `$10.00`, `$1,250.00`: always two decimals, US dollars. Every place in `web/` that shows a price uses it, including the plan page's buy panel (EP-Plan-Page CR-14) and the shopping list estimate (CR-12), replacing any local formatting.
2. **Price pill.** Paid cards show `formatMoney(priceNowCents)`. When `priceCents` is higher, the full price follows, struck through, with an accessible label "was {full price}".
3. **First build.** A paid card with `build` `firstBuild` shows a "First build" pill (the design system's status pill) after the price; `builtAndTested` shows nothing (no "Built N times" before 1.0).
4. **Both forms.** Applies to the `plans` and `home` card forms.
5. Not in this change: prices worked out in the browser, bundles, sale prices other than first build.

## Assumptions
- Paid plans are only served on UAT before 1.0, so production shows only the free card.

## Acceptance criteria
1. **CR-09.AC1** Given `priceNowCents` 750 and `priceCents` 1500, then the card shows "$7.50", "$15.00" struck through, and "First build".
2. **CR-09.AC2** Given `priceNowCents` equal to `priceCents` 1000 and `builtAndTested`, then it shows "$10.00" and no badge.
3. **CR-09.AC3** Given `formatMoney`, then 750 → "$7.50", 1000 → "$10.00", 125000 → "$1,250.00".
4. **CR-09.AC4** Given the tote wall, then the card is unchanged.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

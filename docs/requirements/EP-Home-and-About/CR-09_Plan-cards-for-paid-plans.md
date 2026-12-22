# CR-09: Plan cards for paid plans: prices with cents, badges and the Unlock button

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Change request (→ CR-07, ST-06) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 (moved from 0.7.0 with EP-Paid-Plans, PA-D12) |
| Depends on | EP-Plan-Engine CR-33; EP-Paid-Plans ST-01 (`GET /api/v1/me`), ST-03 (the device key) |
| Design refs | Robert, 2026-12-15: first-build plans sell at half off with cents ($7.50), and every plan-card change is this one 0.7 change (release plan items 72, 74, 75); "Built and tested" and "First build" (BUILD-ORDER money notes); design system (price pill, status pill); `docs/design/revised/Home.dc.html` (plan cards) |

## Intent
To show each plan card's price with cents, the full price struck through while a plan sells at its first-build price, a "First build" badge or a "Built and tested" stamp, and an Unlock button on every paid card wherever it shows, so a visitor sees the real price and why it's lower before opening the plan, because the price on the card must match what checkout charges.

## What changes
- **CR-07**'s price pill showed `$` and whole dollars from `price`. It now shows `priceNowCents` as dollars and cents, and the full price struck through beside it when `priceCents` is higher.
- **New:** a shared money formatter in `web/src/app/core/` that every page uses for prices (plan page buy panel, shopping list estimates).
- **New:** a "First build" pill on paid cards whose `build` is `firstBuild`, and a "Built and tested" stamp on those whose `build` is `builtAndTested` (release plan item 75).
- **New:** the paid card's button reads "Unlock · {price}", or "Unlocked" when `GET /api/v1/me` lists the plan for this device (release plan item 72).
- **One card everywhere.** The plan page's More plans (EP-Plan-Page CR-13) and the build page's "Your next build" (EP-Builds-and-Guide ST-02) draw paid plans with the same `PlanCard`, so this change reaches them too.

## Already built, kept as is
The card's layout, link, 3D still (already drawn on paid cards too, so release plan item 74 needs nothing more), area, skill and time; the free card's "Free plan" / "Free" pill and "Plan your build" button.

## Definition of done
This change is complete when every paid plan card shows its price with cents from the server, a first-build plan shows the struck full price and the "First build" pill, a built and tested plan shows its stamp, every paid card's button says Unlock or Unlocked, and every price on the site goes through one formatter.

## Verified when
1. On UAT, the power tool wall's card shows "$5.00", "$10.00" struck through, "First build" and "Unlock · $5.00", on Home, the Plans page and the tote wall page's More plans.
2. After a test purchase of it, its card reads "Unlocked".
3. The tote wall card still shows "Free plan".

## Requirements
1. **Formatter.** `formatMoney(cents)` → `$7.50`, `$10.00`, `$1,250.00`: always two decimals, US dollars. Every place in `web/` that shows a price uses it, including the plan page's buy panel (EP-Plan-Page CR-14) and the shopping list estimate (CR-12), replacing any local formatting.
2. **Price pill.** Paid cards show `formatMoney(priceNowCents)`. When `priceCents` is higher, the full price follows, struck through, with an accessible label "was {full price}".
3. **First build.** A paid card with `build` `firstBuild` shows a "First build" pill (the design system's status pill) after the price; `builtAndTested` shows a "Built and tested" stamp in the same place (the status pill, quiet style). Never both. No "Built N times" count.
4. **Unlock button.** On a paid card the button (today "See the plan") reads "Unlock · {formatMoney(priceNowCents)} →" and the card still opens the plan page, where the buy panel is. When `GET /api/v1/me` lists the plan for this device (EP-Paid-Plans ST-01), it reads "Unlocked →" instead. The card stays one link; the button is its label, not a second link.
5. **Every place a paid card shows.** The `plans` and `home` card forms, the plan page's More plans and the build page's "Your next build". Any of those built without `PlanCard` switches to it here, so a paid plan looks the same everywhere. The header's Plans link has no cards (EP-Site-Shell CR-11).
6. Not in this change: prices worked out in the browser, bundles, sale prices other than first build.

## Assumptions
- Paid plans are only served on UAT before 1.0, so production shows only the free card.

## Acceptance criteria
1. **CR-09.AC1** Given `priceNowCents` 750 and `priceCents` 1500, then the card shows "$7.50", "$15.00" struck through, and "First build".
2. **CR-09.AC2** Given `priceNowCents` equal to `priceCents` 1000 and `builtAndTested`, then it shows "$10.00", nothing struck through, and the "Built and tested" stamp.
3. **CR-09.AC3** Given `formatMoney`, then 750 → "$7.50", 1000 → "$10.00", 125000 → "$1,250.00".
4. **CR-09.AC4** Given the tote wall, then the card is unchanged.
5. **CR-09.AC5** Given a paid plan with `builtAndTested`, then the card shows "Built and tested" and no "First build".
6. **CR-09.AC6** Given a paid plan with `priceNowCents` 500 and not in `/me`, then the button reads "Unlock · $5.00 →"; given `/me` listing the plan, then it reads "Unlocked →".
7. **CR-09.AC7** Given the plan page's More plans and the build page's "Your next build" with a paid plan, then each draws it with the same price, badge and button as the Plans page.

## Questions
(none)

## Implementation notes
Paid cards in Home, Plans, More plans and Your next build share `PlanCard`. They show the server's current price, any higher full price, the plan's build badge and the device's Unlock or Unlocked label in one link. Paid cards on the plan and build pages use the Plans form. The plan page keeps its existing free recommendation tiles. The step player's finished-state list keeps its layout and uses the same formatter.

`formatMoney` in `web/src/app/core/` formats card and buy-panel prices, the shopping list and sticky estimate, and the static dollar amounts in UAT sample copy. The estimate uses the exact cents in the server response or the existing edited total. Sites without a device key show Unlock without asking for ownership. Paid cards share a single `/me` request when a key is present, and refresh after the device key is stored by a purchase.

`plan-cards.spec.ts` covers CR09_AC1–AC6. `e2e/plan-price.spec.ts` covers CR09_AC7 across all card placements, the device-key request and update for CR09_AC6, and the estimates for CR09_AC3 on both phone and desktop. The existing Plan and Build tests cover recommendation order and limits. Browser ownership uses a recorded response shape with a test device key. The real UAT purchase check takes place after deployment.

The desktop browser shard on PR #440 caught a race in `BG_ST07_AC3`. The camera test now waits for the step player to render step two before sampling the camera direction once. This keeps the reduced-motion check tied to the step change.

# CR-33: Prices with cents, first-build pricing and the buy panel's facts

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ CR-24) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 (moved from 0.7.0 with EP-Paid-Plans, PA-D12) |
| Depends on | CR-32 (the wall-hung flag). The paid plan epics come after this change (PE-D34) |
| Design refs | EP-Plan-Page CR-14 (the buy panel drawn in 0.5 reads these fields); Robert, 2026-12-15: plans he hasn't built sell at half off, with cents (e.g. $7.50); a plan goes to full price after his own build or 5 customer builds, whichever comes first; "Built and tested" and "First build" badges. Release plan items 72 and 75 (moved into 0.7 by MAP-to-1.0) |

## Intent
To store each plan's price in cents and say whether it has been built and tested, so the site can sell an untested plan at half price with a "First build" badge and checkout can charge exactly what the card shows, because $7.50 can't be stored in whole dollars and the price must come from one place on the server.

## What changes
- **CR-24** stored `Price` as whole US dollars (1 to 999). It becomes **`PriceCents`**: the full price in cents, 100 to 99,900.
- **New:** `Build`: `FirstBuild` or `BuiltAndTested`. A first-build plan sells at half its full price, rounded to the cent (half a cent rounds up).
- The plans list and plan detail return the full price, the price now charged and the build state, so every page and checkout read the same numbers.
- **New, plan detail:** `priceNotes`, `includes` and `caution`, the fields EP-Plan-Page CR-14 already draws as samples. (Corrections were dropped with the Corrections page, Robert 2026-12-18; PA-D24.)

## Already built, kept as is
`PlanIdentity`, its startup checks, the plans list and detail responses, and the free tote wall's `null` price. Only the price field and the new build state change.

## Definition of done
This change is complete when every paid plan carries its full price in cents and its build state, the API returns the full price, the price charged now and the badge state, and a first-build plan's price charged is exactly half its full price.

## Verified when
1. A $15 first-build test plan lists full price 1500, price now 750 and build `firstBuild`.
2. The same plan marked built and tested lists price now 1500.
3. The tote wall lists no price and build `builtAndTested`.

## Requirements
1. **Price.** `PriceCents`: whole cents, 100 to 99,900, required for a paid plan and absent for a free one (the startup check refuses anything else, as CR-24's did). The catalog's paid plans: power tool and battery wall 1000, file cabinet workbench 1500 (Robert's prices), and the cold frame at the price EP-Cold-Frame sets; later plans (the fold-down bench in 0.8) set theirs in their own epics.
2. **Build state.** `Build` is `FirstBuild` (Robert hasn't built it and fewer than 5 customers have) or `BuiltAndTested`. Required on every plan. The tote wall is `BuiltAndTested`. Changing it is a reviewed code change in the plan's identity; Robert counts customer builds himself until a share page exists (after 1.0).
3. **Price now.** `PriceNowCents` = `PriceCents` for `BuiltAndTested`; for `FirstBuild`, half of it, rounded to the nearest cent with half a cent rounded up ($15.00 → $7.50, $10.00 → $5.00, $5.00 → $2.50, $9.99 → $5.00). Computed in Plans.Core in one place; nothing else halves a price.
4. **API.** List items and plan detail replace `price` with `priceCents`, `priceNowCents` (both absent for a free plan) and `build` (`firstBuild` or `builtAndTested`). The OpenAPI document and the generated client follow. Every place the web app reads `price` (`web/src/app/plans/plan-card.ts` and the paid plan page from EP-Plan-Page CR-14) switches to `priceNowCents` shown as dollars and cents, so the build stays green; the badge, the struck full price and the shared money formatter come with the plan cards (EP-Home-and-About CR-09).
5. **Price notes.** The plan detail sends `priceNotes`, a list of short lines worked out here, never typed per plan: a first-build plan gets "Half off until the first build is done"; a built and tested plan gets none.
6. **What's in the plan.** A plan may declare `Includes`: a list of `{ figure, text }` ("21", "steps with a picture each"). Figures that depend on the plan's data (step count, part count) are filled from the default build, so they can't go stale. Free plans may leave it empty.
7. **Check first.** A plan may declare `Caution`: `{ title, items }`, up to five short items, for what a builder must check before buying ("Your wall needs studs 16 or 24 in apart"). Every wall-hung plan (CR-32) must declare one; the startup check refuses one without.
8. **One source.** Checkout (EP-Paid-Plans) charges `PriceNowCents` read from the catalog on the server, never a price sent by the browser.
9. **Paid plans (PE-D34).** This change adds the fields and converts the paid plans already registered as announcements to `PriceCents` with `FirstBuild`. It adds no new plan entry. Each paid plan's epic (EP-Power-Wall, EP-File-Cabinet-Workbench, EP-Cold-Frame) adds its price (1000, 1500 and the cold frame's epic price), build state `FirstBuild`, `Includes` and `Caution` when its plan lands.
10. Not in this change: "Built N times" counts and the share page (after 1.0), sale prices other than first-build, bundles (after 1.0), currencies other than US dollars, and the cards that show the badge (EP-Home-and-About CR-09).

## Assumptions
- Each paid plan epic writes its own `Includes` and `Caution`; this change adds the fields and the tote wall's empty values.
- Prices are in US dollars; Stripe shows Canadian buyers their own currency if Managed Payments does that (EP-Paid-Plans).

## Acceptance criteria
1. **CR-33.AC1** Given a test plan with `PriceCents` 1500 and `FirstBuild`, when the list and detail are read, then `priceCents` is 1500, `priceNowCents` is 750 and `build` is `firstBuild`.
2. **CR-33.AC2** Given 999 and `FirstBuild`, then `priceNowCents` is 500.
3. **CR-33.AC3** Given `BuiltAndTested`, then `priceNowCents` equals `priceCents`.
4. **CR-33.AC4** Given a paid plan with no price, a price of 50 or 100,000, or a free plan with a price, then startup fails naming the plan.
5. **CR-33.AC5** Given the tote wall, then it has no `priceCents` or `priceNowCents` and `build` is `builtAndTested`.
6. **CR-33.AC6** Given the committed OpenAPI document, then it describes the new fields, the old `price` is gone and the generated client compiles.
7. **CR-33.AC7** Given a first-build test plan, then `priceNotes` is ["Half off until the first build is done"]; given built and tested, it is empty.
8. **CR-33.AC8** Given a test plan whose `Includes` names the step count, then the figure equals its default build's step count.
9. **CR-33.AC9** Given a wall-hung test plan with no `Caution`, then startup fails naming the plan.

## Questions
(none)

## Implementation notes
**Built.** The catalog holds the full price in cents and calculates the current price in Core. The two existing announcements carry 1,000 and 1,500 cents and are first builds. The tote wall is built and tested. The list and detail omit both price fields for free plans. The web price displays use the cents charged now.

**Buy panel.** The detail supplies the first-build price note, included figures and any caution. A plan can declare a fixed figure or ask for the step or part count. The detail runs the standard default-build pipeline once when it needs those counts. Catalog validation requires a titled caution with one to five items for wall-hung plans.

**Scope.** The paid plan epics supply their own content and register their plans. Checkout will read the current price from the catalog. The plan-card badge and struck full price belong to EP-Home-and-About/CR-09.

**Tests.** `PlanPricingApiTests` covers AC1–AC3, AC5, AC7 and AC8. `AnnouncedPlanTests` covers the AC4 price limits and AC9 startup check. The committed OpenAPI test and Angular build cover AC6. The `plan-price.spec.ts` browser tests check the displayed price at phone and desktop sizes.

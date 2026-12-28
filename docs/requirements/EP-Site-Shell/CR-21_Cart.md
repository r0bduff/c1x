# CR-21: A cart for buying several plans at once

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Change request (→ ST-03 the header, ST-17 Show us your build; EP-Plan-Page CR-14 and EP-Drawn-Plans ST-06 the buy buttons) |
| Agent | Front end |
| Size | M |
| Release | 0.7.0 |
| Depends on | EP-Paid-Plans CR-17 |
| Design refs | SS-D29; `docs/design/mockups/cart.mockup.html` (copy of the design canvas "C1X cart and My plans mockups"): boards "Plans page with My plans and the cart open", "Cart states", "Cart on a phone"; ink look (SS-D27) |

## Intent
To let a visitor put several paid plans in a cart and pay for them in one checkout, so buying more than one plan takes one trip through Stripe and the 50% off code covers the whole order, as "Show us your build" promises.

## What changes
- **Paid plan pages** had a "Buy the plan" button that went straight to Stripe.
- **The header** (ST-03) had no cart.
- **Show us your build** (ST-17) said the code works only for the email on file.

## Already built, kept as is
Prices from the plans list, "Purchased" for owned plans, My plans on the Plans page and its rows, the claim on Plans (EP-Paid-Plans CR-17), the ink look, and the header's links and "Plan your build" button.

## Definition of done
This change is complete when a visitor can add paid plans from their pages, see them in a cart that opens from the top right of the header, check out once, and come back to Plans with every plan they paid for under My plans.

## Verified when
1. On UAT, adding the tool shelf and the workbench from their pages shows the cart button with 2, and the cart lists both with their prices and the total.
2. Check out, pay with a test card and a build code: both lines are 50% off in Stripe, and the return lands on Plans with both under My plans and the cart gone.
3. On a phone, the cart opens as a full screen and closes with its close button.

## Requirements
1. **Add to cart** replaces "Buy the plan" on every paid plan page, old and drawn, wherever that button shows today. Pressing it adds the plan and opens the cart. A plan already in the cart shows "In your cart" in the same place, and pressing it opens the cart. An owned plan shows no button, as today. There is no Buy now (SS-D29).
2. **The cart lives on the device:** local storage key `c1x-cart` holds the plan ids, in the order added, each once. Nothing about the cart goes to the server until checkout. A plan that is owned, no longer in the plans list or not paid drops out the next time the cart is read. If local storage is missing or throws, the cart lasts for the page visit.
3. **The cart button** sits at the far right of the header, after "Plan your build", only while the cart has a plan in it (SS-D29). A round button in the nav bar's tint with a cart icon, and an orange badge with the count. Its label reads "Cart, N plans". On a phone it shows on every page, including where the header hides "Plan your build".
4. **The cart** opens under the button as a dropdown on desktop and as a full screen with a close button on a phone (board "Cart on a phone"). Escape, the close button and a click outside close it, and focus goes back to the button. It shows, top to bottom: "Cart" and the count; one row per plan with its small picture, name, "Remove", and its price now, with the full price struck through and "New project 50% off" while it sells at the new project price; then "Total" with the sum of the prices now; the line "Have a 50% off code? You'll enter it at checkout."; an orange "Check out" button; and "Your plans open on this device once you've paid, and we email you a link to each one." Removing the last plan closes the cart and the button goes away.
5. **Check out** posts the cart's ids to `POST /api/v1/checkout` (EP-Paid-Plans CR-17) and goes to the address it answers. While waiting the button reads "Opening checkout…" and is disabled. A 409 or 404 takes the plans it names out of the cart and says so in one line in the cart; any other failure says "The checkout didn't open. Try again in a moment." and keeps the cart.
6. **Coming back:** when Plans claims a purchase (EP-Paid-Plans CR-17 Req 8), the claimed plans leave the cart.
7. **Plan cards** on Plans and Home show an "In your cart" tag, in the ink color, where the "New project 50% off" tag sits, for a plan in the cart. A plan in the cart that sells at the new project price shows "In your cart" in its place.
8. **Show us your build:** in the hint under "Send my build", take out the sentence "Your 50% off discount is not shareable, it only applies to the email you have on file." The rest of that paragraph and the other hints stay word for word.
9. Not in this change: packs, bundles, "buy 2, get 1 free" or any other deal (SS-D29), a cart page of its own, quantities, saving the cart on the server, and a code box on the site (codes go in at Stripe).

## Assumptions
- The plans list carries each plan's `priceNowCents`, `priceCents`, build state and picture, as the plan cards use today.

## Acceptance criteria
1. **CR-21.AC1** Given an unowned paid plan, then its page shows "Add to cart" and no "Buy the plan"; pressing it adds the plan to `c1x-cart` and opens the cart.
2. **CR-21.AC2** Given a plan already in the cart, then its page shows "In your cart", and pressing it opens the cart without adding it twice.
3. **CR-21.AC3** Given an empty cart, then the header shows no cart button; given two plans, it shows the button with 2 at the far right.
4. **CR-21.AC4** Given two plans, one at the new project price, then the cart lists both with their prices now, the struck full price on the second, and the total of the prices now.
5. **CR-21.AC5** Given the cart open, then Escape and a click outside close it and focus returns to the button.
6. **CR-21.AC6** Given the last plan removed, then the cart closes and the button goes away.
7. **CR-21.AC7** Given Check out, then the cart's ids are posted in order; given a 409 naming one, that plan leaves the cart and the line says so.
8. **CR-21.AC8** Given Plans opened with a `session_id` whose claim answers two plans in the cart, then both leave the cart.
9. **CR-21.AC9** Given a plan in the cart that is owned, missing from the plans list or free, then it drops out when the cart is read.
10. **CR-21.AC10** Given a phone-width screen, then the cart opens full screen with a close button.
11. **CR-21.AC11** Given the Show us your build page, then its hints don't say the code only applies to the email on file, and the other sentences are unchanged.

## Questions
(none)

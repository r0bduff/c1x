# CR-17: One checkout for several plans

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Change request (→ ST-02, ST-03, ST-04) |
| Agent | Back end (plus, in the web app, the buy buttons' call and the claim moving to Plans) |
| Size | M |
| Release | 0.7.0 |
| Depends on | CR-15 |
| Design refs | PA-D33; EP-Site-Shell SS-D29, CR-21 (the cart that calls this); `docs/design/mockups/cart.mockup.html` (copy of the design canvas "C1X cart and My plans mockups") |

## Intent
To let a buyer pay for several plans in one checkout, so the cart (EP-Site-Shell CR-21) has something to call and the "Show us your build" promise holds: one 50% off code covers the whole order, however many plans are in it.

## What changes
- **Checkout** (ST-02) sold one plan per Stripe session, at `POST /api/v1/plans/{id}/checkout`, and came back to that plan's page.
- **The webhook** (ST-02) recorded one purchase per session, read from `metadata.planId`.
- **Claim** (ST-03) answered with one plan.
- **The purchase email** (ST-04) named one plan.

## Already built, kept as is
The lock and what it withholds (ST-01, PA-D1), prices only from the server (PA-D6), Managed Payments with promotion codes allowed (PA-D7), the tax code, emailed links and confirm (PA-D14, PA-D15), a device key per device (PA-D17), paying opens only what was bought (PA-D25), slow payments open at once (CR-15, PA-D28), full refunds revoke and partial ones don't (PA-D9), and the build code's coupon (EP-Site-Shell ST-18).

## Definition of done
This change is complete when one checkout can sell one to all of the paid plans, each plan bought is its own purchase under one order number, and the buyer's device opens every plan in the order on return.

## Verified when
1. On UAT, a checkout with two paid plans shows both as lines in Stripe's page, and a build code takes 50% off both.
2. After paying, Plans opens with both under My plans, and Mailpit has one email with an Open button for each plan.
3. A full refund of that order in the Stripe test dashboard locks both plans again.

## Requirements
1. **The endpoint:** `POST /api/v1/checkout` takes `{ "plans": ["power-wall", "file-cabinet-workbench"] }`, one to as many plan ids as the catalog has, each once. It replaces `POST /api/v1/plans/{id}/checkout`, which is removed. Same device key, rate limit and answers as today: 200 with the checkout address, 400 for an empty list, a repeated id or more ids than the catalog has, 404 naming the first id that isn't a released paid plan, 409 naming the plans this device already owns, 502 and 503 as today.
2. **The session:** one Stripe Checkout Session with one line item per plan, in the order sent: quantity 1, the catalog's `PriceNowCents`, the plan's name, today's tax code. `metadata[plans]` holds the ids, comma separated (Stripe's 500-character limit covers all 14). Promotion codes stay allowed, so a percent-off code applies to every line (Stripe's default).
3. **Where it comes back:** success goes to `/plans?session_id={CHECKOUT_SESSION_ID}`, cancel to `/plans`. The plan page's address query no longer goes to Stripe (it only rebuilt the return address).
4. **Recording:** `checkout.session.completed` (and `async_payment_succeeded`) records one purchase per plan in `metadata[plans]`. They share the session id and one order number (PA-D11), and each keeps the amount Stripe charged for its line after any discount (the session's line items). Each purchase gets its own emailed link (PA-D14). Recording twice records nothing new, as today. A session with only today's `metadata[planId]` (from before this change) still records its one plan.
5. **Claim** answers with every open purchase of the session: `{ "orderNumber", "plans": ["…"], "deviceKey"? }`, and grants each one to the device, as today's single grant does. The 24-hour window and the 202 while Stripe hasn't called yet stay.
6. **Failed slow payment and refund** act on every purchase of the session: a failed payment closes them all and sends one email for the order; a full refund revokes them all. A partial refund still revokes nothing (PA-D9).
7. **The purchase email:** one per order. Subject "Your plans from Cut Once" when it has more than one plan, today's subject for one. Heading "Your plans are ready" for more than one. One row per plan with its name and an Open button to its own link, then today's paragraphs (keep, receipt and statement name). One plan reads exactly as today.
8. **The web app:** the two buy buttons (the plan page and the drawn plan page) call the new endpoint with their one plan until EP-Site-Shell CR-21 swaps them for Add to cart. The claim moves from the plan pages to Plans: Plans with `?session_id=` claims, tries again while the answer is 202, keeps the device key it's given, shows the claimed plans under My plans and removes `session_id` from the address. The plan pages no longer claim. Regenerate the OpenAPI document and the TypeScript client.
9. Not in this change: the cart itself (EP-Site-Shell CR-21), packs, bundles or deals of any kind (SS-D29), and refunding one plan out of an order on its own.

## Assumptions
- Stripe Checkout with Managed Payments takes several `price_data` line items in one session, each with its own tax code. If Verified 1 shows otherwise, stop and tell Robert.
- A 50% percent-off coupon with no `applies_to` discounts every line item.

## Acceptance criteria
1. **CR-17.AC1** Given two released paid plans the device doesn't own, then checkout sends Stripe one session with two line items at their `PriceNowCents` and `metadata[plans]` naming both (with the checkout tests' fake Stripe client).
2. **CR-17.AC2** Given a list with an unknown, free or unreleased plan, then 404 names it and nothing goes to Stripe.
3. **CR-17.AC3** Given a list with a plan the device owns, then 409 names it and nothing goes to Stripe.
4. **CR-17.AC4** Given an empty list or a repeated id, then 400.
5. **CR-17.AC5** Given a completed session for two plans, then two purchases are recorded with one order number and their own line amounts, and a repeat of the event records nothing.
6. **CR-17.AC6** Given that session, then claim grants both to the device and answers with both plan ids.
7. **CR-17.AC7** Given a full refund of that session's charge, then both purchases are revoked; given a partial refund, neither is.
8. **CR-17.AC8** Given a failed slow payment for that session, then both close and one email goes out.
9. **CR-17.AC9** Given that session, then one purchase email goes out with an Open button per plan; given a one-plan session, the email reads as today.
10. **CR-17.AC10** Given a session with only `metadata[planId]`, then its one plan is recorded as before.
11. **CR-17.AC11** Given Plans opened with a `session_id` whose claim answers two plans, then both show under My plans and `session_id` leaves the address.

## Questions
(none)

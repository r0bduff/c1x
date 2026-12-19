# ST-02: Checkout and the Stripe webhook

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | ST-01, ST-04, ST-07; EP-Plan-Engine CR-33; Robert's Stripe set-up (epic) |
| Design refs | PA-D6, PA-D7, PA-D9, PA-D12, PA-D24; boards `PowerToolWall`, `Workbench`, `ColdFrame` (the buy button and its Stripe and refund note), `UnlockEmail`; `docs/deployment.md` |

## Intent
To start a Stripe checkout at the price the server sets, record the purchase when Stripe says it's paid, and let the buyer's own device open the plan the moment they're back, so paying lands straight in the plan, because the money and the unlock have to agree and only Stripe's signed message proves a payment.

## What changes
- **New:** `POST /api/v1/plans/{id}/checkout`, `POST /api/v1/stripe/webhook`, `POST /api/v1/purchases/claim`.
- **New settings:** `STRIPE_SECRET_KEY`, `STRIPE_WEBHOOK_SECRET`, `SITE_URL` (names as Robert set them in both VM `.env` files, epic), in `docs/deployment.md` and `deploy/docker-compose.yml`.
- The Dec 15 version returned to an `/unlocked` page and claimed an unlock token; it now returns to the plan page and the claim joins the device to the buyer (PA-D17, PA-D24).

## Already built, kept as is
People, devices, purchases and the lock (ST-01), links (ST-07), email (ST-04), catalog prices (CR-33). No card data touches our server.

## Definition of done
This change is complete when a paid plan's checkout returns a Stripe hosted checkout address for the catalog price, a signed paid event records one purchase however often it arrives and emails the buyer their link, the buyer's device owns the plan on return, and a full refund takes it away, all proven against Stripe test mode.

## Verified when
1. In Stripe test mode, checking out the power tool wall charges its price now (first-build price) and records one purchase.
2. Back on the plan page, the paying browser owns the plan, and the purchase email is in Mailpit.
3. A full refund in the Stripe test dashboard makes the plan locked again on that browser.

## Requirements
1. **Managed Payments, checked** (Stripe set-up thread, 2026-12-19, against docs.stripe.com/payments/managed-payments/update-checkout): sessions use inline products, so no dashboard products are needed. The session sets `managed_payments.enabled=true` and `mode=payment`, uses Stripe API version `2025-03-31.basil` or later, and each line item uses `price_data` with `product_data` carrying an eligible `tax_code` from Stripe's Managed Payments list. The agent proposes the code (one for every plan, digital plans are the same kind of good) and Robert confirms it in review. If the SDK or docs differ from this when the card is built, the agent stops and reports.
2. **Checkout.** `POST /api/v1/plans/{id}/checkout` with `{ query }` (the plan page's address query) and the device key if any. For a released paid plan it creates a Checkout Session through Managed Payments: one line item, `price_data.product_data` named "{plan name}" with the tax code from Req 1, at the catalog's `PriceNowCents` in USD (never a price from the request, PA-D6), promotion codes allowed, email collected by Stripe, metadata `planId` and `query`, success address `{SITE_URL}/{id}?{query}&session_id={CHECKOUT_SESSION_ID}` (the plan page's route is `/:planId`), cancel address the plan page with the query. Answers `{ url }`. Free, unreleased or already-owned plans answer 404 or 409 (owned). Limit 10 a minute per network address.
3. **Webhook.** `POST /api/v1/stripe/webhook` verifies Stripe's signature and answers 400 when it fails. On `checkout.session.completed` with payment status `paid`: find or create the person for Stripe's customer email (ST-01), record a purchase keyed by the session id (a repeated event changes nothing), issue a link (ST-07) and queue the purchase email (ST-04). On `charge.refunded` for the whole amount: mark the purchase refunded and revoke its links (PA-D9); a partial refund changes nothing. Other events answer 200 and do nothing. Answers within 2 s.
4. **Claim.** `POST /api/v1/purchases/claim` with `{ sessionId }` and the device key if any: when a purchase with that session id exists and is under 24 hours old, the device (new if none) is joined to the purchase's person and the answer is `{ planId, orderNumber, deviceKey? }`. A session Stripe hasn't confirmed yet answers 202 so the page can retry; anything else 404. Limit 30 a minute per network address. The webhook may arrive after the buyer is back; 202 covers that.
5. **Environments.** UAT uses Stripe test keys, production live keys, both from the environment; with no key set, checkout answers 503 and the health check still passes. With no `STRIPE_WEBHOOK_SECRET`, the webhook answers 503 and records nothing. (On 2026-12-19 the live secret key and both webhook secrets are still empty; the webhook secrets come once the endpoints exist.)
6. **Homelab handoff** in `docs/deployment.md`: Cloudflare Access on UAT needs a bypass for `POST /api/v1/stripe/webhook` only.
7. **Logging.** No email, key, token or Stripe secret logged; purchases logged by order number.
8. Not in this change: the buttons and the plan page's return (ST-03).

## Assumptions
- Stripe Managed Payments supports hosted Checkout Sessions with promotion codes (Req 1; promotion codes still to confirm when built).

## Acceptance criteria
1. **ST-02.AC1** Given a paid test plan at full price 1500 and first build, when checkout is called, then the session's amount is 750 USD, `managed_payments.enabled` is true, the line item carries the tax code, and promotion codes are allowed (Stripe test double).
2. **ST-02.AC2** Given a request body with a price in it, then the session still uses the catalog price.
3. **ST-02.AC3** Given an event with a bad signature, then 400 and no purchase.
4. **ST-02.AC4** Given the same paid event twice, then one purchase and one email.
5. **ST-02.AC5** Given a purchase, when claim is called with its session id within 24 hours from a fresh browser, then a device key comes back and that device owns the plan; after 24 hours, 404.
6. **ST-02.AC6** Given a full refund event, then the purchase is refunded, its links are revoked and the buyer's device no longer owns the plan; given a partial refund, nothing changes.
7. **ST-02.AC7** Given the tote wall or an unreleased plan, then checkout answers 404; given a plan the device owns, 409.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

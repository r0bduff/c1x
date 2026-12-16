# ST-02: Checkout and the Stripe webhook

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | ST-01; EP-Plan-Engine CR-33; Robert's Stripe set-up (epic) |
| Design refs | PA-D6, PA-D7, PA-D9; `PowerToolWall.dc.html` (the buy button and its Stripe and refund text); release plan items 41 to 43; `docs/deployment.md` |

## Intent
To start a Stripe checkout at the price the server sets and record the purchase when Stripe says it's paid, so the buyer gets an unlock token they can use straight away, because the money and the unlock have to agree and only Stripe's signed message proves a payment.

## What changes
- **New:** `POST /api/v1/plans/{id}/checkout`, `POST /api/v1/stripe/webhook`, `POST /api/v1/purchases/claim`.
- **New settings:** `STRIPE_SECRET_KEY`, `STRIPE_WEBHOOK_SECRET`, `SITE_URL`, in `docs/deployment.md`.

## Already built, kept as is
The lock and its tables (ST-01), the catalog prices (CR-33). No card data touches our server: Stripe's hosted page takes it.

## Definition of done
This change is complete when a paid plan's checkout returns a Stripe hosted checkout address for the catalog price, a signed `checkout.session.completed` event records one purchase however many times it arrives, the success page can claim a token for that purchase for 24 hours, and a full refund revokes it, all proven against Stripe test mode.

## Verified when
1. In Stripe test mode, checking out the power tool wall charges $5.00 (first-build price) and the webhook records one purchase.
2. Sending the same event twice still leaves one purchase.
3. A full refund in the Stripe dashboard revokes the purchase's tokens.

## Requirements
1. **Checkout.** `POST /api/v1/plans/{id}/checkout` with `{ query }` (the plan page's address query). For a released paid plan it creates a Stripe Checkout Session through Managed Payments: one line item named "{plan name}" at the catalog's `PriceNowCents` in USD (never a price from the request, PA-D6), promotion codes allowed, email collected by Stripe, metadata `planId` and `query`, success address `{SITE_URL}/unlocked?session_id={CHECKOUT_SESSION_ID}`, cancel address back to the plan page with the query. Answers `{ url }`. Free or unreleased plans answer 404. Rate-limited per address (10 a minute).
2. **Managed Payments check first.** Before building, the agent reads Stripe's current Managed Payments documentation and confirms how sessions are created there (inline prices or preset products, tax codes) and that promotion codes are allowed. If either differs from Req 1, it stops and reports, rather than changing the approach.
3. **Webhook.** `POST /api/v1/stripe/webhook` verifies Stripe's signature with `STRIPE_WEBHOOK_SECRET` and answers 400 when it fails. On `checkout.session.completed` with payment status `paid`, it records a purchase (ST-01 Req 1) keyed by the session id, under the buyer for the session's email (ST-01 Req 7, found or created in the same transaction), so a repeated event changes nothing; it then asks ST-04 to email the unlock link. On `charge.refunded` for the whole amount, it marks the purchase refunded and revokes its tokens (PA-D9). Other events answer 200 and do nothing. The handler finishes in under 2 s; email goes out after the answer.
4. **Claim.** `POST /api/v1/purchases/claim` with `{ sessionId }`: when a purchase with that session id exists and is under 24 hours old, issue a new token and answer `{ token, planId, orderNumber, query }`. A session Stripe hasn't confirmed yet answers 202 ("still confirming") so the page can retry; anything else 404. Rate-limited per address.
5. **Environments.** UAT uses Stripe test keys, production live keys, both from the environment; with no key set, checkout answers 503 and the health check still passes. `docs/deployment.md` lists the settings.
6. **Homelab handoff.** A note in `docs/deployment.md` for the homelab agent: Cloudflare Access on UAT needs a bypass for `POST /api/v1/stripe/webhook` only, so Stripe can reach it; nothing else on UAT opens.
7. **Logging.** No email address, token or Stripe secret is logged; purchases are logged by order number.
8. Not in this change: the buttons and pages (ST-03), the email (ST-04).

## Assumptions
- Stripe Managed Payments supports hosted Checkout Sessions with promotion codes (checked in Req 2).

## Acceptance criteria
1. **ST-02.AC1** Given a paid test plan at full price 1500 and first build, when checkout is called, then the session's amount is 750 USD and promotion codes are allowed (tested against a Stripe test double).
2. **ST-02.AC2** Given a request body with a price in it, then the session still uses the catalog price.
3. **ST-02.AC3** Given an event with a bad signature, then 400 and no purchase.
4. **ST-02.AC4** Given the same paid event twice, then one purchase.
5. **ST-02.AC5** Given a purchase, when claim is called with its session id within 24 hours, then a working token comes back; after 24 hours, 404.
6. **ST-02.AC6** Given a full refund event, then every token of that purchase is revoked; given a partial refund, none is.
7. **ST-02.AC7** Given the tote wall or an unreleased plan, then checkout answers 404.
8. **ST-02.AC8** Given two paid sessions from the same email in different letter case, then two purchases and one buyer.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

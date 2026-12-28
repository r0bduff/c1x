# CR-15: Open the plan at once while a slow payment clears

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Change request (→ ST-02, ST-03) |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | none |
| Design refs | Readiness review for 0.7.0 (Robert's go-ahead, 2026-12-23); PA-D9, PA-D25, PA-D28; [Stripe: fulfill orders](https://docs.stripe.com/checkout/fulfillment) |

## Intent
To open a bought plan right away when the buyer pays by a method that takes days to clear, such as a bank debit, so they can start planning at once, because today that purchase is never recorded and the buyer gets nothing.

## What changes
- **ST-02 Req 3** recorded a purchase only when the payment status was paid or nothing was owed. A finished checkout whose payment is still clearing is now recorded and opened too (Robert, 2026-12-23: "let them instantly see the model while we wait for payment").
- A payment that then fails closes the plan again.

## Definition of done
This change is complete when a buyer using a slow payment method owns the plan as soon as they return from checkout, keeps it when the payment clears, and loses it if the payment fails.

## Verified when
1. A card purchase on UAT works as before.
2. A test checkout that finishes with the payment still clearing opens the plan and sends the purchase email.
3. The test event for a failed payment locks the plan on that browser.

## Requirements
1. **Open at once.** On `checkout.session.completed` with payment status `unpaid`, do exactly what a paid one does: record the purchase, issue its link, send the purchase email, and let the browser claim it.
2. **When it clears** (`checkout.session.async_payment_succeeded`): nothing changes for the buyer. If the purchase isn't recorded yet, record it as in Req 1.
3. **When it fails** (`checkout.session.async_payment_failed`): revoke the purchase and its links as a full refund does (PA-D9), and mark it as a failed payment, not a refund, in the order record.
4. **Tell the buyer.** On a failure, send one email: subject "Your {plan name} payment didn't go through"; "Your bank didn't complete the payment for order {order number}, so the plan is locked again. You can buy it again any time. Your saved sizes are still here."; a button to the plan page; the usual Support line. If another order of the buyer's still opens the plan, the words are instead "Your bank didn't complete the payment for order {order number}, so that order is closed. You don't need to buy the plan again: your order {other order number} still opens it, with the button in that order's email."
5. **Order and repeats.** Events can arrive twice or out of order. A repeat changes nothing and sends no second email. A failure that arrives before its purchase is recorded answers with an error so Stripe sends it again, as refunds do. A late "completed" event never reopens a failed purchase.
6. **Buying again** after a failure works like a first purchase.
7. **Which methods are offered.** Say in the notes whether Stripe Managed Payments offers any slow method in our checkout, and where that was read. The change is built either way: it also protects us if a method is turned on later.
8. **Set-up.** `docs/deployment.md` lists the two new events for each webhook endpoint. Robert adds them in the Stripe dashboard, test and live.
9. The README's Money code rules hold.
10. Not in this change: disputes, or any "payment pending" wording on the pages.

## Assumptions
- The PDF counts as part of the plan, so a buyer whose payment later fails may already have downloaded it. That is accepted for a low-priced plan.

## Acceptance criteria
1. **CR-15.AC1** Given a completed checkout still `unpaid`, then one purchase and one email exist, and claiming it opens the plan on that browser.
2. **CR-15.AC2** Given its success event, then nothing changes and no second email is sent.
3. **CR-15.AC3** Given its failure event, then the browser no longer owns the plan, its links are revoked, the order is marked as a failed payment, and one email with Req 4's words is sent.
4. **CR-15.AC4** Given the failure event twice, then one email.
5. **CR-15.AC5** Given a failure event before the purchase is recorded, then the answer makes Stripe retry; after the completed event arrives and the failure is sent again, the plan is locked.
6. **CR-15.AC6** Given a failed purchase and a repeat of its completed event, then the plan stays locked.
7. **CR-15.AC7** Given a failed purchase, when the same person buys the plan again with a card, then they own it.
8. **CR-15.AC8** Given a `paid` or `no_payment_required` checkout and a full refund, then both behave as before.

## Questions
(none)

## Implementation notes
**Built:** the webhook (`PaymentsController`) treats a completed checkout that is still `unpaid`, and `checkout.session.async_payment_succeeded`, like a paid one. `checkout.session.async_payment_failed` closes the purchase, revokes its links and sends the email in Req 4. No page or API contract changed.

**The order record:** purchases have a new nullable column, `payment_failed_at` (migration `PaymentFailed`). `refunded_at` stays empty on a failed payment. Everything that left out refunded purchases (the lock, claim, emailed links, Get my plans back) now leaves out failed ones too.

**Order and repeats:** only the event that closes the purchase sends the email. A failure that arrives before its purchase answers 503, as an early refund does. A purchase already refunded is left as it is and gets no failure email, and a refund after a failure leaves it marked as failed.

**Which slow methods are offered (Req 7), read 2026-12-23:** Stripe's [How Managed Payments works](https://docs.stripe.com/payments/managed-payments/how-it-works) lists ACH Direct Debit (US) and SEPA Direct Debit (Europe), both bank debits, and says they are in private preview. So an ordinary account's checkout shouldn't show them today. Stripe picks the methods shown; our checkout can't set them ([source](https://docs.stripe.com/payments/managed-payments/update-checkout)). Our own Stripe account's settings were not checked.

**Choices the story left open:**
- The failure email's heading is "Your payment didn't go through" and its button "Open the plan page". The button opens the plan at its default size.
- A buyer whose data was deleted gets no failure email, because no address is kept.

**Known limits:**
- As with the purchase email, an app restart between closing the purchase and sending loses the email.

**Changed test:** `ST02_AC4` no longer sends an `unpaid` event and expects nothing recorded; this change reverses that rule.

**Fixed in review:** a payment that clears after the buyer's data was deleted no longer stores their email again (`CR15_AC2_…`). A buyer with another order that still opens the plan is told so, not to buy again (`CR15_AC3_AFailureNames…`).

**Tests:** `CheckoutTests` (real PostgreSQL): `CR15_AC1_AC2_…`, `CR15_Req2_…`, `CR15_AC3_AC4_AC6_…`, `CR15_AC5_…`, `CR15_AC7_…`. AC8 is the existing `ST02_AC4`, `ST02_AC5`, `ST02_AC6` and `ST02_Req3` tests. `EmailTests.CR15_AC3_…` checks the email's words. The PostgreSQL tests are skipped on the build machine (no Docker) and run in CI. Verified-when 1 to 3 are still to be run on UAT, after Robert adds the two events.

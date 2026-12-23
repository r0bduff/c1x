# QA: the test purchase

For the QA agent, or anyone standing in for it (EP-Paid-Plans/ST-06). Run it for a release that touches checkout, links, saved builds, the support form or email. UAT only, Stripe **test mode** only. The rules in [`.claude/agents/qa.md`](../../.claude/agents/qa.md) apply, with one addition to its rule 1: you also write the release record's **Test purchase** section.

Drive a browser with Playwright from `web/node_modules`, adding the Access headers to UAT requests only (as `.claude/scripts/smoke.mjs` does), never to Stripe. Read email from the Mailpit inbox, `https://c1x-uat-mail.duffhome.net` (same Access headers; `GET /api/v1/search?query=to:<address>`, then `GET /api/v1/message/<id>`). Use made-up `@example.com` addresses. Never print or record a link token, device key or checkout session id.

1. Open the power tool wall (`/drill-battery-wall`) and press Buy. **Stop if the checkout address doesn't contain `cs_test_`.** Pay with card `4242 4242 4242 4242`, any future date and any CVC. The fields are inside Stripe's embedded frame.
2. It returns to the plan, owned, with an order number `C1X-…`.
3. The purchase email is in Mailpit with that order number. Open its link in a second browser: a wrong email is refused, the buyer's email opens the plan.
4. On the owning device, a size that isn't common (such as `?depth=11.25&slots=11`) shows cut sizes and step words. A browser that hasn't bought stays locked.
5. Get my plans back (`/resend`) emails a working link. An unknown address gets the same page message and no email.
6. Start the free tote wall with an email, tick two steps, and pick it up in a second browser from the saved-build email: both ticks are there.
7. Send a Question on `/support`. It reaches Mailpit, to support@, with Reply-To the sender. The spam check refuses automated browsers: **don't try to get around it**. Ask Robert to send this one, then check the inbox.
8. Refund the payment in full in the Stripe test dashboard (ask Robert unless you have test-mode access). The plan locks again on the buyer's device and the emailed link no longer opens it.

Record every step's result, the order number and any defects (DF-NNN) under **Test purchase** in the release record. It passes only when every step passes; a step not yet done is written as not done. The live purchase after release is Robert's, never an agent's.

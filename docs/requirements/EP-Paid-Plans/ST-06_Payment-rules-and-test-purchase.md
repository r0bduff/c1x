# ST-06: Payment review rules and a test purchase on UAT

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | ST-01 to ST-05, ST-07 to ST-11 |
| Design refs | Release plan items 39 and 45; `.claude/agents/qa.md`; `docs/requirements/README.md` (agent rules) |

## Intent
To write down the rules every review checks on money and personal-data code and to prove a whole purchase and a saved build work on UAT before 0.6.0 ships, because a payment bug costs real money and trust, and only an end-to-end run shows that checkout, webhook, email and unlock agree.

## What changes
- **Agent rules:** a "Money code" section in `docs/requirements/README.md` that the review step reads for any change touching checkout, the webhook, the lock, device keys, links, saved builds, the support form or email.
- **New:** a QA script in `docs/qa/test-purchase.md` for a test purchase on UAT, and its result in the 0.6.0 release record.

## Already built, kept as is
Everything in ST-01 to ST-05 and ST-07 to ST-11; this story changes no app code unless the test purchase finds a bug, which is fixed here (Robert, 2026-12-15: bugs found in review get fixed, not parked).

## Definition of done
This change is complete when the money rules are in the agent rules, and a QA run on UAT in Stripe test mode has bought a plan, landed in it owned, received the email, confirmed it on a second browser, got its plans back, saved a free build and picked it up elsewhere, and seen a refund lock it again, with the result in the 0.6.0 release record.

## Verified when
1. The release record for 0.6.0 has the test purchase result with its order number.

## Requirements
1. **Money rules** (each one checked in review): the price comes only from the catalog; webhook signatures are verified; purchases are keyed by session id (repeat-safe); no card data, device key, link token, checkout session id, secret or email address in logs, addresses, traffic stats or error messages (two addresses hold one by design: the emailed `/unlock/{token}` link, which the page takes out of the address bar at once, PA-D14 and PA-D15; and Stripe's return address, which holds the session id until the purchase is claimed, ST-02); keys and tokens stored hashed; secrets only from the environment; every paid endpoint goes through the one lock (PA-D1); a device sees only what PA-D18 allows; every endpoint that takes an email answers the same whether or not it is known; rate limits on checkout, claim, confirm, plans back, save build and support; tests cover each.
2. **Test purchase script.** The QA agent, on UAT with Stripe test keys: open the power tool wall, buy with Stripe's test card, check it returns to the plan owned with the order number, check the purchase email in Mailpit, open its link in a second browser and confirm with the buyer's email (and once with a wrong one), configure a size that isn't common, use Get my plans back, start the free tote wall with an email, tick two steps, pick it up in the second browser from the saved-build email, send a Support question, refund in the Stripe test dashboard (Robert or the QA agent with test-mode access), and check the plan locks again.
3. **Record.** Results, with the order number and any defects (DF-NNN), go in the 0.6.0 release record.
4. **Live check.** On the day the first paid plan is released on the live site (PA-D29), Robert buys one plan on the live site with a real card and refunds it; the result goes in the release record. Not done by an agent.

## Assumptions
- The QA agent can use Stripe's test dashboard, or Robert does the refund step and the agent records it.

## Acceptance criteria
1. **ST-06.AC1** Given the agent rules, then a "Money code" section lists the rules in Req 1.
2. **ST-06.AC2** Given the 0.6.0 release record, then it holds a passing test purchase with every step of Req 2.

## Questions
(none)

## Implementation notes
- **AC1:** "Money code" in `docs/requirements/README.md` lists Req 1. `REVIEW.md` points the review at it. Manual check: compare the list with Req 1.
- **Script:** `docs/qa/test-purchase.md`, not `.claude/agents/qa.md`: build sessions aren't permitted to write under `.claude/`.
- **AC2:** the result is under "Test purchase" in `REL-0.6.0.md`. Manual check, on UAT. All 8 steps passed. No app code changed: the run found no bug.
- Req 1 corrected: emailed links and Stripe's return address hold a private value by design (PA-D14, PA-D15, ST-02).
- **Bug fixed in review:** the traffic stats tag would have sent emailed link tokens and checkout session ids to the stats server on the live site (UAT couldn't show it: the tag is off there). `web/src/index.html` now cleans the address first; tested in `web/scripts/umami-tags.test.mjs`.

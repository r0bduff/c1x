# ST-06: Payment review rules and a test purchase on UAT

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story |
| Agent | Back end |
| Size | S |
| Release | 0.7.0 |
| Depends on | ST-01 to ST-05 |
| Design refs | Release plan items 39 and 45; `.claude/agents/qa.md`; `docs/requirements/README.md` (agent rules) |

## Intent
To write down the rules every review checks on money code and to prove a whole purchase works on UAT before 0.7.0 ships, because a payment bug costs real money and trust, and only an end-to-end run shows that checkout, webhook, email and unlock agree.

## What changes
- **Agent rules:** a "Money code" section in `docs/requirements/README.md` that the review step reads for any change touching checkout, the webhook, the lock, tokens or email.
- **New:** a QA script in `.claude/agents/qa.md` for a test purchase on UAT, and its result in the 0.7.0 release record.

## Already built, kept as is
Everything in ST-01 to ST-05; this story changes no app code unless the test purchase finds a bug, which is fixed here (Robert, 2026-12-15: bugs found in review get fixed, not parked).

## Definition of done
This change is complete when the money rules are in the agent rules, and a QA run on UAT in Stripe test mode has bought a plan, received the email, unlocked it on a second browser, downloaded its PDF, resent the link and seen a refund lock it again, with the result in the 0.7.0 release record.

## Verified when
1. The release record for 0.7.0 has the test purchase result with its order number.

## Requirements
1. **Money rules** (each one checked in review): the price comes only from the catalog; webhook signatures are verified; purchases are keyed by session id (repeat-safe); no card data, token, secret or email address in logs, addresses or error messages; tokens stored hashed; secrets only from the environment; every paid endpoint goes through the one lock (PA-D1); rate limits on checkout, claim, resend and email; tests cover each.
2. **Test purchase script.** The QA agent, on UAT with Stripe test keys: open the power tool wall, buy with Stripe's test card, check the success page and order number, check the email, open the unlock link in a second browser, configure a size that isn't common, download the PDF, use `/resend`, refund in the Stripe test dashboard (Robert or the QA agent with test-mode access), and check the plan locks again.
3. **Record.** Results, with the order number and any defects (DF-NNN), go in the 0.7.0 release record.
4. Not in this change: a live-mode purchase (Robert does one at the 1.0 launch, release plan item 81).

## Assumptions
- The QA agent can use Stripe's test dashboard, or Robert does the refund step and the agent records it.

## Acceptance criteria
1. **ST-06.AC1** Given the agent rules, then a "Money code" section lists the rules in Req 1.
2. **ST-06.AC2** Given the 0.7.0 release record, then it holds a passing test purchase with every step of Req 2.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

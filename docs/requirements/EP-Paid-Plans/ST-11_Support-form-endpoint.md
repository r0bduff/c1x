# ST-11: Support form endpoint with a spam check

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | ST-04 (the sender); Robert's Turnstile set-up (epic) |
| Design refs | PA-D23; board `Support`; SS-D7 (support@cutonce.build for questions and bugs) |

## Intent
To take the Support page's form and email it to support@cutonce.build with the visitor's address to reply to, behind a spam check, so questions and refund requests reach Robert's inbox without the address being scraped or the form being used to send spam.

## What changes
- **New:** `POST /api/v1/support` and settings `TURNSTILE_SECRET`, `SUPPORT_TO` (`support@cutonce.build`).

## Already built, kept as is
The sender (ST-04). The page's layout from 0.4 (EP-Site-Shell ST-07); ST-05 wires it.

## Definition of done
This change is complete when a form post with a valid spam check sends one email to `SUPPORT_TO` that Robert can reply to, and a post without one sends nothing.

## Verified when
1. On UAT, a Question sent from the form shows in Mailpit, to support@, with Reply-To the visitor.
2. A refund request's email names the plan and says "Refund request" in the subject.
3. A post with a missing or bad spam token is refused.

## Requirements
1. **Request.** `{ topic: "question" | "refund", email, planId? (refund only, must be a paid plan id), message (1 to 5,000 characters), turnstileToken }`.
2. **Spam check.** The server verifies `turnstileToken` with Cloudflare's siteverify endpoint using `TURNSTILE_SECRET` and the request's address. Failure answers 400 "The spam check didn't pass. Try again." and sends nothing. With no `TURNSTILE_SECRET` set (local runs), the check is skipped and logged once at start-up.
3. **Email.** To `SUPPORT_TO`, from `MAIL_FROM`, Reply-To the visitor's email. Subject "Question from the site" or "Refund request: {plan name}". Body: topic, email, plan, message, and the site's version (from the health endpoint's build info). The visitor's text goes in as plain text only.
4. **Answer.** 202 "Sent. The reply comes from support@cutonce.build, usually within a couple of days." (the board's words); sending happens after the answer (ST-04).
5. **Limits.** 5 an hour per network address; past it, 429.
6. **Nothing stored.** The message isn't kept in the database; the visitor's email isn't logged.
7. Not in this change: the page (ST-05), any refund automation (refunds are done by Robert in Stripe, PA-D9).

## Assumptions
- Cloudflare Turnstile's free widget is set up for both hostnames.

## Acceptance criteria
1. **ST-11.AC1** Given a valid post (Turnstile test double passes), then one email to `SUPPORT_TO` with Reply-To the visitor and the message as plain text.
2. **ST-11.AC2** Given the double failing, then 400 and nothing sent.
3. **ST-11.AC3** Given a refund topic with no plan, or with the tote wall, then 400.
4. **ST-11.AC4** Given a sixth post in an hour from one address, then 429.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

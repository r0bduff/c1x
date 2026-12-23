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
- **New:** `POST /api/v1/support`, `GET /api/v1/support/config`, environment settings `TURNSTILE_SITE_KEY` and `TURNSTILE_SECRET_KEY` (names as Robert set them, epic), and an app setting `Support:To` defaulting to `support@cutonce.build`.

## Already built, kept as is
The sender (ST-04). The page's layout from 0.4 (EP-Site-Shell ST-07); ST-05 wires it.

## Definition of done
This change is complete when a form post with a valid spam check sends one email to `Support:To` that Robert can reply to, and a post without one sends nothing.

## Verified when
1. On UAT, a Question sent from the form shows in Mailpit, to support@, with Reply-To the visitor.
2. A refund request's email names the plan and says "Refund request" in the subject.
3. A post with a missing or bad spam token is refused.

## Requirements
1. **Request.** `{ topic: "question" | "refund", email, planId? (refund only, must be a paid plan id), message (1 to 5,000 characters), turnstileToken }`.
2. **Spam check.** The server verifies `turnstileToken` with Cloudflare's siteverify endpoint using `TURNSTILE_SECRET_KEY` and the request's address. Failure answers 400 "The spam check didn't pass. Try again." and sends nothing. With no `TURNSTILE_SECRET_KEY` set (local runs), the check is skipped and logged once at start-up.
3. **Email.** To `Support:To`, from `MAIL_FROM`, Reply-To the visitor's email. Subject "Question from the site" or "Refund request: {plan name}". Body: topic, email, plan, message, and the site's version (from the health endpoint's build info). The visitor's text goes in as plain text only.
4. **Answer.** 202 "Sent. The reply comes from support@cutonce.build, usually within a couple of days." (the board's words); sending happens after the answer (ST-04).
5. **Site key.** `GET /api/v1/support/config` answers `{ turnstileSiteKey }` from `TURNSTILE_SITE_KEY` (public by design; one image serves UAT and live, so the page can't have it built in). Empty when unset.
6. **Limits.** 5 an hour per network address; past it, 429.
7. **Nothing stored.** The message isn't kept in the database; the visitor's email isn't logged.
8. **Settings.** `docs/deployment.md` and `deploy/docker-compose.yml` list `TURNSTILE_SITE_KEY` and `TURNSTILE_SECRET_KEY` by those names.
9. Not in this change: the page (ST-05), any refund automation (refunds are done by Robert in Stripe, PA-D9).

## Assumptions
- Cloudflare Turnstile's free widget is set up for both hostnames.

## Acceptance criteria
1. **ST-11.AC1** Given a valid post (Turnstile test double passes), then one email to `Support:To` with Reply-To the visitor and the message as plain text.
2. **ST-11.AC2** Given the double failing, then 400 and nothing sent.
3. **ST-11.AC3** Given a refund topic with no plan, or with the tote wall, then 400.
4. **ST-11.AC4** Given a sixth post in an hour from one address, then 429.

## Questions
(none)

## Implementation notes
- Added the support submission and public configuration endpoints. The submission checks Turnstile with the visitor address already used by the API, then queues a plain-text message with Reply-To through the existing sender after the 202 response. The form does not write to the database.
- Refund requests resolve the plan name from the plans the site serves. The rate limit uses a one-hour fixed window per address, like the API's other rate limits. Siteverify has a five-second timeout and rejects submissions when it cannot verify the token.
- Added both Turnstile settings to the live and UAT Compose files and regenerated the OpenAPI document and TypeScript types.
- ST-11.AC1 is covered by `ST11_AC1_VerifiedPostSendsOnePlainTextEmailWithReplyTo` for both topics. ST-11.AC2 is covered by `ST11_AC2_FailedOrMissingSpamCheckSendsNothing`. ST-11.AC3 is covered by `ST11_AC3_RefundRequiresAPaidPlan`. ST-11.AC4 is covered by `ST11_AC4_TheSixthPostFromOneAddressIsRateLimited`.
- PR #431 was sent back after the CR-18 phone screenshot captured the old camera view. The 3D and side snapshot checks wait for the viewer to draw the requested angle before comparing the images.
- The live Turnstile widget and UAT Mailpit delivery are pending deployment and the Support page wiring in ST-05.

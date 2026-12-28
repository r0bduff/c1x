# CR-14: The support form says "Sent" only when it is

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Change request (→ ST-11, ST-05) |
| Agent | Back end |
| Size | S |
| Release | 0.7.0 |
| Depends on | none |
| Design refs | Readiness review for 0.7.0 (Robert's go-ahead, 2026-12-23); PA-D23, PA-D27 |

## Intent
To tell a visitor their message was sent only once the email service has taken it, so a refund request is never lost without anyone knowing, because today the form says "Sent." first and a restart or an email outage can then lose the message.

## What changes
- **ST-11 Req 4** answered before sending. The support form now sends first, then answers.
- **ST-04 Req 1** (send after the answer, retry over 10 minutes) stays for every other email. The support form no longer uses that queue.

## Already built, kept as is
The spam check, the limits, the email's words, and nothing stored (ST-11 Req 7).

## Definition of done
This change is complete when "Sent." always means the email service accepted the message, and a failure keeps the visitor's words on the page with a way to try again.

## Verified when
1. On UAT, a question shows "Sent." and is in Mailpit.
2. With the email service unreachable (a test), the form says it didn't send and the message is still in the box.
3. Sending again after the failure works.

## Requirements
1. **Send, then answer.** The endpoint makes one attempt, waiting at most 10 seconds. Accepted by the email service: 202 with today's words. Failed or timed out: 503 "That didn't send. Your message is still here. Try again in a minute."
2. **No email settings** (local runs): 503 with the same words, and the log says why. No other endpoint changes.
3. **Leaving the page** doesn't cancel a send already under way.
4. **The page** shows the server's words on a 503, keeps every field, and gets a fresh spam check for the next try. While sending, the button can't be pressed again. At 375 × 812 with touch and 1280 × 800.
5. **Logs** record that a support email failed, with no address and no message text.
6. A failed try still counts toward the 5 an hour.
7. Not in this change: storing messages, or a second way to deliver them.

## Assumptions
- A timeout can rarely mean the email did go. A second copy in Robert's inbox is better than none.

## Acceptance criteria
1. **CR-14.AC1** Given a fake email server that accepts, then the answer is 202 and the server already has the message when it arrives.
2. **CR-14.AC2** Given one that refuses, then 503 with Req 1's words, and nothing is queued for later.
3. **CR-14.AC3** Given one that never answers, then 503 within 12 seconds.
4. **CR-14.AC4** Given no email settings, then 503 for the support form, while saving a build answers as normal.
5. **CR-14.AC5** Given a 503, then the form keeps every field, shows the server's words, and a second try with a fresh spam check sends, at both sizes.
6. **CR-14.AC6** Given a failed send, then the logs hold neither the address nor the message.

## Questions
(none)

## Implementation notes
- `POST /api/v1/support` now makes one send before it answers (`EmailSender.TrySendAsync`): 202 when the SMTP server takes the message; 503 with Req 1's words when it refuses, hasn't answered after 10 seconds, or `SMTP_HOST` is unset. The send takes no request token, so leaving the page doesn't cancel it. The queue and its retries now serve only the other emails.
- The failure log line holds the exception's type only (or "SMTP_HOST is unset"), never an address or message text. The log level is error.
- The page needed no code change: it already shows a problem's `detail`, keeps the fields, resets the spam check and disables Send while sending. AC5 adds the browser test; `web/e2e/fixtures.ts` gained an `expectedError` option so a test can make the server fail on purpose.
- The OpenAPI document and TypeScript types were regenerated for the 503.
- Tests: AC1 `CR14_AC1_…`; AC2 and AC6 `CR14_AC2_AC6_…`; AC3 `CR14_AC3_…`; AC4 `CR14_AC4_…` in `SupportTests` (the form) and in `SavedBuildTests` (saving a build as normal; needs Docker, so it runs in CI, not on the build machine); AC5 `CR14_AC5 …` in `web/e2e/support.spec.ts`, phone and desktop. Req 3 is checked by `CR14_Req3_…` in `SupportTests`; Req 6 by the ST-11.AC4 rate-limit test, whose first five tries now fail.
- "Verified when" 1 (Mailpit on UAT) is checked after the deploy.

# ST-04: Email: unlock links, resends and the PDF

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story |
| Agent | Back end |
| Size | S |
| Release | 0.7.0 |
| Depends on | ST-01, ST-02; EP-Builds-and-Guide ST-08; Robert's sending service set-up (epic) |
| Design refs | PA-D8 (`donotreply@cutonce.build`, Robert 2026-12-15); `UnlockEmail.dc.html` (both versions: after checkout, and a resend listing several plans); PA-D12; release plan item 46; SS-D7 (support@ for questions) |

## Intent
To email a buyer their unlock link, send it again when they ask, and email anyone the PDF of their build, so a buyer never loses a plan they paid for, because there are no accounts and the link is the purchase.

## What changes
- **New:** a mail sender in Plans.Api using SMTP settings from the environment; `POST /api/v1/purchases/resend`; `POST /api/v1/plans/{id}/pdf/email`.

## Already built, kept as is
Purchases, tokens and the lock (ST-01), the webhook (ST-02), the PDF builder (ST-08).

## Definition of done
This change is complete when a purchase sends its unlock email, a resend request sends a fresh link for every purchase on that address while always answering the same, and a PDF can be emailed, all from `donotreply@cutonce.build`, with limits that stop the endpoints being used to send spam.

## Verified when
1. A test purchase on UAT sends an email with the order number and a working unlock link.
2. Asking to resend for an address with no purchase answers exactly as for one with a purchase.

## Requirements
1. **Sender.** Settings `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASSWORD`, `MAIL_FROM` (`donotreply@cutonce.build`), in `docs/deployment.md`. Plain text with a simple HTML copy. Every email ends: "Questions? Write to support@cutonce.build. Replies to this address aren't read." With no SMTP settings, sending is skipped and logged (UAT can run without it).
2. **Purchase email.** Sent after the webhook records a purchase: subject "Your {plan name} plan from Cut Once"; body: order number, the unlock link with a new token, "Open it on any device to build", and the plan address at the size bought. `UnlockEmail.dc.html` shows the layout (one orange "Open my plan" button, the link written out under it); where its wording differs from this requirement, this requirement wins.
3. **Resend.** `POST /api/v1/purchases/resend` with `{ email }` always answers 202 with "If we have a purchase for that address, we've sent the link." It finds the buyer by the normalized email (ST-01 Req 7); for each of that buyer's purchases that isn't refunded, it issues a new token; one email, subject "Your plan links from Cut Once", lists them all, each with its order number and an Open button. Older tokens keep working (PA-D13). Limits: 3 a minute per address of the requester, 3 an hour per email address.
4. **Email the PDF.** `POST /api/v1/plans/{id}/pdf/email` with configure's body plus `email`: sends the PDF as an attachment, subject "Your {plan name} plan, sized". A paid plan needs a valid unlock token (ST-01). Limits: 3 an hour per email address and 10 an hour per requester.
5. **Privacy.** Email addresses are stored only on purchases and buyers; resend and PDF addresses aren't stored. No address or token is logged.
6. **Mail set-up note.** `docs/deployment.md` names the DNS records the sending service needs on Cloudflare (SPF, DKIM, DMARC) for the homelab agent or Robert to add.
7. Not in this change: the pages (ST-05), marketing email of any kind.

## Assumptions
- Robert picks the sending service; the code only needs SMTP.

## Acceptance criteria
1. **ST-04.AC1** Given a recorded purchase, then one email goes to the buyer from `MAIL_FROM` with the order number and a link whose token unlocks the plan.
2. **ST-04.AC2** Given resend for an address with two purchases, then one email with two links goes out; given an address with none, nothing is sent; both answer the same 202 body.
3. **ST-04.AC3** Given a fourth resend for the same email within an hour, then nothing more is sent and the answer is unchanged.
4. **ST-04.AC4** Given email the PDF for a locked paid plan, then 403 `PLAN_LOCKED`; for the tote wall, an email with the PDF attached.
5. **ST-04.AC5** Given no SMTP settings, then the endpoints answer as normal and nothing is sent.
6. **ST-04.AC6** Given resend for `ALEX@EXAMPLE.COM` and two purchases made as `alex@example.com`, then one email lists both.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

# ST-04: Email: the sender and every email the site sends

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | ST-01; Robert's Resend set-up and the homelab's Mailpit (epic) for the live and UAT checks |
| Design refs | PA-D8, PA-D22; board `UnlockEmail` (after checkout, and several plans); board `EmailGate` (what the saved-build email promises); SS-D7 (support@ for questions) |

## Intent
To send the site's three emails, the purchase link, the saved-build link and the plans-back list, from `donotreply@cutonce.build` through any SMTP service, so a buyer or builder always has their link, because with no accounts the email is how anyone gets back in.

## What changes
- **New:** a mail sender in Plans.Api with SMTP settings from the environment, and three email templates. The Dec 15 "email the PDF" endpoint moves to 0.7.0 with the PDF (PA-D19).

## Already built, kept as is
Links (ST-07), people and purchases (ST-01). Callers: ST-02 (purchase), ST-07 (plans back), ST-09 (saved build), ST-11 (support).

## Definition of done
This change is complete when each of the three emails goes out with working links, from `MAIL_FROM`, after the request has answered, and UAT's emails land in Mailpit and nowhere else.

## Verified when
1. A test purchase on UAT shows the purchase email in Mailpit with a link that opens Confirm your email.
2. Asking for plans back for an address with two plans shows one email with two rows.
3. With no SMTP settings the site still works and logs that it skipped sending.

## Requirements
1. **Sender.** Settings `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASSWORD`, `MAIL_FROM` (`Cut Once <donotreply@cutonce.build>`), listed by those names in `docs/deployment.md` and `deploy/docker-compose.yml` (as Robert set them in both VM `.env` files, epic). Sending happens after the HTTP answer, from an in-process queue; a failed send is retried 3 times over 10 minutes, then logged by person id. With no `SMTP_HOST`, sending is skipped and logged once at start-up. Use .NET's or an installed SMTP library; no provider SDK, so the service can change (PA-D22).
2. **Every email** has a plain-text part and a simple HTML part in the board's look (no images, no tracking pixels), and ends: "Questions? Use the Support page at cutonce.build/support. Replies to this address aren't read."
3. **Purchase email** (board `UnlockEmail`, "after checkout"): subject "Your {plan name} plan from Cut Once"; heading "Your plan is ready"; the board's lead with the plan name and order number; "Open my plan" button and the pasteable link (ST-07 link for this purchase); the keep-this-email line; the receipt and 30-day refund line.
4. **Saved-build email:** subject "Your {plan name} build is saved"; one line with the build's size summary (the board's mono line, e.g. "4 bays × 5 rows · 91½ in wide × 84½ in tall · free-standing", from configure's summary); "Pick up my build" button and link (ST-07 link for this build); "Open it on any phone or computer. You'll confirm your email once." No refund line.
5. **Plans-back email** (board, "resend (several plans)"): subject "Your plan links from Cut Once"; heading "Your plan links"; one row per purchase (plan name, order number, Open) and per saved build (plan name, size summary, Open); the board's lead ("Older links keep working too").
6. **Privacy.** Emails go only to the person's own address. No address, token or key is logged.
7. **Handoffs in `docs/deployment.md`:** the homelab agent adds Mailpit (`axllent/mailpit`) to the UAT stack, sets UAT's `SMTP_HOST` to it, and puts Mailpit's web inbox behind Cloudflare Access. Robert adds Resend's DNS records (SPF, DKIM, DMARC) on Cloudflare and puts its SMTP key in the live environment.
8. Not in this change: the PDF email (0.7.0), the support email (ST-11 sends it through this sender), marketing email.

## Assumptions
- Resend's free plan (3,000 a month, 100 a day) covers launch volume. If a day's limit is hit, sends fail and are retried as in Req 1; nothing else breaks.

## Acceptance criteria
1. **ST-04.AC1** Given a recorded purchase, then one purchase email goes to the buyer from `MAIL_FROM` with the order number and a link that ST-07 confirms (tested with a fake SMTP server).
2. **ST-04.AC2** Given a saved build, then one saved-build email with its size summary and a working link.
3. **ST-04.AC3** Given plans back for a person with two purchases and one build, then one email with three rows.
4. **ST-04.AC4** Given an SMTP server that refuses, then the request that caused the email has already answered, and the send is retried 3 times.
5. **ST-04.AC5** Given no SMTP settings, then every endpoint answers as normal and nothing is sent.

## Questions
(none)

## Implementation notes

- `Plans.Api/Email` renders plain-text and HTML versions of the three messages. Callers provide the person, the recorded order number or configure size summary, and the unlock URL. The sender uses the address on that person and queues the message when the HTTP response completes.
- The SMTP worker makes its first attempt when it reads the queue. It schedules retries at 1, 4 and 10 minutes from that attempt and lets newer messages go out in the meantime. Each SMTP attempt times out after 30 seconds. A final failure logs the person ID. Pending mail lives in memory for the lifetime of the process.
- `ST04_AC1_PurchaseSendsFromConfiguredAddressWithOrderAndUnlockLink` and `ST04_AC2_SavedBuildSendsSizeSummaryAndUnlockLink` check delivery to a fake SMTP server, the sender and recipient, both email formats, the order or size summary and the supplied unlock URL. Live confirmation of both URLs depends on ST-07 and their callers.
- `ST04_AC3_PlansBackSendsTwoPurchasesAndOneBuildInOneMessage` checks the three rows and links. `ST04_AC4_RefusalRetriesThreeTimesAfterTheResponseAndLogsOnlyThePerson` checks the response, refusal and all three retries using a test clock. `ST04_AC5_NoSmtpHostSkipsAllEmailAndKeepsTheApiAvailable` checks the start-up log, API responses and skipped delivery.
- End-to-end UAT checks need the ST-02, ST-07 and ST-09 callers and the homelab Mailpit setup. Live delivery needs Robert's Resend configuration. `docs/deployment.md` records both handoffs.

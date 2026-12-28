# ST-12: Email the PDF

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story |
| Agent | Back end |
| Size | S |
| Release | 0.7.0 |
| Depends on | ST-08 (the PDF builder), ST-09 (pictures, so the emailed PDF is the full one); EP-Paid-Plans ST-01 (people, devices, the lock), ST-04 (the sender and its templates), ST-07 (links), ST-09 (saved builds), all built in 0.6.0; [DF-010](../defects/DF-010_Two-builds-of-one-plan.md) (one build per plan) |
| Design refs | `docs/design/revised/Plan.dc.html` and `PowerToolWall.dc.html` ("Or email it to me", "On its way to …: the PDF and the link to this build."); `EmailGate.dc.html` ("The PDF is only on the plan page, behind its own email box"); EP-Paid-Plans PA-D8, PA-D13, PA-D18 to PA-D22 (PA-D19: "The PDF's email gate ships with the PDF in 0.7.0", Robert 2026-12-18) |

## Intent
To email a builder the PDF of the size on their screen, with a link to their build, so the free plan's PDF is behind an email as Robert asked and a buyer can send their plan to the shop computer, because the Dec 15 "email the PDF" endpoint was taken out of EP-Paid-Plans ST-04 when the PDF moved to 0.7.0.

## What changes
- **New:** `POST /api/v1/plans/{id}/pdf/email`.
- **New:** a fourth email template in `Plans.Api/Email` (EP-Paid-Plans ST-04), the PDF email, with the PDF attached.

## Already built, kept as is
The mail sender, its three templates and `MAIL_FROM` (EP-Paid-Plans ST-04); people, devices, links and saved builds (EP-Paid-Plans ST-01, ST-07, ST-09) and their limits; the PDF builder (ST-08). Saving a build here is the same save as `POST /api/v1/builds`, not a second copy of it.

## Definition of done
This change is complete when asking for the PDF by email saves the free build to that email and sends one email with the PDF attached and a link to the build, a buyer's request sends their plan's PDF to the email on their purchase, and every email typed gets the same reply.

## Verified when
1. On UAT, emailing TW-GC-01's PDF to a new address puts one email in Mailpit with the PDF attached and a "Pick up my build" link, and that browser can then download the same PDF (ST-08).
2. After the test purchase, the power tool wall's "Email it to me" sends its PDF to the buyer's email with the order number in the email.

## Requirements
1. **Endpoint.** `POST /api/v1/plans/{id}/pdf/email` with configure's body plus `email` (needed for a free plan, ignored for a paid one) and the device's `X-Device-Key` if it has one.
   1. 404 for anything CR-20 doesn't release.
   2. 400 with configure's error body when the build has a blocking error; 400 `EMAIL_INVALID` when a free plan's email isn't an email.
   3. **Free plan:** with no build of this plan yet for that email, saves this size as the build, exactly as `POST /api/v1/builds` does (EP-Paid-Plans ST-09 Req 2: find or create the person and the build, a new device when there is no key, never joining the device to the person, PA-D18). A build they already have keeps its size and progress (PA-D30). Then it sends the PDF email (Req 2) every time, not only for a new build. The PDF email takes the place of the saved-build email for this request, so each request sends one email, not two, also where EP-Paid-Plans CR-12 would send the build's link again. Answers 202 `{ buildId, deviceKey? }`, so a device that may see the build can then download the PDF (ST-08 Req 1). When the email already saved this plan on another device, this device still may not see the build (PA-D18): the PDF email is sent, the answer is the same, and the download stays refused until the email's link is confirmed here. ST-13 tells the builder to check their inbox.
   4. **Paid plan:** the device must own it (`devices.OwnsAsync`); otherwise 404. The email goes to the email on the device's purchase of this plan, never to a typed address, so a paid PDF reaches only its buyer. Answers 202 `{}`.
2. **The PDF email** (from `MAIL_FROM`, the purchase and saved-build emails' layout): subject "Your {plan name} PDF from Cut Once"; heading "Your PDF is attached"; one line with the build's size summary (as the saved-build email has it, from configure's summary); for a free plan the "Pick up my build" button and link (the build's ST-07 link), for a paid plan the "Open my plan" button and link (the purchase's ST-07 link) and the order number; when that build is another size, the size line starts "Your saved build: ", so it isn't read as the attached PDF's size, and there is one more line, "Open this PDF's size", linking to the plan page at it (the address on the PDF's cover); ST-04 Req 2's plain-text and HTML parts and its closing line. The PDF is attached as `cutonce-{plan id}.pdf`, built by ST-08's builder with the same inputs.
3. **Same reply for any email.** A free plan's answer and its timing don't depend on whether the email was known (PA-D15's rule). The email is queued when the response completes, as ST-04's are.
4. **Limits.** The save's limits (EP-Paid-Plans ST-09 Req 2) plus 3 PDF emails an hour per person and 10 an hour per network address; past them, 429 with the plan page's "Try again in an hour" line. No email, key or link token is logged.
5. **OpenAPI.** The endpoint is in the OpenAPI document; the generated client follows.
6. Not in this change: the plan page's box (ST-13), emailing a PDF to someone else, the mailing list (an email given here joins no list, PA-D21).

## Assumptions
- Resend's free plan takes attachments of a 2 MB PDF; ST-09 keeps every default PDF under 2 MB.

## Acceptance criteria
1. **ST-12.AC1** Given the tote wall, TW-GC-01's body and a new email, when posted, then it answers 202 with a build id, one PDF email is sent to that email with a PDF attached whose cut list matches TW-GC-01 and a link that ST-07 confirms (tested with a fake SMTP server).
2. **ST-12.AC2** Given the same email and size again, then the same build id is answered and a second PDF email is sent. Given another size, then the same id, that size's PDF, the "Open this PDF's size" line, and the build unchanged.
3. **ST-12.AC3** Given the reply for a known and for an unknown email, then the two bodies are the same.
4. **ST-12.AC4** Given a device that owns the power tool wall and a typed email that isn't the buyer's, then the PDF email goes to the buyer's email only, with the order number.
5. **ST-12.AC5** Given a paid plan and a device that doesn't own it, then it answers 404 and sends nothing.
6. **ST-12.AC6** Given a fourth PDF email to one person within an hour, then it answers 429 and sends nothing.
7. **ST-12.AC7** Given a malformed email for the tote wall, then it answers 400 `EMAIL_INVALID` and saves nothing.
8. **ST-12.AC8** Given TW-GC-01 saved by device A, when device B posts the same size and email, then one PDF email is sent, B isn't joined to the person or the build, and B's download (ST-08) answers 403 until B confirms the email's link.

## Questions
(none)

## Implementation notes
**Built.** `POST /api/v1/plans/{id}/pdf/email` is in `BuildsController`, next to `POST /api/v1/builds`, and both save through `KeepAsync`. The email is `EmailTemplates.Pdf`; the PDF is ST-08's `PlanPdf.Build`. No database change.

**Choices the story left open.**
- The size line is the saved build's size (the build the link picks up), prefixed "Your saved build: " when the PDF is another size. A paid buyer with no saved build of the plan gets the PDF's size.
- "Another size" compares every input of the PDF with the saved build's, defaults included, so a default changed by a later plan version counts; a build that no longer configures counts as another size and shows its id.
- A new build's query is the cover address's query (defaults left out), as the plan page would send it.
- The network limit is the build save's own policy, so saves and PDF emails from one address share 10 an hour. The per-person 3 an hour is counted apart from the saved-build emails.
- Past either limit the problem detail is "Too many tries. Try again in an hour.".
- A malformed email answers 400 with `code: EMAIL_INVALID`; a blocking error answers 400 as ST-08's PDF does.
- With `SITE_URL` unset the build is saved, the error is logged and no email is sent, as for a saved build.

**Tests.** `PdfEmailTests` (needs Docker, so it runs in CI): AC1, AC2 and AC6, AC3, AC4, AC5, AC7, AC8, a blocking error (Req 1.2) and nothing private in the logs (Req 4). AC3 compares the fields in the two replies, since ids and keys are random. `PdfEmailApiTests` (no database): AC5, the 10-an-hour limit, OpenAPI.

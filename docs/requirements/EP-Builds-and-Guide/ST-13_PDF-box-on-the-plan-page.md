# ST-13: The plan page's PDF box goes live

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story (→ EP-Plan-Page CR-13, the PDF box drawn as a draft in 0.5.0) |
| Agent | Front end |
| Size | S |
| Release | 0.7.0 |
| Depends on | ST-08 (download), ST-12 (email); EP-Paid-Plans ST-03 (owned state on the plan page), ST-05 (Legal and privacy), ST-10 (device key and the email step), all built in 0.6.0 |
| Design refs | `docs/design/revised/Plan.dc.html`, `PlanPhone.dc.html` and `PowerToolWall.dc.html` (the "Get this sized plan as a PDF" box and its messages); `EmailGate.dc.html` ("The PDF is only on the plan page, behind its own email box"); `Legal.dc.html` and `Privacy.dc.html` (the PDF lines); EP-Paid-Plans PA-D4, PA-D17, PA-D19 |

## Intent
To turn the plan page's PDF box from a UAT-only draft into the working box, so a builder can download or email the PDF of the size on screen, with the free plan's PDF behind an email and a paid plan's only for its buyer, because 0.5.0 drew the box with buttons that send nothing.

## What changes
- **EP-Plan-Page CR-13**'s PDF box in `pages/plan/plan-tail.*` stops being an action draft: it shows in production and its buttons call ST-08 and ST-12.
- The Legal and Privacy pages' PDF lines show (Req 4).

## Already built, kept as is
The box's layout and words from the board (CR-13), the device key in local storage (`c1x-device`, PA-D17) and how every API call sends it, the owned state of a paid plan page (EP-Paid-Plans ST-03), the rest of the plan tail.

## Definition of done
This change is complete when, in production, the tote wall's PDF box downloads the PDF once an email has been given for that plan, at any size, and emails it on request, an owned paid plan's box downloads and emails with no email typed, an unbought paid plan shows no box, and the Legal and Privacy pages name the PDF.

## Verified when
1. On UAT, on the tote wall at its default size, typing an email and pressing "Email it" shows the board's "On its way to …" line; the email is in Mailpit; "Download the PDF" then downloads straight away.
2. On a fresh browser, "Download the PDF" with no email asks for one; after typing it, the PDF downloads and the email also arrives.
3. After the test purchase, the power tool wall's box downloads its PDF, and "Email it to me" sends it to the buyer with no email field shown.
4. In a second fresh browser, the same email and size with "Download the PDF" shows "We've emailed it to you. Check your inbox." and the PDF is in Mailpit. After confirming that email's link there, the download works.

## Requirements
1. **Free plan.** The box as the board draws it, with its email field.
   - **Download the PDF** calls ST-08. On 200 the file downloads and the box shows "Your PDF is downloading: this size, the shopping list, the cut list and the build steps." On 403 `PDF_NEEDS_EMAIL`:
     - **The email field is empty:** it shows "Enter your email to get the PDF." and focuses the field. ST-12 isn't called.
     - **The field has an email:** it calls ST-12 (which saves the build to that email), stores any `deviceKey` it answers, then calls ST-08 again, once. If that second call also answers 403 (this plan was already saved with that email on another device, PA-D18), it shows "We've emailed it to you. Check your inbox." and doesn't ask for the email again.
   - **Email it** calls ST-12 with the field's email, stores any `deviceKey`, and shows "On its way to {email}: the PDF and a link to your build." An invalid email shows the board's "Enter an email address like name@example.com."
   - After that, any size downloads with no email asked, as often as they like (PA-D30).
2. **Paid plan, owned.** The box without the email field: "Download the PDF" calls ST-08; the email button reads "Email it to me" and calls ST-12 with no email, then shows "On its way to the email you bought with: the PDF and the link to this build."
3. **Paid plan, not owned.** No box: the PDF is withheld from the preview (PA-D4), and the buy panel already lists what buying unlocks (EP-Plan-Page CR-14).
4. **Legal and privacy.** Legal's Paid plans section says buying unlocks "every build step in full and the PDF for your own builds", and its Email section and the Privacy section say that asking for a PDF emails it and keeps your email, as the boards have them. EP-Paid-Plans ST-05 leaves these lines out until this story.
5. **Errors.** 429 shows "Too many tries. Try again in an hour." for the email, and "Too many tries. Try again in a minute." for the download, whose limit is by the minute; a network error shows the board's "The PDF couldn't be made just now. Try Email it to me instead." (or, for the email, "That didn't send. Try again.").
6. **Phones first.** Checked at 375 × 812 with touch and at 1280 × 800; the download works in iOS Safari and Android Chrome.
7. Not in this change: a PDF button on the build page (the board keeps the PDF on the plan page), sharing the PDF with someone else, A4 paper.

## Assumptions
- The PDF box sits in the plan tail, which the plan page shows for every released plan (CR-13).

## Acceptance criteria
1. **ST-13.AC1** Given production and the tote wall, then the PDF box shows with no "Sample" tag.
2. **ST-13.AC2** Given the tote wall, an empty email field and ST-08 answering 403 `PDF_NEEDS_EMAIL`, when "Download the PDF" is pressed, then ST-12 isn't called and the "Enter your email to get the PDF." line shows.
3. **ST-13.AC3** Given an email typed and ST-08 answering 403, when "Download the PDF" is pressed, then ST-12 is called once with that email, the device key it answers is stored, and ST-08 is called again and the file downloads.
4. **ST-13.AC4** Given "Email it" with a valid email, then ST-12 is called once and the "On its way to" line names that email.
5. **ST-13.AC5** Given an owned paid plan, then the box has no email field and "Email it to me" calls ST-12 with no email.
6. **ST-13.AC6** Given a paid plan that isn't owned, then the PDF box isn't drawn.
7. **ST-13.AC7** Given the Legal page with a paid plan released, then its Paid plans section names the PDF, and the Privacy section says a PDF request keeps the email.
8. **ST-13.AC8** Given an email typed and ST-08 answering 403 both before and after ST-12, when "Download the PDF" is pressed, then ST-12 is called once, ST-08 twice, and the "We've emailed it to you. Check your inbox." line shows, at 375 × 812 and 1280 × 800.

## Questions
(none)

## Implementation notes
**Built.** `pages/plan/pdf-box.*`: the box, live in every environment, drawn by the plan tail. It asks for the size of the model on screen (the answer's version and inputs). The plan page passes no box for a paid plan that isn't owned. `PlansApi.emailPdf` calls ST-12. The device key ST-12 answers is stored by the existing interceptor. Legal's Paid plans, Email and Privacy lines name the PDF.

**Choices the story left open.**
- Both buttons are off while a call is out. A message stays until the next press or typing in the email box.
- A badly formed address typed before "Download the PDF" shows the invalid-email line and sends nothing to ST-12.
- The download's 403 is read by its status; `PDF_NEEDS_EMAIL` is the only 403 that endpoint answers.
- Enter in the email box is "Email it".
- Legal's Email section stays a UAT-only draft: it also describes an email list. "Last updated" already reads December 24, 2026.

**Not done.** Verified-when 1 to 4 (UAT, Mailpit, test purchase) and a real iOS Safari and Android Chrome download need UAT.

**Tests.** `web/e2e/pdf-box.spec.ts`: ST13_AC1 to AC6, AC8 and Req 5, at both sizes. `web/e2e/legal.spec.ts`: ST13_AC7. CR-13's "draft box" tests are removed or updated, since this story replaces them.

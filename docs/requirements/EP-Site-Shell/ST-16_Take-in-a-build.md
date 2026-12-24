# ST-16: Take in a finished build from someone who has the plan

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | EP-Paid-Plans CR-14 (send first, then answer) |
| Design refs | SS-D21, SS-D22, SS-D23; `docs/design/SPEC.md` "Show us your build"; EP-Paid-Plans ST-01 (My plans), ST-11 (the support form this copies) |

## Intent
To take photos and words about a finished build only from someone who bought that plan or saved a free build of it, and email them to support@cutonce.build, so every build Robert gets is tied to a real plan and a real email.

## What changes
- **New:** `GET /api/v1/share-your-build`, the plans this device can show us.
- **New:** `POST /api/v1/share-your-build`, a multipart form.
- **The email sender** can attach files.

## Already built, kept as is
What puts a plan in My plans (EP-Paid-Plans ST-01, ST-09; `GET /api/v1/me`), Get my plans back, the spam check and its site key endpoint, the `Support:To` address, and sending before answering (CR-14).

## Definition of done
This change is complete when a form for a plan in the sender's My plans arrives as one email Robert can reply to, and a form for any other plan is refused.

## Verified when
1. On UAT, from a device with a saved tote wall build, a form with three photos is in Mailpit, to support@, with Reply-To the email that saved the build and the photos attached and openable.
2. From a browser with no plans, the same form is refused and nothing is sent.
3. A file that isn't a photo is refused and nothing is sent.

## Requirements
1. **Who can send.** The plans this device has in My plans: a purchase that isn't refunded, or a saved build, by the same rules as `GET /api/v1/me`. The server checks this on every send; the page's list is only a help. A plan hidden on this site doesn't count.
2. **The email used** is the one on the purchase, or on the saved build when there is no purchase. The form has no email field, and an email sent with the form is ignored.
3. **`GET`** returns each plan once: its id, its name, whether it was bought or is a free build, and the email with most of it hidden, e.g. `r•••@gmail.com`. No device key, or an unknown one, gets an empty list, never 401. The whole email is never returned, as in `GET /api/v1/me`.
4. **Fields.** `photos` (1 to 3), `planId`, `rating` (1 to 5), `story` (1 to 5,000 characters), `displayName` (1 to 60), `buildLink`, `place` and `handle` (optional, up to 500, 100 and 100; a longer `buildLink` is left out rather than refused, as the visitor never sees it), `mine` and `mayShow` (both must be true: Robert approved the design with both required), `turnstileToken`.
5. **Photos.** JPEG only (the page converts, ST-17), at most 3 MB each and 10 MB for the whole request. The server checks each file's first bytes, not its name or declared type. Files are attached as `build-1.jpg` to `build-3.jpg`; the visitor's file names are never used.
6. **Build link.** The page sends it without showing it (ST-17 Req 6). Kept only when it is an address on this site (`SITE_URL`); anything else is left out of the email.
7. **Spam check**, as ST-11 Req 2.
8. **Email to Robert.** To `Support:To`, from `MAIL_FROM`, Reply-To the builder. Subject "Build photos: {plan name}". Plain text: plan, bought (with the order number) or free, rating, story, name to show, place, handle, email, build link, both consents in the words the page showed, and the site's version. No visitor text goes in the subject.
9. **Answers.** Sent: 202 (ST-18 has the words; until it ships, "Your build is on its way to us."). Plan not in My plans: 403 "We can't find that plan on this device. Get your plans back first, then try again." Not sent: 503 with CR-14's words. One attempt, at most 30 seconds because of the photos. Wrong input: 400 with one plain sentence that names what to fix.
10. **Only when there is something to spend it on.** While the site lists no paid plan, `GET` returns an empty list and `POST` answers 404.
11. **Limits.** 5 an hour per network address, counted apart from the support form.
12. **Nothing visitors write is stored.** No photo, name, rating or text is written to the database, disk or logs. A failed send logs only that it failed.
13. Not in this change: the code and the thank-you email (ST-18), a list of builds, an approval page, "Built N times", or showing builds on the site.

## Assumptions
- Resend's documentation gives 40 MB for one email, counted after encoding, so 10 MB of photos fits. The build agent confirms this holds for SMTP and says so in the PR.

## Acceptance criteria
1. **ST-16.AC1** Given a device with a bought plan, a valid form with three JPEGs sends one email to `Support:To` with Reply-To the purchase's email, Req 8's text and three attachments whose bytes match.
2. **ST-16.AC2** Given a device with only a saved tote wall build, then the tote wall is accepted with the saved build's email, and a paid plan is 403.
3. **ST-16.AC3** Given no device key, an unknown one, or a refunded purchase, then `GET` is empty for that plan, `POST` is 403, and nothing is sent.
4. **ST-16.AC4** Given `GET` from a device with a purchase and a saved build of the same plan, then the plan is listed once, as bought, and no response holds the whole email.
5. **ST-16.AC5** Given no photo, four photos, a photo over 3 MB, or a PNG or text file named `.jpg`, then 400 (413 when the request is over 10 MB) and nothing is sent.
6. **ST-16.AC6** Given either consent missing, a rating of 0 or 6, an empty story, or a failed spam check, then 400 and nothing is sent.
7. **ST-16.AC7** Given an extra `email` field with another address, then it is ignored.
8. **ST-16.AC8** Given a build link on another site, then the email is sent without it.
9. **ST-16.AC9** Given an email server that refuses, then 503, and the logs hold no address, name or story.
10. **ST-16.AC10** Given a sixth post in an hour from one address, then 429, while the support form still answers.
11. **ST-16.AC11** Given a site that lists only the tote wall, then `GET` is empty and `POST` is 404.

## Questions
(none)

## Implementation notes
**Built:** `ShareYourBuildController` (`GET` and `POST /api/v1/share-your-build`), attachments on `EmailSender`, a `share-your-build` rate limit, and the regenerated API client. `GET /api/v1/me` and this endpoint now read My plans through one shared method (`MyPlans`). No new settings and no database change.

**Choices the story left open**
- The 202 says "Your build is on its way to us." It promises no code; ST-18 replaces it.
- `POST` checks in this order: paid plan listed (404), fields and photos (400), spam check (400), My plans (403), send (503 or 202).
- `GET` shares `GET /api/v1/me`'s limit: 60 a minute per network address, both counted together.
- A build link over 500 characters is left out, not refused: the page sends it without showing it, so the visitor couldn't fix it.
- A one-letter email name is hidden entirely (`•••@example.com`).
- An email the mail library can't use as Reply-To (accents, spaces) is left out of that header, not refused: the visitor can't change it here, and the email's text still names it.
- The story is trimmed and a line break counts as one character. Line breaks in the name, place and handle become spaces, so none can pass for another line of the email.
- ASP.NET writes form files over 64 KB to a temp file. The limit is raised to 10 MB on this action so photos stay in memory (Req 12).
- The 413 comes from the request's declared length, which browsers send. An oversized request without one is still cut off at 10 MB, but may answer 400.

**Not done**
- The Assumptions line: that 10 MB of photos fits Resend's limit over SMTP is **not confirmed**; web access was denied in the build session. By arithmetic 10 MB is under 14 MB once encoded.

**Tests**
- AC1, AC7, AC8: `ShareYourBuildTests.ST16_AC1_AC7_AC8_…`; attachments also `ShareYourBuildApiTests.ST16_Req5_…`
- AC2, AC4, AC9: `ShareYourBuildTests.ST16_AC2_…`, `ST16_AC4_…`, `ST16_AC9_…`
- AC3: `ST16_AC3_…` in both files
- AC5, AC6, AC10, AC11: `ShareYourBuildApiTests.ST16_AC5_…`, `ST16_AC6_…`, `ST16_AC10_…`, `ST16_AC11_…`
- `ShareYourBuildTests` needs PostgreSQL in Docker: it was skipped on the build machine and runs in CI.

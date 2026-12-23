# ST-16: Take in a finished build and email it to support

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | EP-Paid-Plans CR-14 (send first, then answer) |
| Design refs | SS-D21, SS-D22; `docs/design/SPEC.md` "Show us your build"; EP-Paid-Plans ST-11 (the support form this copies) |

## Intent
To take a builder's photos and words from the "Show us your build" page and email them to support@cutonce.build, so Robert can check the build and answer with a 50% off code, without the site storing photos or needing an admin page.

## What changes
- **New:** `POST /api/v1/share-your-build`, a multipart form.
- **The email sender** can attach files.

## Already built, kept as is
The spam check and its site key endpoint, the `Support:To` address, sending before answering (CR-14), and the promotion code box in checkout (PA-D7).

## Definition of done
This change is complete when a valid form with one to three photos arrives as one email that Robert can reply to, and nothing is stored on the server.

## Verified when
1. On UAT, a build with three photos is in Mailpit, to support@, with Reply-To the builder and the photos attached and openable.
2. A file that isn't a photo is refused, and nothing is sent.
3. A test purchase on UAT with a one-use 50% code (Robert makes it, see the handoff) charges half, opens the plan, and the same code is refused a second time.

## Requirements
1. **Fields.** `photos` (1 to 3), `planId` (a plan the site serves, free or paid), `rating` (1 to 5), `story` (1 to 5,000 characters), `displayName` (1 to 60), `email` (same check as the support form), `buildLink`, `place` and `handle` (optional, up to 500, 100 and 100), `mine` and `mayShow` (both must be true), `turnstileToken`.
2. **Photos.** JPEG only (the page converts, ST-17), at most 3 MB each and 10 MB for the whole request. The server checks each file's first bytes, not its name or declared type. Files are attached as `build-1.jpg` to `build-3.jpg`; the visitor's file names are never used.
3. **Build link.** Kept only when it is an address on this site (`SITE_URL`); anything else is left out of the email.
4. **Spam check**, as ST-11 Req 2.
5. **Email.** To `Support:To`, from `MAIL_FROM`, Reply-To the builder. Subject "Build photos: {plan name}". Plain text: plan, rating, story, name to show, place, handle, email, build link, both consents in the words the page showed, and the site's version. No visitor text goes in the subject.
6. **Answer.** Sent: 202 "Thanks. We'll look at your build and email your 50% off code, usually within a couple of days." Not sent: 503 with CR-14's words. One attempt, at most 30 seconds because of the photos.
7. **Wrong input** answers 400 with one plain sentence that names what to fix.
8. **Limits.** 5 an hour per network address, counted apart from the support form.
9. **Nothing stored.** No photo, name, address or text is written to the database, disk or logs. A failed send logs only that it failed.
10. Not in this change: making codes automatically, a list of builds, an approval page, "Built N times", or showing builds on the site.

## Assumptions
- About 10 MB fits the email service's and Gmail's limits. The build agent checks Resend's current limit and says so in the PR.

## Acceptance criteria
1. **ST-16.AC1** Given a valid form with three JPEGs, then one email goes to `Support:To` with Reply-To the builder, Req 5's text and three attachments whose bytes match.
2. **ST-16.AC2** Given no photo, four photos, a photo over 3 MB, or a PNG or text file named `.jpg`, then 400 (413 when the request is over 10 MB) and nothing is sent.
3. **ST-16.AC3** Given either consent missing, an unknown plan, a rating of 0 or 6, or an empty story, then 400 and nothing is sent.
4. **ST-16.AC4** Given a build link on another site, then the email is sent without it.
5. **ST-16.AC5** Given a failed spam check, then 400 and nothing is sent.
6. **ST-16.AC6** Given an email server that refuses, then 503, and the logs hold no address, name or story.
7. **ST-16.AC7** Given a sixth post in an hour from one address, then 429, while the support form still answers.
8. **ST-16.AC8** Given a rating of 1 and one of 5, then both get the same answer.

## Handoff to Robert (Stripe)
In the sandbox before UAT, and in live before release:
1. Make one coupon, "Build photos, 50% off": 50% off, used once.
2. For each approved build, add a promotion code to it with a limit of one use, and reply to the builder's email with the code.

Approve any real build of one of our plans, good review or bad.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

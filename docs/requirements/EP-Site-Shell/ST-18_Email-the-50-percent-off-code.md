# ST-18: Email a one-use 50% off code as soon as a build is sent

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | ST-16 (the endpoint) |
| Design refs | SS-D22, SS-D23, SS-D24; EP-Paid-Plans PA-D7 (codes in checkout), ST-04 (emails); `docs/deployment.md` "Payments (Stripe)" |

## Intent
To thank a builder by email the moment they show us a build, with a code for 50% off their next purchase that works once, without Robert making codes by hand.

## What changes
- **ST-16's send** also makes a code in Stripe, then emails it to the builder.
- **New table** of who has sent which plan, so a plan earns one code per person.
- **`StripeApi`** gains one call: make a promotion code.

## Already built, kept as is
The code box in checkout, the email look, and the email queue that tries again for 10 minutes (ST-04 Req 1).

## Definition of done
This change is complete when sending a build puts a working one-use code in the builder's inbox, and sending the same plan again can't make a second one.

## Verified when
1. On UAT, sending a tote wall build puts two emails in Mailpit: the photos to support@, and the thank-you with a code to the builder.
2. A test purchase on UAT with that code charges half and opens the plan. A second purchase with the same code is refused.
3. Sending the tote wall again from that email is refused, and Stripe's sandbox has one code for it.

## Requirements
1. **The code.** A Stripe promotion code for 50% off one purchase, limited to one use, on any paid plan, New project prices included. Stripe picks the letters. No end date.
2. **The coupon behind it** has one fixed id, `show-us-your-build-50` (named "Build photos, 50% off"; 50% off, once). If Stripe doesn't have it, the server makes it, so nobody sets it up by hand in the sandbox or in live.
3. **One per person per plan.** The table holds the person, the plan, the code and when it was sent, unique on person and plan. It goes when the person is deleted. A different plan earns another code.
4. **Order of work**, so nobody is thanked without a code and no try makes two:
   1. Check the form (ST-16). Already sent for this person and plan: 409 "You've already shown us this one. Your code is in your email."
   2. Make the code, or take the one saved by an earlier try. The request to Stripe carries an idempotency key made from the row, so a repeat returns the same code.
   3. Send Robert's email (ST-16 Req 8), with one more line: "Code sent: {code}".
   4. Mark it sent, queue the thank-you, answer 202 "Your discount code is on its way to {hidden email}." (the page puts "Thanks for showing us." above it)
   
   If step 2 or 3 fails, the answer is 503 with CR-14's words, no thank-you goes, and trying again finishes the job with the same code.
5. **The thank-you email**, in the look of the other emails, to the email in ST-16 Req 2. Subject "Your 50% off code from Cut Once". Heading "Thanks for showing us your build". Text: "Here's your code for 50% off your next purchase: {code}. Enter it at checkout. It works once, on any plan." Button "See the plans" to `/plans`. Then: "If we show your review, we'll say you got a discount for sending it." The code is large, in text that can be copied. (2026-12-27: the subject, heading and button follow the approved email design, and the second sentence now reads "It works once and takes 50% off your whole order.", since one order can hold several plans.)
6. **`GET /api/v1/share-your-build`** marks each plan that has already been sent.
7. **Same for everyone.** The rating and the words change nothing about the code.
8. **No Stripe key** (local runs): 503, and the log says why. The code is never logged.
9. **`docs/deployment.md`** says the Stripe key needs to write coupons and promotion codes.
10. Not in this change: checking photos before the code goes, taking a code back after a refund, reminders, and codes that end. Robert can turn any code off in Stripe.

## Assumptions
- Checkout already allows promotion codes together with Managed Payments, but no real one has been used. If Verified 2 fails, stop and tell Robert before ST-17 is built.

## Acceptance criteria
1. **ST-18.AC1** Given a valid form, then Stripe is asked for one promotion code with a limit of one use, and two emails go out: Robert's with the code in it, and the builder's with Req 5's words.
2. **ST-18.AC2** Given the coupon is missing in Stripe, then it is made once at 50% and the code is made after it. Given it exists, it isn't made again.
3. **ST-18.AC3** Given the same person and plan again, then 409, no email and no new code. Given another plan of theirs, then a new code.
4. **ST-18.AC4** Given two sends at the same moment, then one code exists.
5. **ST-18.AC5** Given Stripe doesn't answer, then 503 and no email at all.
6. **ST-18.AC6** Given Robert's email fails, then 503 and no thank-you. Trying again uses the same code and sends both.
7. **ST-18.AC7** Given ratings of 1 and 5, then both get the same email and discount.
8. **ST-18.AC8** Given the person is deleted, then their rows are gone.
9. **ST-18.AC9** Given any outcome, then the logs hold no code and no address.

## Handoff to Robert (Stripe)
**You don't make the coupon or any codes.** The server does. Your part is letting its key do that, once in the sandbox and once in live. Never paste a key here, on a card or in chat.

**1. Sandbox, before ST-18 is tested on UAT**
1. In the Stripe Dashboard, switch to "Cut Once sandbox" and open the API keys page.
2. Find the key the UAT server uses. If it is the standard secret key, there is nothing to change: skip to part 2.
3. If it is a restricted key, open its "..." menu and choose **Edit key**.
4. Set **Coupons** to Write and **Promotion Codes** to Write. Leave **Checkout Sessions** on Write, and everything else as it is. Save. The key itself stays the same, so the server needs no change.

**2. Live, before 0.7.0 ships**
1. If the live key exists, do steps 3 and 4 above on it, in the live account.
2. If it doesn't exist yet, include the same three Write permissions when you make it (`docs/deployment.md`, "Payments (Stripe)").

**3. Live, once, after both 0.7.0 and the first paid plan are out**
1. Send in a build on the live site and wait for the code.
2. Open a paid plan's checkout and enter the code. The price should halve. You can stop there without paying.

**Any time: turn a code off** (junk photos, for example)
1. Copy the code from your "Build photos" email.
2. In the live Dashboard, open **Products**, then **Coupons**, then the "Build photos, 50% off" coupon.
3. On that code's row, open the "..." menu and choose **Archive promotion code**.

Don't delete the coupon itself: that turns off every code already emailed.

The agent testing on UAT does the sandbox test purchase (Verified when 2). If Stripe refuses the code there, the agent stops and tells Robert.

## Questions
(none)

## Implementation notes
**Built:** the `shared_builds` table (migration `SharedBuilds`) and its service, `StripeApi.CreateBuildCodeAsync`, the `EmailTemplates.BuildCode` email, the new order of work in `ShareYourBuildController`, `sent` on each plan in `GET /api/v1/share-your-build`, and the regenerated API client. `docs/deployment.md` names the Stripe permissions.

**Choices the story left open**
- Two sends at the same moment: the second waits for the first, then gets the 409. The wait is a lock on that person and plan's row, so nobody else is held up.
- The coupon is looked up before every code, and made if missing. Trying the code first would not work: Stripe repeats a refusal for the same idempotency key.
- The idempotency key is the row's id plus the time it was made. The id alone would get an old code back after UAT's database is reset.
- "Code sent: {code}" is the line above the story in Robert's email, because the story can hold any number of lines.
- `SITE_URL` unset also answers 503, as in checkout: the thank-you's button needs it.
- The code goes to the promotion code API as `coupon`, the name in the Stripe version the app pins (`2025-03-31.basil`). Versions from 2025-09-30 call it `promotion[coupon]`.

**Not done**
- Verified when 1 to 3 need UAT and Stripe's sandbox. No real promotion code has been made or used yet.

**Limits**
- Stripe remembers an idempotency key for at least 24 hours. If it makes a code, its answer is lost, and the next try comes later than that, a second code is made. Only the second is ever emailed.
- Stripe also repeats a server error (500) for the same key, so after one of those, trying again can fail for about a day.

**Tests**
- AC1: `ShareYourBuildTests.ST18_AC1_…`, `EmailTests.ST18_AC1_…`
- AC2: `BuildCodeTests.ST18_AC2_…` (two)
- AC3, AC4, AC7, AC8: `ShareYourBuildTests.ST18_AC3_…`, `ST18_AC4_…`, `ST18_AC7_…`, `ST18_AC8_…`
- AC5: `ShareYourBuildTests.ST18_AC5_AC9_Req8_…`, `BuildCodeTests.ST18_AC5_…`
- AC6, AC9: `ShareYourBuildTests.ST18_AC6_AC9_…`; AC9 also in the AC5 test
- `ShareYourBuildTests` needs PostgreSQL in Docker: it was skipped on the build machine and runs in CI.

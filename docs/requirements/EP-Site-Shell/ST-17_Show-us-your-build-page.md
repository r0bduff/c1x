# ST-17: The "Show us your build" page

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story (replaces ST-09's "hidden until 1.1") |
| Agent | Front end |
| Size | M |
| Release | 0.7.0 |
| Depends on | ST-18 (the code and the answers), and ST-16 through it |
| Design refs | SS-D21, SS-D22, SS-D23, SS-D24; `docs/design/SPEC.md` "Show us your build"; `docs/design/mockups/share-your-build.mockup.html` for layout; the design system (`docs/design/system/`) wins on colours, buttons and sizes |

## Intent
To give anyone who has a Cut Once plan one page to send photos of the finished build and say how it went, with a code for 50% off their next purchase, so real builds reach Robert and a builder has a reason to come back.

## What changes
- **ST-09** made `/share` a 404. It becomes the "Show us your build" page.
- **Legal page:** the Privacy section says what happens to the photos.

## Already built, kept as is
The header (no new link), the links to this page (ST-19), Get my plans back, the support form's spam check and error handling, and the build page's address, which holds the size.

## Definition of done
This change is complete when a builder with a plan can send photos from a phone and be told their code is on its way, and someone with no plan on this device is shown how to get theirs back.

## Verified when
1. On UAT, on a phone with a saved tote wall build, sending three phone photos shows the thank-you and puts both emails in Mailpit.
2. With sending broken (a test), the page says so, and the photos and words are still there.
3. In a private window the page shows no form, and its button opens Get my plans back.
4. The page reads well at both sizes with no sideways scroll.

## Requirements
1. **Words.** Eyebrow "Built one?". H1 "Show us your build". Lead: "Send us photos of your finished build and we'll give you a code for 50% off your next purchase!" Below it: "Good or bad, tell us how it really went. The discount is the same."
2. **How the discount works**, a short list by the form:
   - "It's for a finished build of any plan you have, the free one included. One code for each plan."
   - "We email your code as soon as you send your build. It works once, on any plan."
   - "If we show your review, we'll say you got a discount for sending it."
3. **Fields**, in the mockup's order: Photos, Which plan, Your build link, How did it go (stars), Tell us about it, Name to show, Where you built it, Instagram or other handle. Limits and required fields as ST-16 Req 4. Differences from the mockup:
   - **No stars are chosen to start with.** The mockup starts at five.
   - **No email box.** We already have it, so by the button the page says "We'll email your code to {hidden email}. Never shown on the site." It follows the chosen plan.
   - "Tell us about it" hint: "Did every part fit? Was any step unclear?"
   - "Email me when new plans are ready" is left out: there is no email list yet.
   - "Which plan" lists only the plans this device can show us (ST-16's `GET`). With one, it is already chosen. One already sent is listed but can't be picked: "Already sent". No plan name is written in the page.
4. **Consents**, both required and unticked to start: "I took these photos and they're mine to share." and "Cut Once can show my photos, name and review on this site and its social accounts. I can ask for them to come down at any time."
5. **Photos.** Up to 3, chosen or dropped, with a small preview and a Remove button each. The browser turns each into a JPEG, at most 2,048 px on its long side and 3 MB. This also removes the location a phone saves inside a photo. A file the browser can't open says "This photo can't be read here. Save it as a JPG and try again." and the others stay.
6. **Filled in from the build.** The finish line's link (ST-19) carries the plan and the build page's address. Opened any other way, the link is empty.
7. **Sending.** The button "Send my build" can't be pressed twice. On success the form is replaced by the server's words. On a failure the page shows the server's words, keeps every field and photo, and gets a fresh spam check.
8. **No plans on this device.** In place of the form: "We can't find any plans on this device. Enter the email you bought or saved with, and we'll send your plans back. Then come back here." Button "Get my plans back" to `/resend`, and a link "See the plans" to `/plans`. The same shows on a 403.
9. **Everything already sent:** "You've shown us every plan you have. Thank you! Your codes are in your email." with the link to `/plans`.
10. **List didn't load:** "This didn't load. Reload the page to try again." Never Req 8's words, which would be wrong.
11. **No paid plan on the site:** `/share` stays the not-found page, because a code would have nothing to buy.
12. **Privacy** (Legal page): "When you send us a build, your photos and answers come to our email, and we email you a code. We keep which plan you showed us and your code. We show your photos, name and review only if we approve them, never your email. Ask on the Support page to have them taken down or deleted." The page's date moves on.
13. **Accessible.** Every field has a label, an error is tied to its field and read out, the stars and photo picker work by keyboard, and controls are at least 44 px. At 375 × 812 with touch and 1280 × 800.
14. Not in this change: showing builds on the site, links to this page (ST-19), the mockup's "How it will look" card, and "Built N times".

## Assumptions
- The build page's address holds only the plan and size, never an unlock link. If a paid plan's address ever carries a private code, it must be left out.

## Acceptance criteria
1. **ST-17.AC1** Given `/share` on a device with a plan, then it shows Req 1's and Req 2's words, no star is chosen, and no consent is ticked.
2. **ST-17.AC2** Given `/share` opened with a plan and a build address, then that plan is chosen and that address is filled in; a plan this device doesn't have is ignored.
3. **ST-17.AC3** Given a 4,000 × 3,000 px photo that carries a location, then what is sent is a JPEG no wider than 2,048 px with no location in it.
4. **ST-17.AC4** Given a missing required field, then nothing is sent, the field says what it needs, and focus moves to the first one.
5. **ST-17.AC5** Given a 202, then the thank-you replaces the form and is read out.
6. **ST-17.AC6** Given a 503, then the server's words show, and every field and photo is still there for a second try.
7. **ST-17.AC7** Given a device with no plans, or a 403 on sending, then Req 8's words show with a button to `/resend`, and there is no form.
8. **ST-17.AC8** Given two plans with different emails, then changing the plan changes the hidden email shown.
9. **ST-17.AC9** Given one plan already sent, then it can't be picked; given all sent, then Req 9's words show.
10. **ST-17.AC10** Given the list fails to load, then Req 10's words show.
11. **ST-17.AC11** Given a site that lists only the tote wall, then `/share` is the not-found page.
12. **ST-17.AC12** Given the page by keyboard alone and at both sizes, then a build can be sent and nothing scrolls sideways.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

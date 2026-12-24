# ST-17: The "Show us your build" page

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story (replaces ST-09's "hidden until 1.1") |
| Agent | Front end |
| Size | M |
| Release | 0.7.0 |
| Depends on | ST-18 (the code and the answers), and ST-16 through it |
| Design refs | SS-D21 to SS-D25; `docs/design/SPEC.md` "Show us your build"; `docs/design/mockups/share-your-build.mockup.html` (approved by Robert, 2026-12-23) for layout and words; the design system (`docs/design/system/`) wins on colours, buttons and sizes |

## Intent
To give anyone who has a Cut Once plan one page to send photos of the finished build and say how it went, with a code for 50% off their next purchase, so real builds reach Robert and a builder has a reason to come back.

## What changes
- **ST-09** made `/share` a 404. It becomes the "Show us your build" page.
- **Legal page:** the Privacy section says what happens to the photos.

## Already built, kept as is
The header (no new link), the links to this page (ST-19), the Get my plans back page and its request, the support form's spam check and error handling, and the build page's address, which holds the size.

## Definition of done
This change is complete when a builder with a plan can send photos from a phone and be told their code is on its way, and someone with no plan on this device is shown how to get theirs back.

## Verified when
1. On UAT, on a phone with a saved tote wall build, sending three phone photos shows the thank-you and puts both emails in Mailpit.
2. With sending broken (a test), the page says so, and the photos and words are still there.
3. In a private window the page shows no build form. Entering an email in its box puts the "Get my plans back" email in Mailpit.
4. The page matches the approved mockup at both sizes, with no sideways scroll.

## Requirements
1. **Opener**, on the drafting grid like Home's. Eyebrow "Built one?". H1 "Show us your build." Lead: "Show us your build and we'll give you a code for 50% off your next purchase!" Three steps, numbered 01 to 03: "Add photos of your finished build.", "Tell us how it went, good or bad.", "Check your email for your code." Beside it (under it on a phone) the ticket: "Your code", "50% off", "your next purchase", "Works once", "Any plan".
2. **Under the Send button**, one short note: "We'll email your code to {hidden email}. Your email is never shown on the site." Then "One code for each plan, the free one included. If we show your review, we'll say you got a discount for sending it." The hidden email follows the chosen plan. There is no email box in this form. Until a plan is chosen, the first sentence reads "We'll email your code to the email for the plan you pick."
3. **Three numbered cards**, limits and required fields as ST-16 Req 4:
   - **1, Your build.** "Which plan did you build?", a dropdown of only the plans this device can show us (ST-16's `GET`), each with "(bought)" or "(free)" after its name. With one, it is already chosen; with more, none is, and it reads "Choose a plan". One already sent is listed, greyed out, as "(already sent)". Hint: "Only the plans you've claimed or bought are listed." No plan name is written in the page's code. Then three photo boxes, "Add a photo", with "Up to 3. The whole build, in good light."
   - **2, How did it go?** Five stars, none chosen to start with. "Tell us about it", hint "Did every part fit? Was any step unclear?"
   - **3, About you.** "Name to show", hint "First name and last initial." "Where you built it" and "Instagram or other handle", both "Optional." Then the consents.
4. **Consents**, both required and unticked to start: "I took these photos and they're mine to share." and "Cut Once can show my photos, name and review on this site and its social accounts. I can ask for them to come down at any time."
5. **Photos.** Up to 3, chosen or dropped, with a small preview and a Remove button each. The browser turns each into a JPEG, at most 2,048 px on its long side and 3 MB. This also removes the location a phone saves inside a photo. A file the browser can't open says "This photo can't be read here. Save it as a JPG and try again." and the others stay.
6. **The build link is sent but never shown.** The finish line's link (ST-19) carries the plan and the build page's address, as `/share?plan=<id>&build=<address>`. It goes with the form only while that plan is the one chosen. Otherwise the page sends the address of this device's saved build of the chosen plan (`GET /api/v1/me`), or nothing if there is none.
7. **Sending.** The button "Send my build" can't be pressed twice. On success the opener and form are replaced by the thank-you: H1 "Thanks for showing us.", the server's words, the ticket with "On its way", and the "Your next build" card. On a failure the page shows the server's words, keeps every field and photo, and gets a fresh spam check.
8. **No plans on this device.** In place of the form: "We can't find any plans on this device. Enter the email you bought or saved with, and we'll send your plans back. Then come back here." Below it a card "Get your plans back" with a "Your email" box, a button "Get my plans back", and a link "See the plans" to `/plans`. The box does what `/resend` does: the same request, the same answer whether or not the email is known, and the same error. The same shows on a 403.
9. **Everything already sent:** H1 "All shown.", "You've shown us every plan you have. Thank you! Your codes are in your email.", and the "Your next build" card. That card, here and in Req 7, is the finish line's: up to two paid plans on sale that this device hasn't bought, and "See the plans" to `/plans`. With none left to buy, only the button shows.
10. **List didn't load:** "This didn't load. Reload the page to try again." Never Req 8's words, which would be wrong.
11. **No paid plan on the site:** `/share` stays the not-found page, because a code would have nothing to buy.
12. **Privacy** (Legal page): "When you send us a build, your photos, your answers and a link to your build's plan and size come to our email, and we email you a code. We keep which plan you showed us and your code. We show your photos, name and review only if we approve them, never your email. Ask on the Support page to have them taken down or deleted." The page's date moves on.
13. **Accessible.** Every field has a label, an error is tied to its field and read out, the stars and photo picker work by keyboard, and controls are at least 44 px. At 375 × 812 with touch and 1280 × 800.
14. Not in this change: showing builds on the site, links to this page (ST-19), and "Built N times". The mockup's top bar and orange dashed outlines are notes for the reader, not part of the page.

## Assumptions
- The build page's address holds only the plan and size, never an unlock link. If a paid plan's address ever carries a private code, it must be left out.

## Acceptance criteria
1. **ST-17.AC1** Given `/share` on a device with a plan, then it shows Req 1's and Req 2's words, no star is chosen, no consent is ticked, and no build link shows.
2. **ST-17.AC2** Given `/share` opened with a plan and a build address, then that plan is chosen and that address is sent. Given another plan is then picked, that address isn't sent. A plan this device doesn't have is ignored.
3. **ST-17.AC3** Given a 4,000 × 3,000 px photo that carries a location, then what is sent is a JPEG no wider than 2,048 px with no location in it.
4. **ST-17.AC4** Given a missing required field, then nothing is sent, the field says what it needs, and focus moves to the first one.
5. **ST-17.AC5** Given a 202, then the thank-you replaces the form and is read out, and "Your next build" shows no plan they already bought.
6. **ST-17.AC6** Given a 503, then the server's words show, and every field and photo is still there for a second try.
7. **ST-17.AC7** Given a device with no plans, or a 403 on sending, then Req 8's words and email box show, and there is no build form. Sending an email there asks for the same link as `/resend` and shows the same answer.
8. **ST-17.AC8** Given two plans with different emails, then changing the plan changes the hidden email shown.
9. **ST-17.AC9** Given one plan already sent, then it can't be picked; given all sent, then Req 9's words show.
10. **ST-17.AC10** Given the list fails to load, then Req 10's words show.
11. **ST-17.AC11** Given a site that lists only the tote wall, then `/share` is the not-found page.
12. **ST-17.AC12** Given the page by keyboard alone and at both sizes, then a build can be sent and nothing scrolls sideways.

## Questions
(none)

## Implementation notes
**Built:** the page at `/share` (`web/src/app/pages/share-build/`): the page, the 50% off ticket (its own component, for ST-19) and the photo-to-JPEG step. `shareYourBuild()` and `sendBuild()` on the API client. The support form's spam check moved to `core/spam-check.ts`, so both forms use it. The Privacy sentence, and the Legal date (December 24, 2026). No back-end change.

**Choices the story left open**
- ST-19's link is `/share?plan=<id>&build=<address>`. The address may be a path or a full address; the page sends it in full.
- A missing field says what it needs in the server's words, shortened for the story and name boxes. The stars sit under a "Your rating" label.
- A missing field is checked in the page's order, so focus goes to the topmost one.
- Photos are redrawn at JPEG quality 0.85, lower only if one is still over 3 MB. A see-through picture gets a white background.
- The plans list failing shows Req 10's words too. While the list has no paid plan, the tab title is the not-found page's.
- "Paid plan on sale" in "Your next build" is a released, live paid plan.
- This device's saved build is sent with its version when that is older than the plan's newest, as My plans links it (CR-13).
- The grid runs up behind the header from the page's own styles; the header is unchanged.

**Not done**
- Verified when 1 to 3 need UAT (Mailpit and a real phone).

**Tests** (`web/e2e/share-build.spec.ts`, phone and desktop)
- AC1 to AC12: `ST17_AC1…` to `ST17_AC12…`; Privacy: `ST17_Req12…`
- AC11 is also `share-removed.spec.ts`.
- Also changed: `saved-build.spec.ts` `DF010_AC4` failed once on CI for this PR. It now clicks the tick rather than `check()`s it, because the refused save can clear the box before `check()` reads it back.

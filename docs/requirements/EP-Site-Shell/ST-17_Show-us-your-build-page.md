# ST-17: The "Show us your build" page

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story (replaces ST-09's "hidden until 1.1") |
| Agent | Front end |
| Size | M |
| Release | 0.7.0 |
| Depends on | ST-16 (the endpoint) |
| Design refs | SS-D21, SS-D22; `docs/design/SPEC.md` "Show us your build"; `docs/design/mockups/share-your-build.mockup.html` for layout; the design system (`docs/design/system/`) wins on colours, buttons and sizes |

## Intent
To give anyone who built a Cut Once plan one page to send photos and say how it went, with 50% off another plan for doing it, so real builds reach Robert and a builder has a reason to come back.

## What changes
- **ST-09** made `/share` a 404. It becomes the "Show us your build" page.
- **EP-Builds-and-Guide ST-02 Req on the finish line:** "Built it? Send a photo" opened an email. It becomes "Built it? Show us and get 50% off another plan" and opens the page.
- **Footer (ST-05):** "Show us your build" joins the Site column, after About.
- **Legal page:** the Privacy section says what happens to the photos.

## Already built, kept as is
The header (no new link), the support form's spam check and error handling, and the build page's address, which holds the size.

## Definition of done
This change is complete when a builder can get to the page from the end of a build, send photos from a phone, and be told their code is coming.

## Verified when
1. On UAT, from the end of a tote wall build on a phone, the link opens the page with the plan and size filled in, and sending three phone photos shows the thank-you and puts the email in Mailpit.
2. With sending broken (a test), the page says so, and the photos and words are still there.
3. The page reads well at both sizes with no sideways scroll.

## Requirements
1. **Words.** Eyebrow "Built one?". H1 "Show us your build". Lead: "Send us photos of your finished build and get 50% off another plan." Below it: "Good or bad, tell us how it really went. The discount is the same."
2. **How the discount works**, a short list by the form:
   - "It's for a finished build of any of our plans, the free one included."
   - "We look at every build, then email you a code. It works once, on any paid plan."
   - "If we show your review, we'll say you got a discount for sending it."
3. **Fields**, in the mockup's order: Photos, Which plan, Your build link, How did it go (stars), Tell us about it, Name to show, Where you built it, Email, Instagram or other handle. Limits and required fields as ST-16 Req 1. Differences from the mockup:
   - **No stars are chosen to start with.** The mockup starts at five.
   - Email hint: "Never shown. We send your code here."
   - "Tell us about it" hint: "Did every part fit? Was any step unclear?"
   - "Email me when new plans are ready" is left out: there is no email list yet.
   - "Which plan" lists the plans from the shared plans service. No plan name is written in the page.
4. **Consents**, both required and unticked to start: "I took these photos and they're mine to share." and "Cut Once can show my photos, name and review on this site and its social accounts. I can ask for them to come down at any time."
5. **Photos.** Up to 3, chosen or dropped, with a small preview and a Remove button each. The browser turns each into a JPEG, at most 2,048 px on its long side and 3 MB. This also removes the location a phone saves inside a photo. A file the browser can't open says "This photo can't be read here. Save it as a JPG and try again." and the others stay.
6. **Filled in from the build.** The finish line's link carries the plan and the build page's address. Opened any other way, the plan is unchosen and the link is empty.
7. **Sending.** The button "Send my build" can't be pressed twice. On success the form is replaced by the server's words. On a failure the page shows the server's words, keeps every field and photo, and gets a fresh spam check.
8. **Privacy** (Legal page): "When you send us a build, your photos and answers come to our email. We show your photos, name and review only if we approve them, never your email. Ask on the Support page to have them taken down or deleted." The page's date moves on.
9. **Accessible.** Every field has a label, an error is tied to its field and read out, the stars and photo picker work by keyboard, and controls are at least 44 px. At 375 × 812 with touch and 1280 × 800.
10. Not in this change: showing builds on the site, the mockup's "How it will look" card, "Built N times", and links in the header or on Home.

## Assumptions
- The build page's address holds only the plan and size, never an unlock link. If a paid plan's address ever carries a private code, it must be left out.

## Acceptance criteria
1. **ST-17.AC1** Given `/share`, then it shows Req 1's and Req 2's words, no star is chosen, and no consent is ticked.
2. **ST-17.AC2** Given the finish line's link on a tote wall build, then it opens `/share` with that plan chosen and that address filled in.
3. **ST-17.AC3** Given a 4,000 × 3,000 px photo that carries a location, then what is sent is a JPEG no wider than 2,048 px with no location in it.
4. **ST-17.AC4** Given a missing required field, then nothing is sent, the field says what it needs, and focus moves to the first one.
5. **ST-17.AC5** Given a 202, then the thank-you replaces the form and is read out.
6. **ST-17.AC6** Given a 503, then the server's words show, and every field and photo is still there for a second try.
7. **ST-17.AC7** Given the footer, then its Site column has "Show us your build" to `/share`, and the header has no such link. ST-05's test for the opposite is changed.
8. **ST-17.AC8** Given the page by keyboard alone and at both sizes, then a build can be sent and nothing scrolls sideways.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

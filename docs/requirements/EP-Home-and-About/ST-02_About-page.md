# ST-02: About page and coffee card

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | EP-Site-Shell header and footer (the page sits between them); tokens and fonts |
| Design refs | Revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`), boards `About`, `AboutPhone` (HA-D15); before that: Canvas boards `About`, `AboutPhone`; HA-D6, HA-D8 |

## Intent
To tell visitors who is behind C1X and how to reach him, with a coffee card for anyone who wants to say thanks, so the user can trust the plans and know where to send a question or a plan idea, because a site that gives away plans needs a face and a contact.

## Definition of done
This story is complete when `/about` shows Robert's story, the coffee card and the support address at phone and desktop size, and the coffee card is a piece the home page can reuse.

## Verified when
1. `/about` shows "About", Robert's paragraph signed "— Robert", the coffee card and "Questions or a plan idea?" with the support address.
2. Tapping the support address opens a new email to support@cutonce.build.
3. With no tip link set, the coffee card says "The tip jar opens soon." and nothing reads "[Your tip link]".

## Requirements
1. Route `/about`, browser tab title "About · Cut Once". The shell's header marks About as the current page.
2. **Story block:** the only `h1` on the page, "About" (the "Measure twice. / Cut once." heading is gone, HA-D15); the paragraph "C1X started with one wall of tote shelving in my own basement. I wanted plans I could size to my space instead of redrawing someone else's, so I built the tool to do it." (22/32 on desktop); the sign-off "— Robert".
3. **Photo:** a 4:3 panel beside the story (below it on phones) with the label "The first tote wall". It is a placeholder until Robert hands over the picture (Question 4 in the epic); swapping it in is a later change, not part of this story.
4. **Coffee card:** a charcoal card with a cup icon, the heading "Fueled by coffee.", "If one saved you a sheet of plywood, you can buy me a coffee." and an orange button "Buy me a coffee" (wording from the revised design). It has the page anchor `#coffee`. The tip link is the constant the home page already has (with its "The tip jar opens soon." line); move it to one shared place both pages import, and add no new setting. 0.13 fills it; while it is empty the button is replaced by the line "The tip jar opens soon." (HA-D8). The card is its own piece so ST-06 can reuse it.
5. **Questions card:** "Questions or a plan idea?", "Tell me what you'd build next, or where a plan tripped you up." and the address `support@cutonce.build` as a mail link.
6. Headings go h1, then h2 for each card (the design's h3 under no h2 is corrected).
7. **Phone:** one column: story, photo, coffee card, questions card; button and mail link are at least 44 px tall; the heading drops to 56 px; no sideways scroll at 360 or 375 px.
8. Not in this story: the real photo, the real tip link, a contact form, the support page (EP-Site-Shell).

## Assumptions
- The shell epic supplies the header, footer and tokens.
- support@cutonce.build forwards to Robert (set up 2026-12-12).

## Acceptance criteria
1. **ST-02.AC1** Given `/about`, when it loads, then the tab title is "About · Cut Once", there is exactly one `h1` reading "About", no text reads "Measure twice", and the story paragraph and "— Robert" appear.
2. **ST-02.AC2** Given no tip link, when the page loads, then the coffee card shows "The tip jar opens soon." and no button; given a tip link, then it shows "Buy me a coffee" opening that link in a new tab with `rel="noopener"`.
3. **ST-02.AC3** Given `/about#coffee`, when it loads, then the coffee card is scrolled into view.
4. **ST-02.AC4** Given the questions card, then the support address is a `mailto:` link to `support@cutonce.build`.
5. **ST-02.AC5** Given the page, then headings run h1 then h2 with no level skipped, and no text reads "[Your tip link]".
6. **ST-02.AC6** At 375 × 812 with touch the order is story, photo, coffee card, questions card; at 1280 × 800 the photo sits beside the story; no sideways scroll at 360 or 375 px, targets are at least 44 px, and the console is clean.

## Questions
1. The approved About card says "The tip jar opens soon." until the tip link exists (0.7, with payments). Keep that line, or leave the coffee card off About until the link exists? This story keeps the line, as designed.

## Implementation notes
**Built.** `/about` (tab title "About · Cut Once") in `web/src/app/pages/about/`: story block with the single `h1`, the 4:3 "The first tote wall" placeholder, the coffee card, and the questions card with the `support@cutonce.build` mail link. The coffee card is its own component, `web/src/app/about/coffee-card.*` (`<app-coffee-card>`), so ST-06 can reuse it; the page puts `id="coffee"` on it, and the router's existing anchor scrolling does the rest. The tip link moved to `web/src/app/about/tip-url.ts` (`TIP_URL`, still empty); `home.ts` now imports it from there.

**Left open by the story, my call.** The eyebrow above the h1 reads "Who's behind this" (the story gives none). The page uses the shared `page-wide` width and the site's one 900 px breakpoint: story left and photo right on desktop, then the two cards side by side below; one column on phones. The page is not wrapped in the text-page frame because it has a two-column layout.

**Not done.** The Home page still shows its own old About section (heading "Measure twice. Cut once.", `h3`, "Free to use. Fueled by coffee."); replacing it with the shared card is ST-06. The real photo and tip link are out of scope (requirement 8).

**Tests.** Unit (`web/src/app/pages/about/about.spec.ts`) and browser at phone and desktop (`web/e2e/about.spec.ts`, plus a 360 px check; screenshots in `test-results/shots/<size>-about.png`): AC1 `ST02_AC1_…`, AC2 `ST02_AC2_…` (no link, and a link opening in a new tab with `noopener`, unit only for the link case since the tip link is empty), AC3 `ST02_AC3_…` (`/about#coffee` in view), AC4 `ST02_AC4_…`, AC5 `ST02_AC5_…`, AC6 `ST02_AC6_…` (order, photo beside story, no sideways scroll, 44 px, clean console via the shared fixture).

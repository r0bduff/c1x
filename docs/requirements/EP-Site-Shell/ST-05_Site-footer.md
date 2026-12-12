# ST-05: Site footer

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-03 (the shared plan list), ST-02 (buttons and links) |
| Design refs | [decisions.md](decisions.md) SS-D3, SS-D5, SS-D7; artifact board "Footer · used on every page"; EP-Release-Pipeline ST-04 (production version in the footer); the footer inside `web/src/app/app.html` |

## Intent
To give every page one footer with the plans, the site's pages, the legal pages and a way to reach Robert, so the user can find the rules, the safety notes and a human from anywhere on the site, because those links are what people look for at the bottom of a page.

## Definition of done
This story is complete when every page ends in the new footer, wide as columns and on a phone stacked, with working links, `support@cutonce.build`, and in production the version number.

## Verified when
1. At 1280 × 800 the footer shows the C1X banner with its tagline and a "Buy me a coffee" button, then columns Plans, Site, Help and Legal, then a bottom line with the copyright and the safety note.
2. At 375 × 812 the same content stacks in one column with every link easy to tap.
3. In production the footer also shows `v<version>`; in UAT it does not (the UAT banner does).

## Requirements
1. **Brand block.** The C1X banner (`c1x-banner.svg`, 44 px tall, linking to `/`, `alt="C1X"`), the line "Woodworking plans, sized to you. Free. No account." (17/26, `--graphite`, max 300 px wide) and an outlined **Buy me a coffee** button (44 px) linking to `/about#coffee`.
2. **Columns** (each: a label in `--orange-ink` `.type-label`, then links 16 px, `--ink`, at least 36 px tall on desktop and 44 px on phones):
   - **Plans:** the plans from the shared plan list (ST-03) in the API's order. A `live` plan is a link to its page; a `coming` plan is plain `--graphite` text (no chip here, the words "in the shop" are not repeated); then **All plans →** to `/plans`. If the list is empty only "All plans →" shows.
   - **Site:** Home (`/`), About (`/about`).
   - **Help:** Support (`/support`) and the address `support@cutonce.build` as a `mailto:` link in mono. (Not in the artifact's footer; added at Robert's request, SS-D7.)
   - **Legal:** Safety (`/legal#safety`), Terms (`/legal#terms`), Privacy (`/legal#privacy`).
3. **Bottom line** under a hairline: left "© 2026 C1X · Cut Once" (mono 12 px, `--graphite`); right "Build safely: check every measurement and anchor tall builds. Safety notes" with "Safety notes" linking to `/legal#safety`. The year is written as in the design, not computed.
4. **Production version.** In production the footer shows `v<version>` from the health call, in the footer's small text style, exactly as EP-Release-Pipeline ST-04 specifies (nothing shows in UAT or if the call fails). Keep the existing behaviour and its tests.
5. **Layout.** Wide (900 px and up): the brand block takes about twice the width of a link column; columns wrap if the window is narrow. Phone: one column in the order brand block, Plans, Site, Help, Legal, bottom line. Paper background, a hairline above the footer, content in the 1320 px column with the page side padding.
6. **Replaces the current footer** in the app shell: remove its "Show us your build" button and the old styles.
7. No plan name, id or page address is written in the footer's code (SS-D5).
8. Not in this story: the real tip link behind "Buy me a coffee" (it goes to the About page's coffee box; 0.13 sets the real link), and the pages the links point to.

## Assumptions
- ST-03 is merged: the shared plan list and plan-to-address function exist.
- `/about`, `/plans`, `/legal` and `/support` are built by other stories or epics; this story checks where the links go, not what the pages show.

## Acceptance criteria
1. **ST-05.AC1** Given any page at 1280 × 800, when scrolled to the end, then the footer shows the brand block, the four columns in the order Plans, Site, Help, Legal, and the bottom line with the safety link.
2. **ST-05.AC2** Given a recorded plan list of one live and two coming plans, when the footer renders, then the live plan is a link to its page, the coming plans are plain text, "All plans →" links to `/plans`, and the order follows the API's.
3. **ST-05.AC3** Given the footer's Help and Legal columns, when each link is read, then Support goes to `/support`, the address is a `mailto:support@cutonce.build` link, and Safety, Terms and Privacy go to `/legal#safety`, `/legal#terms` and `/legal#privacy`.
4. **ST-05.AC4** Given the health call returning environment `Production` and version `0.4.0`, when the footer renders, then it shows "v0.4.0"; given `UAT`, or a failed call, then no version shows in the footer.
5. **ST-05.AC5** Given a phone (375 × 812, touch), when the footer renders, then it is one column in the stated order, every link is at least 44 px high, and nothing scrolls sideways at 360 px (browser tests at both sizes; screenshots at both sizes in the PR).
6. **ST-05.AC6** Given the app, when searched for "Show us your build", then the footer no longer contains it.
7. **ST-05.AC7** Given a made-up plan list, when the footer renders, then it lists that plan; a check shows no plan name or id is in the footer's source.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
(filled in by the build agent)

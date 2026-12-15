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
**Built.** A new `SiteFooter` component (`web/src/app/layout/site-footer/`) replaces the footer inside `app.html`; the old footer styles are gone from `app.css`. It reads the shared plan list (`PlansService`) and the existing health result (`HealthService.build`), so no new calls are made and the "once per page load" behaviour and its tests are unchanged. Brand block, Plans / Site / Help / Legal columns and the bottom line follow Requirements 1 to 5. The old footer had no "Show us your build" button left (ST-09 removed it), so there was nothing more to delete for Req 6.

**Decisions the story left open.**
- The hairline above the footer runs the full page width; the content inside sits in the 1320 px column with 32 px side padding (24 px below 900 px).
- Wide layout is a wrapping flex row: brand block grows twice as fast as a column (basis 352 px against 176 px). The 176 px column width is what lets `support@cutonce.build` in mono 14 px fit without breaking.
- The stacked layout starts at the header's breakpoint, 899.98 px, not at phone width.
- On phones (and any touch screen) every footer link is at least 44 px tall; on phones also 44 px wide, because the existing smoke test (`smoke.spec.ts`, "every button and link is at least 44 × 44") counts short words such as "Home".
- The "Safety notes" link in the bottom line is an ordinary inline link on desktop (it is not in a column, so the 36 px rule does not apply to it).
- `v<version>` sits in the bottom line beside the copyright, still `.site-footer .version` with `type-small`.

**Changed existing tests.** The footer now repeats the `support@cutonce.build` and `/legal#safety` links that the Legal and Support pages also show, so `e2e/legal.spec.ts` (ST06_AC4) and `e2e/support.spec.ts` (ST07_AC1, AC2, AC4) now look for them inside `main`. What they check is unchanged.

**Not done / out of scope.** The real tip link behind "Buy me a coffee" (Req 8); the destination pages. The Home page's own "Show us your build" buttons are the Home epic's, not the footer's.

**Tests.**
- ST05.AC1: `site-footer.spec.ts` (unit, content and order) and `e2e/site-footer.spec.ts` "ST05_AC1" (layout at both sizes).
- ST05.AC2: unit "ST05_AC2" (one live and two coming, order kept; empty and failed list) and e2e "ST05_AC2" (recorded list).
- ST05.AC3: unit "ST05_AC3" and e2e "ST05_AC3" (links followed).
- ST05.AC4: unit "ST05_AC4" (Production, UAT, failed call) and the existing `app.spec.ts` ST04 tests, which still pass unchanged.
- ST05.AC5: e2e "ST05_AC5" (link heights, no sideways scroll at 360 px, screenshots `test-results/shots/<size>-site-footer.png`) plus the existing smoke tests.
- ST05.AC6: unit and e2e "ST05_AC6".
- ST05.AC7: unit "ST05_AC7" (made-up plan list) and `scripts/viewer-generic.test.mjs` "ST05_AC7" (no plan name, id or plan word in the footer's source).

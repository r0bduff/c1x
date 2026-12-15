# ST-09: "Show us your build" hidden until 1.1

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-08 (so the removed address lands on the 404 page) |
| Design refs | [decisions.md](decisions.md) SS-D3, SS-D12; epic.md Q4; artifact page "1.1 · Show us your build"; `web/src/app/pages/share/` |

## Intent
To take the old "Show us your build" page out of the site until accounts exist, so the user never meets a form that goes nowhere, because submissions, ratings and photos are planned for release 1.1 and the page was built from an older design.

## What changes
- **Before:** `/share` shows the "Show us your build" page and form (built from the older mockup, with an example link on the old address), and the header and footer link to it.
- **After:** no link anywhere in the shell leads to it, `/share` shows the 404 page, and the page's code, styles and tests are gone. Release 1.1 rebuilds it from the artifact's "Show us your build" boards.

## Definition of done
This change is complete when nothing in the app links to or serves the old page and the 404 page answers at `/share`.

## Verified when
1. Neither the header, the footer nor the phone menu has a "Show us your build" link.
2. `/share` shows "Measured twice. Still not here."
3. The tests for the old page are gone and the rest still pass.

## Requirements
0. This story owns deleting the `/share` route and page; the Home epic only removes its own links to it. `/share` reaches the 404 page by whichever route catches it (the `**` route, or the plan page's unknown-plan case); either renders ST-08's component.
1. Remove the `/share` route, `web/src/app/pages/share/` (page, template, styles, tests) and its browser tests and fixtures. Remove any helper only that page used.
2. Search the app for other links to `/share` or the words "Show us your build" (for example the home page's "Built with C1X" strip). The shell's header and footer are covered by ST-03 and ST-05. Anything on a page another epic owns (Home) is **not** edited here: list it in the PR so that epic's story removes it, and note it under Implementation notes.
3. Not in this story: building the new page (1.1), or deleting the older mockup file in `docs/design/mockups/`.

## Assumptions
- ST-03 and ST-05 have removed the header and footer links (or are merged in the same release).
- ST-08 is merged, so `/share` falls through to the 404 page.

## Acceptance criteria
1. **ST-09.AC1** Given `/share` at 1280 × 800 and at 375 × 812, when it loads, then the 404 page shows and the address stays `/share`.
2. **ST-09.AC2** Given the app's source, when searched for `/share` and "Show us your build", then the only matches are on pages owned by other epics, each listed in the PR.
3. **ST-09.AC3** Given the test suites, when run, then the whole unit and browser suites pass with the old page's tests gone, at both sizes.
4. **ST-09.AC4** Given the header and footer at both sizes, when their links are listed, then none goes to `/share`.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
**Built.** Deleted `web/src/app/pages/share/` (page, template, styles; it had no unit test) and the `share` route, so `/share` now falls to the `**` route and renders ST-08's 404 page with the address kept. Removed the "Show us your build" link from the header bar and phone menu (`site-header.ts`) and from the footer (`app.html`). Browser tests: dropped `/share` from the smoke routes and the screenshot list; the smoke test that needed a page to add a 500px element to now uses `/support`. New `web/e2e/share-removed.spec.ts`.

**Decision left open by the story:** ST-03 and ST-05 had not yet removed the header and footer links, so this story removed them (AC4 needs them gone).

**Left for the Home epic (not edited here):** `web/src/app/pages/home/home.html` line 96 (a "Show us your build" button) and line 124 (the "Be the first" card link), both `routerLink="/share"`, and the `BuildStory` comment in `home.ts` (line 50). Until Home's story removes them they lead to the 404 page.

**Tests per AC:** AC1 `ST09_AC1_share_shows_the_404_page_and_keeps_its_address`; AC4 `ST09_AC4_no_header_or_footer_link_goes_to_share`; AC3 the full unit and browser suites at both sizes; AC2 the search above (remaining matches are Home's, listed).

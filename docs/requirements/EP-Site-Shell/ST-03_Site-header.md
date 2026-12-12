# ST-03: Site header

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-02 (the focus ring and buttons it defines) |
| Design refs | [decisions.md](decisions.md) SS-D1, SS-D3, SS-D4, SS-D5, SS-D6; artifact board "Header · used on every page"; the header at the top of every page board; `web/src/app/layout/site-header/`; EP-Release-Pipeline ST-04 (UAT banner sits above the header) |

## Intent
To give every page one header with the Cut Once logo, the main links and a "Plan your build" button, on a phone and on a desktop, so the user can always tell where they are and start a plan in one tap, because the site now has several kinds of page and no way to move between them.

## Definition of done
This story is complete when every page shows the new header, wide above 900 px and the Menu version below, with the current page marked, and the link bar's links and the button go where the design says.

## Verified when
1. At 1280 × 800 the header shows the logo on the left and, on the right, a pill bar "Home · Plans · About" and an orange "Plan your build" button; the current page's link is marked.
2. At 375 × 812 the header shows the smaller logo and a "Menu" pill; tapping it opens the links and the button under the bar, and "Close" puts it away.
3. "Plan your build" goes to the plan's page while exactly one plan is live.

## Requirements
1. **Wide layout (900 px and up).** Inside the 1320 px column with 32 px side padding and 16 px above and below: the logo (`cut-once-logo.svg`, about 150 px wide, `alt="Cut Once"`, linking to `/`) on the left; on the right a `--paper-tint` pill bar with 4 px inner padding holding **Home**, **Plans** and **About** (15 px, weight 600, 40 px tall, 16 px side padding); then the orange pill button **Plan your build** (48 px). The current page's link is `--orange-ink` text on a `--paper` inner pill and carries `aria-current="page"`. The header sits in the page and scrolls away with it. The UAT banner stays above it (EP-Release-Pipeline ST-04).
2. **Links.** Home → `/`; Plans → `/plans`; About → `/about`. (The Plans menu that opens from "Plans" is ST-04.) The pages behind `/plans` and `/about` are built by another epic; this story only links.
3. **Current page.** Home is current only on `/`. Plans is current on `/plans` and on any plan's page (the plan page address, e.g. `/tote-wall`, and later its build page). About is current on `/about`. On Legal, Support and the 404 page no link is current. The query string never changes which link is current.
4. **"Plan your build".** Goes to the live plan's page when the plan list (below) holds exactly one `live` plan, otherwise to `/plans` (also while the list is loading and if it failed) (SS-D6). It is hidden on a plan's page and on its build page, where the page has its own main action. Which addresses count as plan pages comes from the plan list (`/<plan id>`, today `/tote-wall`).
5. **The one list of plans.** Add `web/src/app/core/plans.service.ts`, a root-provided service that loads `GET /api/v1/plans` once per page load and shares the result with the header, the Plans menu (ST-04) and the footer (ST-05): the plans in the API's order, each with its name, id and status, (cached with `shareReplay(1)`), and a single function that turns a plan into its page address. This is the only plans service in the app: the Home and Plan page epics extend it and never write their own. If the call fails the list is empty and nothing shows an error. The tote-wall page address is not written anywhere else in the header or footer.
6. **Phone layout (below 900 px).** A 64 px bar with the logo (about 112 px wide) on the left and a **Menu** pill on the right (48 px tall including its hamburger icon, `--paper-tint`, 44 px minimum target) with a hairline below the bar. Tapping Menu opens the links **under the bar**, pushing the page down (SS-D4): Home, Plans, About as large rows (Barlow Condensed 800, uppercase, 32 px, 56 px tall, hairline above each row, current one in `--orange-ink`), then the **Plan your build** button (52 px, left aligned, hidden where the wide layout hides it). The button reads **Close** with an × icon while open. Escape closes it; choosing a link closes it; resizing past 900 px closes it. `aria-expanded` and `aria-controls` are set on the button.
7. **Floating placement.** The header can be told to float over the top of the page instead of sitting in it: no background, the logo hidden (the page shows its own), the link bar and button pinned top-right. When floating on a phone, the Menu pill floats top-right and the opened menu fills the width with a `--paper` background. This story builds and tests the switch (with a test page); the Home epic decides which page uses it.
8. **Keyboard and touch.** Every link and button is reachable by Tab in reading order, shows the focus ring (ST-02), and is at least 44 px high on touch. Nothing is hover-only.
9. **Replaces the current header.** Remove the old header's "How it works" and "Show us your build" links and its full-screen menu sheet; delete the code and styles that nothing uses. The old header's fixed link bar on the home page goes with it.
10. Not in this story: the Plans menu (ST-04), the footer (ST-05), and any change to page content.

## Assumptions
- ST-02 is merged: the shared buttons, focus ring and page widths exist.
- `GET /api/v1/plans` answers as it does today (EP-Plan-Engine ST-08).

## Acceptance criteria
1. **ST-03.AC1** Given a desktop (1280 × 800) on `/`, when the header renders, then the logo, a bar with Home, Plans and About, and the orange "Plan your build" button are on one row, Home is marked current (`aria-current="page"`), and the logo links to `/`.
2. **ST-03.AC2** Given a phone (375 × 812, touch) on `/`, when the page loads, then only the logo and the Menu pill show; when Menu is tapped, then Home, Plans, About and "Plan your build" show under the bar, the button reads "Close" with `aria-expanded="true"`, and the page below moves down rather than being covered.
3. **ST-03.AC3** Given the menu open on a phone, when Escape is pressed, a link is tapped, or the window is widened past 900 px, then the menu closes (the link tap also navigates).
4. **ST-03.AC4** Given the plan list holds one live plan (the recorded response with `tote-wall`), when "Plan your build" is clicked, then the address becomes `/tote-wall`; given two live plans, the call failing, or the list not loaded yet, then it goes to `/plans`.
5. **ST-03.AC5** Given `/tote-wall?bays=6`, `/plans`, `/about`, `/legal`, `/support` and an unknown address, when each loads, then Plans is current on the first two, About on `/about`, and no link is current on the last three; "Plan your build" is absent on `/tote-wall`.
6. **ST-03.AC6** Given a made-up plan list (one plan with a different id and name), when the header renders, then "Plan your build" goes to that plan's page; a check shows no plan name or id is in the header's source (the same style of check as EP-Model-Viewer ST-04.AC3).
7. **ST-03.AC7** Given the floating placement on a test page at both sizes, when it renders, then there is no logo, no background, the link bar sits top-right over the page content, and on a phone the opened menu has a `--paper` background.
8. **ST-03.AC8** Given the header at 360 px wide, when it renders closed and open, then nothing overflows sideways, and every control measures at least 44 px high (browser tests at phone and desktop; screenshots at both sizes in the PR).
9. **ST-03.AC9** Given the old header, when this story is merged, then the links "How it works" and "Show us your build" and the full-screen menu dialog no longer exist in the app.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
(filled in by the build agent)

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

**Built**
- `web/src/app/core/plans.service.ts`: the one plan list. `plans$` loads `GET /api/v1/plans` on first subscribe, once per page load (`shareReplay(1)`), and a failed call is an empty list. `pagePath(plan)` is the one place that turns a plan into its page address (`/<id>`).
- `web/src/app/layout/site-header/`: rebuilt. One set of markup serves both sizes: a `.bar` (logo and Menu pill) and a `#site-menu` panel (the "Home · Plans · About" links and "Plan your build"). Wide it is the pill bar and button on one row; below 900 px (CSS only) the panel is hidden until Menu is tapped, then opens under the bar and pushes the page down. The old full-screen dialog, "How it works", "Show us your build", the numbered menu rows and the home page's fixed link bar are deleted with their styles.
- Current link is worked out from the address without its query string; Plans is current on `/plans` and on any plan's page or a page under it (`/<plan id>/…`). "Plan your build" goes to the live plan's page when exactly one plan is live, else `/plans` (also while loading or on failure), and is hidden on a plan's page.
- Floating placement: a `floating` input on `<app-site-header>` (`[floating]="true"`). Nothing uses it yet; the Home epic decides which page does.
- Phone menu closes on Escape (focus goes back to the Menu button), on tapping a link, the logo or the button, and when the window becomes 900 px or wider.

**Decisions the story left open**
- AC7's "test page": the built app has no test page (shipping one would put test code in the product), so the unit test checks the `floating` switch on a host component and the browser test adds the `floating` class to the live header and measures it at both sizes.
- Address checks for `/plans`, `/about`, `/legal`, `/support` and an unknown address are unit tests (router with stub pages). In the built app those addresses all fall to the existing catch-all, which redirects to home, so they cannot be opened in the browser until the Home and About and 404 stories exist. The browser tests cover `/` and `/tote-wall?bays=6`.
- On a touch screen 900 px or wider (a tablet) the link bar's links grow from 40 to 44 px (`pointer: coarse`), to meet Req 8. Mouse desktops keep the design's 40 px.
- Browser tests that swap in a made-up plan list open `/share`, because the home page asks the API about every listed plan and made-up plans have no recording. They need a new page when ST-09 removes `/share`.
- The footer's "Show us your build" button and the two home page links to `/share` are not in the header; they go with ST-05 and ST-09 and I left them. So AC9 holds for the header and its menu, not the whole app yet.

**Not done, and why**
- The design artifact could not be opened from this session; sizes come from the story text.
- The home page now sits below an in-flow header instead of under a floating one, so its opener (112 px top padding on a phone) has extra space above it. Changing page content is out of scope (Req 10); the Home epic should set the home header to floating or retune the opener.
- The button briefly shows on a plan's page until the plan list answers (the page is only known to be a plan page from the list).
- Home still calls `GET /api/v1/plans` itself, so the home page makes two calls. The Home epic is meant to move it onto `PlansService`.

**Sent back once (review of b28ede8)**
- The desktop browser test for AC1 timed out in CI: it made about 25 separate calls to the busy home page (3D viewer running). It now reads every box and style in one call (`e2e/site-header.spec.ts`); the checks and expected values are unchanged. No app code changed. Run locally: the header browser tests pass at phone and desktop (22 passed, 6 skipped as size-specific).
- Review note on AC8 (links 40 px on a mouse desktop vs "at least 44 px"): unchanged, as the review said "mention only"; the story's Req 1 and AC8 disagree and the PR follows Req 1.

**Proof by acceptance criterion**
- AC1: `ST03_AC1 shows the logo (linking home), the three links and the button, with Home current on /` (`site-header.spec.ts`); browser `ST03_AC1 desktop: logo left; …` measures the row, sizes and colours (`e2e/site-header.spec.ts`), and `ST03_AC1 keyboard: Tab reaches…`.
- AC2: browser `ST03_AC2 phone: only the logo and Menu show; …` (Close, `aria-expanded`, rows 56 px, page pushed down); unit `ST03_AC2 Menu opens the links and reads Close…`.
- AC3: unit `ST03_AC3 Escape, a link tap and widening…`; browser `ST03_AC3 phone: Escape, a link tap and widening past 900 px…`.
- AC4: unit `ST03_AC4 …` (one live, one live among coming, two live, none, failing, not loaded); browser `ST03_AC4 "Plan your build" goes to the live plan…` clicks through to `/tote-wall`, the others check the button's address.
- AC5: unit `ST03_AC5 <address> marks …` for `/`, `/tote-wall?bays=6`, a build page, `/plans`, `/about`, `/legal`, `/support` and an unknown address; browser `ST03_AC5 on a plan page (with a query string)…`.
- AC6: unit `ST03_AC6 a made-up plan list…` and browser `ST03_AC6 a made-up plan list sends the button to that plan`; `scripts/viewer-generic.test.mjs` `ST03_AC6 the site header and the shared plan list name no plan…`.
- AC7: unit `ST03_AC7 the floating placement is a switch on the header`; browser `ST03_AC7 floating: …` at both sizes.
- AC8: browser `ST03_AC8 at 360 px wide, closed and open…` and `ST03_AC8 on desktop…`; screenshots `web/test-results/shots/{phone,desktop}-site-header*.png`.
- AC9: browser `ST03_AC9 the old header is gone…`.
All browser tests run at phone (375×812, touch) and desktop (1280×800); size-specific ones skip the other.

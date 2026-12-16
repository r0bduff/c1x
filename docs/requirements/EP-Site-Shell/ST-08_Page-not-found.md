# ST-08: Page not found

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-02 (buttons and page widths) |
| Design refs | [decisions.md](decisions.md) SS-D10; artifact boards "404 · desktop" and "404 · phone"; `web/src/app/app.routes.ts` |

## Intent
To show a clear "page not found" page, with a way back, when someone follows a broken or cut-short link, so the user is not silently thrown to the home page and can get back on track, because today any unknown address redirects to Home and hides the mistake.

## Definition of done
This story is complete when any address the site does not know shows the designed 404 page inside the normal header and footer, with buttons to the plans and to Home.

## Verified when
1. Opening `/no-such-page` shows "Measured twice. Still not here." with a large "404" drawn as a dimension line on a drafting grid.
2. The buttons "See the plans" and "Go home" go to `/plans` and `/`.
3. The address stays as typed (no redirect to Home).

## Requirements
1. Build the 404 page as a **reusable component** and replace the catch-all redirect in `app.routes.ts` with a `**` route that renders it. Browser title "Page not found · C1X". The Plan page epic makes the plan page a generic `/:planId` route, which catches every unknown one-segment address (`/no-such-page`, `/share`); when the plan list has no such plan, that page renders this same component. So the component must work from either route, and EP-Plan-Page ST-01 is a consumer of it.
2. **Content** (artifact board): a rounded 32 px frame, at most 720 px wide, drawn as a drafting grid (fine lines every 24 px and stronger lines every 120 px, as on the board) holding an orange dimension line with end ticks and arrowheads whose centre reads "404" (Barlow Condensed 800); below it the heading "Measured twice. Still not here." (uppercase, 72 px on desktop and about 44 px on a phone), the line "That page doesn't exist, or the link got cut short. Try a plan instead." (18/28, `--graphite`), and two buttons: an orange **See the plans** (to `/plans`) and an outlined **Go home** (to `/`). Centred. The drawing is an image with `role="img"` and the label "A dimension line labelled 404, with nothing between the marks".
3. Colours only from tokens (ST-02.AC6). The grid's fine line colour (`#eceae4` on the board) has no token today; ST-02's audit adds one (for example `--hairline-faint`) and this page uses it.
4. No link in the header is marked current (ST-03.AC5); the footer shows as usual.
5. Phone (375 × 812): the frame fills the width inside 16 px padding, the drawing scales with it, the heading wraps onto two lines, and the two buttons wrap onto separate lines if needed, each at least 48 px tall.
6. The page makes no API call of its own.
7. The server still answers unknown addresses with the app (status 200) and the page is not marked for search engines yet; both belong to 0.12 (SS-D10). Not in this story: any server change.
8. `/share` is handled by ST-09, not here: until that story lands it still shows the old page.

## Assumptions
- ST-02 is merged.
- The pages `/plans` and `/` exist by the time the release is tested.

## Acceptance criteria
1. **ST-08.AC1** Given the 404 component rendered from the `**` route and, in a test, from another route (standing in for the plan page's unknown-plan case), and given `/no-such-page` at 1280 × 800, when it loads, then the address stays `/no-such-page`, the page shows the heading "Measured twice. Still not here.", the "404" drawing and both buttons, inside the header and footer.
2. **ST-08.AC2** Given the page, when "See the plans" is clicked then the address becomes `/plans`; when "Go home" is clicked then it becomes `/`.
3. **ST-08.AC3** Given `/tote-wall/extra`, `/legal/x` and `/support/x`, when each loads, then each shows the 404 page.
4. **ST-08.AC4** Given the page, when the drawing is read by a screen reader, then it announces the label above, and the heading is the page's only `h1`.
5. **ST-08.AC5** Given a phone (375 × 812, touch), when the page loads, then nothing scrolls sideways at 360 px, the drawing fits inside the frame, and both buttons are at least 48 px tall (browser tests at both sizes; screenshots in the PR).
6. **ST-08.AC6** Given the app's routes, when read, then no catch-all redirects to Home.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
**Built:** a reusable `NotFound` component (`web/src/app/pages/not-found/`, no inputs, no API call). The `**` route in `app.routes.ts` renders it with the title "Page not found · C1X" and the old redirect to Home is gone. The drawing is an inline SVG (`role="img"` with the required label): orange dimension line with end ticks and arrowheads, "404" in Barlow Condensed 800 at its centre. The frame uses the home opener's grid (120 px strong lines, 24 px fine lines) with the existing `--grid-fine` token, so no new token was needed. Buttons reuse the shared `.btn` classes at the 52 px "big" size (at least 48 px).

**Left open by the story, my call:** the heading and the line of text sit on a paper-coloured patch so grid lines don't cross the letters. The heading uses the shared `.display-lg` size (72 px on desktop, 44 px on a phone). In the browser tests web fonts are not loaded, so the heading wraps onto three lines at phone size; with Barlow Condensed it is narrower and should wrap onto two. Check the real font in UAT.

**Not done:** EP-Plan-Page's unknown-plan case (that epic consumes the component). `/plans` has no page yet, so "See the plans" shows this page until it exists (the story's assumption).

**Tests:** unit `not-found.spec.ts` (`ST08_AC1_…` from the catch-all and from another route, `ST08_AC2_`, `ST08_AC3_`, `ST08_AC4_`, `ST08_AC6_`); browser `e2e/not-found.spec.ts` at phone and desktop (`ST08_AC1_AC2_`, `ST08_AC3_`, `ST08_AC5_` at 360 px: no sideways scroll, drawing inside frame, buttons at least 48 px; screenshots in `test-results/shots/<size>-not-found.png`).

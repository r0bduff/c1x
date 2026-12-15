# ST-01: Build page: overview, cut list and cutting diagram

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | M |
| Depends on | EP-Site-Shell CR-13 (drafts); EP-Plan-Page CR-10 (it shows the Plan → Build row and "Start building →" by this story's rule); EP-Cut-Optimizer ST-01, ST-02 and EP-Plan-Engine CR-21, CR-22 for live data |
| Design refs | `docs/design/revised/Build.dc.html` and `BuildPhone.dc.html`, from the top to the cut list and cutting diagram; design system; release plan items 15, 23, 26; PP-D14, PP-D15 |

## Intent
To give every live plan a build page at `/:planId/build` with the overview, "Before you start", "Do you have everything?", tools, the cut list with part letters and the cutting diagram for boards and sheets, all drawn from the same configure call as the plan page, so a builder can go from their sized plan to cutting wood, because the build guide is the product (Robert, 2026-12-14) and Robert wants the wireframed pages built in 0.5.0.

## Definition of done
This story is complete when `/:planId/build?<the plan page's query>` shows the board's top half for that exact build at phone and desktop size, the cut list and cutting diagram are live from the configure response, the sections whose data doesn't exist yet are UAT-only samples, and the plan page links here once this rule says the page is live.

## Verified when
1. On UAT, "Start building →" on the tote wall page opens its build page with the same size; the cut list shows one row per lettered part and the cutting diagram shows each board with its cuts.
2. Changing the size on the plan page and pressing "Start building →" again shows the new numbers.
3. `/not-a-plan/build` shows the 404 page.

## Requirements
1. **When the build page is live.** The build page is live for a plan when its configure response has steps with a `caption` (EP-Plan-Engine CR-21) and a `boardLayout` (EP-Cut-Optimizer ST-01). Before then the route is a draft route (SS-D18): it opens on UAT and is a 404 in production, and the plan page's Plan → Build row and "Start building →" links aren't drawn in production (EP-Plan-Page CR-10). Once both fields arrive the page and its links go live with no further card.
2. **Route and data.** `/:planId/build` reads the address exactly as the plan page does (EP-Plan-Page ST-04) and makes the same configure call. No other endpoint, no plan-specific code (epic rule 1). A plan that isn't live, or an id that isn't a plan, shows the 404 page. A failed build shows the plan's checks and "← Edit plan" only. When the server leaves a section's field out (as the 0.7.0 lock will for a visitor who hasn't bought a paid plan), that section draws nothing in production instead of failing, so 0.7.0 changes only the server.
3. **Top.** The board's header: the breadcrumb ("Plans / {plan name}"), the "1 Plan ✓ · 2 Build" row with Plan linking back to the plan page with the same query, "← Edit plan", the print button (it calls the print stylesheet, ST-02), the kicker, "Build guide: {plan name}", the size stamp (the plan page's size line) and the lead. Names and wording come from the plan detail and plans list, none from the front end.
4. **Model.** The parts viewer with the finished build, the same component the plan page uses, and its "every number on this page is still right" line when WebGL fails.
5. **Before you start.** Key/value cells from `glance` (EP-Plan-Engine CR-27) with notes; a display draft until then.
6. **Do you have everything?** One row per line of the buy list (`buyList`, EP-Cut-Optimizer ST-01, ST-02) and hardware, each with its item, detail and quantity, and a checkbox the builder ticks as they gather things. Ticks are kept on the device under the progress key (ST-04) and the heading counts them ("6 of 9"). The board's screw line and "Prices and store links are on the plan page →" (a link back to the plan page's shopping list) follow. No prices here.
7. **Tools.** From the plan detail's `tools` (CR-27), with "Cheaper:" lines; a display draft until then.
8. **Cut list.** The board's table: Part (letter, CR-22), Name with its note, Qty, Length (fraction display), Section (e.g. 1½ × 3½), From (which stock and board number, from `boardLayout`), sorted by letter, with "Write the part letter on each piece as you cut it." above it. On phones, stacked rows as `BuildPhone` shows. Live once letters and the layout arrive.
9. **Cutting diagram.** For each board in `boardLayout` and each sheet in `sheetLayout` (ST-02 of EP-Cut-Optimizer), a scaled drawing: the stock outline, each cut as a box labelled with its letter and length, offcuts hatched with their length, the kerf shown as gaps, and the caption the board gives. Drawn as SVG from the layout's numbers; the front end does no layout. Boards and sheets with identical cuts are drawn once with "× N".
10. **Story stick link.** "Print the full-size story stick · {the plan's one-line use}" linking to `/:planId/build/story-stick?<query>` (ST-05), drawn only when ST-05's page is live for the plan.
11. **Home's figure.** The home page's FIG_02 (a fixed example "until the cut layout ships", HA-D3) is replaced by this story's cutting diagram drawn from the tote wall's default build, so the home page shows a real layout.
12. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800; tap targets at least 44 px.
13. Not in this change: build steps (ST-02), the step player (ST-03), saving a build on the server (after 1.0), the PDF (0.7.0), any lock (0.7.0).

## Assumptions
- EP-Cut-Optimizer ST-01 and ST-02 land in 0.5.0 with `boardLayout`, `sheetLayout` and `buyList`. Until they do, those sections show samples on UAT.

## Acceptance criteria
1. **ST-01.AC1** Given production and a response without step captions or `boardLayout`, then `/tote-wall/build` shows the 404 page and the plan page draws no link to it; given both fields, then it opens and the links show.
2. **ST-01.AC2** Given `/tote-wall/build?bays=3`, then the configure call carries `bays=3` and the stamp shows that size.
3. **ST-01.AC3** Given TW-GC-01, then the cut list has one row per lettered part with its quantity and length as the response gives them, sorted by letter.
4. **ST-01.AC4** Given TW-GC-01, then the cutting diagram draws every board in `boardLayout` with each cut's letter and length, and its offcuts.
5. **ST-01.AC5** Given the builder ticks three items under "Do you have everything?" and reloads, then the three are still ticked and the count reads 3.
6. **ST-01.AC6** Given an unknown plan id, then the 404 page shows.
7. **ST-01.AC7** Given the home page, then FIG_02 draws the tote wall's default cutting diagram from the response, not a fixed picture.
8. **ST-01.AC8** Given 375 × 812, then every section follows `BuildPhone`'s order with nothing wider than the screen.
9. **ST-01.AC9** Given production and a response with steps and `boardLayout` but no part lengths, then the cut list section isn't drawn and the rest of the page works.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

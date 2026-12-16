# ST-03: Plans page

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | CR-07 (the card to the revised design); EP-Plan-Engine/CR-24 (area, price, skill and time in the list); EP-Site-Shell header and footer |
| Design refs | Revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`), boards `Plans`, `PlansPhone`. HA-D12, HA-D15, HA-D16 |

## Intent
To give the user one page that lists every plan as a card they can filter by where it goes, so the user can pick a plan to start their build, because "Pick a plan" is the first step of everything C1X does.

## Definition of done
This story is complete when `/plans` lists every plan from the catalog as a card, with a count, a short introduction and area filters, on phone and desktop, and every plan shown is a plan the user can open.

## Verified when
1. `/plans` shows "1 plan", "Plans", the introduction and the tote wall card, wide and featured, with "Free plan", its picture, "Garage and home", its blurb, "Beginner · One weekend" and "Plan your build →".
2. Tapping anywhere on the card opens the tote wall plan page.
3. With a made-up list of plans in two areas, the area buttons show with counts, and pressing one shows only that area's cards.

## Requirements
1. Route `/plans`, tab title "Woodworking Plans · Cut Once". The shell's header marks Plans as current.
2. **Heading block** (left), with the area filter beside it on wide screens and below it on phones: a mono count `<N> plans` ("1 plan" for one, N = every plan in the list); the only `h1` "Plans" (96 px wide, 56 px narrow, condensed uppercase); the introduction "Pick a plan, set your numbers, and get a build guide drawn to match." While loading or on failure the count is left out rather than showing a wrong number.
3. **Area filter (HA-D16).** A group labelled "Show plans for" of pill buttons: "All plans" first, then one per area that holds at least one listed plan, in the order Garage and home, Workshop, Garden and yard. Each shows its count in a small pill. The pressed one is charcoal with an orange count and has `aria-pressed="true"`; "All plans" starts pressed. Pressing one shows only that area's cards. On a phone the row scrolls sideways inside itself (never the page). When every listed plan is in one area, the filter and its "Showing" line are left out, since they would change nothing.
4. **Showing line.** Under the heading, a polite live line: "Showing all <N> plans", or "Showing <n> <area in lower case> plans" when an area is pressed ("plan" for one).
5. **Cards.** The CR-07 cards in their Plans form, in the order the list gives them, in a grid three across at 900 px and wider and one column below. A free plan's card is featured: it spans two columns on wide screens. Each card's name is an `h2`.
6. The page gets the plan list from the shared data service and passes it to the cards; it makes no request of its own.
7. Not in this story: search, sorting, filters other than area, plans that aren't live (HA-D12: the list holds none).

## Assumptions
- CR-07 and EP-Plan-Engine/CR-24 are merged. The shell supplies header, footer and tokens.

## Acceptance criteria
1. **ST-03.AC1** Given a list of one live plan, when `/plans` loads, then the count reads "1 plan", the `h1` reads "Plans", the introduction shows, there is no area filter and no "Showing" line, and one featured card shows.
2. **ST-03.AC2** Given a made-up list of four plans (two Garage and home, one Workshop, one Garden and yard), then the filter shows "All plans 4", "Garage and home 2", "Workshop 1", "Garden and yard 1" in that order with "All plans" pressed and "Showing all 4 plans"; pressing "Workshop" leaves one card, sets `aria-pressed` on it and reads "Showing 1 workshop plan" (singular for one, plural otherwise).
3. **ST-03.AC3** Given a made-up list with no Workshop plan, then no "Workshop" button shows.
4. **ST-03.AC4** Given the list fails, then the heading and introduction show, the count and filter are absent, the cards' quiet message shows and the console is clean.
5. **ST-03.AC5** Given the page, then the tab title is "Woodworking Plans · Cut Once" and the headings run h1 then h2 per card.
6. **ST-03.AC6** At 1280 × 800 three cards sit in a row with a free plan's card two columns wide; at 375 × 812 with touch they stack in one column and the filter row scrolls inside itself; no sideways scroll of the page at 360 or 375 px; buttons at least 44 px.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
**Built.** `/plans` (`PlansPage`, lazy route above `:planId`, title "Woodworking Plans · Cut Once"): the mono count, the only `h1`, the introduction, the "Show plans for" pill filter with counts and `aria-pressed`, the polite "Showing …" line, and `app-plan-cards` in the Plans form with free plans featured. The list is the shared `PlansService.plans$`; the page makes no request of its own. The count is empty while loading or failed. The filter and "Showing" line appear only when two or more areas hold a plan (so AC1's one plan shows neither).

**Decisions left open.** Area names and order live in `plans/areas.ts`. "Showing" reads "Showing all N plans" for All and "Showing n <area in lower case> plan(s)" for an area. The filter row scrolls inside itself with `overflow-x: auto`.

**Tests.** `pages/plans/plans.spec.ts` ST03_AC1 to AC5. `e2e/plans.spec.ts`: AC1/AC2 (card content, title, header link, click on the picture opens the plan), AC3 (filter), AC6 (three across with the free card two wide; one column and the scrolling filter row on a phone; 44 px targets; no sideways scroll at 375 and 360), plus the ST-01 one-request and at-most-one-drawing-surface checks on this page. Screenshots: `test-results/shots/{phone,desktop}-plans.png`.

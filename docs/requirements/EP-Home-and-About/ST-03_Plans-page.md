# ST-03: Plans page

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | ST-01 (it lists the cards); EP-Site-Shell header and footer |
| Design refs | Canvas boards `Plans`, `PlansPhone` |

## Intent
To give the user one page that lists every plan, with the ones they can start now marked, so the user can pick a plan to start their build, because "Pick a plan" is the first step of everything C1X does.

## Definition of done
This story is complete when `/plans` lists every plan from the catalog as a card under a count line and a short introduction, on phone and desktop.

## Verified when
1. `/plans` shows "Plans", the count line "3 plans · 1 ready", the introduction and three cards: Tote wall ready to plan, the other two in the shop.
2. Tapping "Plan your build →" on the tote wall opens the tote wall plan page.
3. With the plans list stopped, the page still loads with its heading and the quiet message.

## Requirements
1. Route `/plans`, tab title "Plans · C1X". The shell's header marks Plans as current.
2. Heading block: eyebrow `<N> plans · <M> ready` where N is every plan in the list and M the live ones ("1 plan · 1 ready" for one); the only `h1` "Plans"; the introduction "Every plan resizes to your space. Pick one, set your numbers, and get a build guide drawn to match." While loading or on failure the eyebrow is left out rather than showing a wrong count.
3. Below, the ST-01 cards in the order the list gives them, in a grid that fills 1280 px with three across and wraps to one column on a phone. Each card's name is an `h2`.
4. The page gets the plan list from the shared data service of ST-01 Requirement 4 and passes it to the cards; it makes no request of its own.
5. Not in this story: filtering, sorting, categories on screen, search.

## Assumptions
- ST-01 is merged. The shell supplies header, footer and tokens.

## Acceptance criteria
1. **ST-03.AC1** Given a list of three plans (one live, two coming), when `/plans` loads, then the eyebrow reads "3 plans · 1 ready", the `h1` reads "Plans", and three cards show in list order.
2. **ST-03.AC2** Given a list of one live plan, then the eyebrow reads "1 plan · 1 ready".
3. **ST-03.AC3** Given the list fails, then the heading and introduction show, the eyebrow is absent, the quiet message shows and the console is clean.
4. **ST-03.AC4** Given the page, then the tab title is "Plans · C1X" and the headings run h1 then h2 per card.
5. **ST-03.AC5** At 1280 × 800 the three cards sit in one row; at 375 × 812 with touch they stack in one column; no sideways scroll at 360 or 375 px.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
(filled in by the build agent)

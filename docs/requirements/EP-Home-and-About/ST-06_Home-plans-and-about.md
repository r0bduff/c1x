# ST-06: Home: plan cards, About teaser, and the retired strips

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | ST-01 (plan cards) and ST-02 (coffee card): this story uses both |
| Design refs | Canvas board `Home` ("Projects" and "About" sections); HA-D6, HA-D8 |

## Intent
To finish the home page with every plan as a card and a short word from Robert, and to take out the two sections the finished design drops, so the user ends the page with a clear next step, because the old "what you take to the shop" and "Built with C1X" sections no longer match the site or can't be filled yet.

## Definition of done
This story is complete when the home page ends with the plans section and the About teaser with the coffee card, no "Show us your build" link or "Built with C1X" strip exists, and the old shop and builds code is gone.

## Verified when
1. Below the explainer the page shows "Plans · Projects to build with C1X", an "All plans →" link and the three plan cards.
2. After the cards: "About · Measure twice. Cut once.", two sentences signed "— Robert", "More about C1X →", and the coffee card.
3. Nowhere on Home is there a "Show us your build" link, a "Built with C1X" strip or "What you take to the shop".

## Requirements
1. **Plans section** (`id="projects"`): eyebrow "Plans"; `h2` "Projects to build with C1X"; link "All plans →" to `/plans` (44 px tall); then every plan from the list as an ST-01 card (today three). The list is the same single request the page's other parts use.
2. **About teaser** (`id="about-c1x"`): eyebrow "About"; `h2` "Measure twice. / Cut once."; the story paragraph (18/28) as on the About page; "— Robert"; a link "More about C1X →" to `/about`. Beside it (below on phones) the ST-02 coffee card, unchanged in wording and in its no-tip-link state (HA-D8). Its link to the coffee card on the About page is `/about#coffee`.
3. **Retired.** Remove the "What you take to the shop" section, the "Built with C1X" strip (reviews roll and "Be the first" card) and every link from Home to `/share`. Delete the code, styles and tests that existed only for them (the build-story list, rating stars, rolling strip, shop items). The "Show us your build" design stays on the artifact's 1.1 page; this story only removes links from Home; deleting the `/share` route and page is owned by EP-Site-Shell (its ST-09).
4. The footer is the shell's. Page tab title stays "C1X".
5. Not in this story: more than the cards the list holds, filtering, the About photo.

## Assumptions
- ST-01 and ST-02 are merged; ST-04 and ST-05 can land in either order (all three touch the home page and the later one updates its branch).

## Acceptance criteria
1. **ST-06.AC1** Given a plans list of three, when Home loads, then the plans section shows `h2` "Projects to build with C1X", the link "All plans →" to `/plans` and three cards in list order.
2. **ST-06.AC2** Given the page, then the About teaser's link goes to `/about` and the coffee card's link goes to `/about#coffee`; with no tip link it shows "The tip jar opens soon.".
3. **ST-06.AC3** Given the page, then no anchor on Home has an address starting `/share`, and no element mentions "Built with C1X", "Be the first" or "What you take to the shop".
4. **ST-06.AC4** Given the repository, then the removed section's code and tests are gone and the web build, lint and unit tests pass.
5. **ST-06.AC5** Given Home loads with the default build, then the configure request for each live plan's default build happens once on the page (ST-01.AC3), counted across the opener, the figure and the cards, because all three use the shared data service.
6. **ST-06.AC6** At 375 × 812 with touch the cards stack in one column and the About teaser stacks over the coffee card; at 1280 × 800 the three cards sit in a row; no sideways scroll at 360 or 375 px; targets at least 44 px; console clean.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
(filled in by the build agent)

# ST-06: Home: plan cards, About teaser, and the retired strips

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | CR-07 (the card to the revised design) and ST-02 (coffee card): this story uses both |
| Design refs | Revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`), board `Home`: "Plans" and "About" sections. HA-D6, HA-D8, HA-D12, HA-D15 |

## Intent
To finish the home page with the plans as cards and a short word from Robert, and to take out the two sections the design drops, so the user ends the page with a clear next step, because the old "what you take to the shop" and "Built with C1X" sections no longer match the site.

## Definition of done
This story is complete when the home page ends with the plans section (up to three plan cards with prices) and the About teaser with the coffee card, no "Show us your build" link or "Built with C1X" strip exists, and the old shop and builds code is gone.

## Verified when
1. Below the explainer the page shows "Plans · Projects to build with C1X", an "All plans →" link and the tote wall card with its "Free" pill and its 3D picture.
2. After the cards: "About", Robert's two sentences signed "— Robert", "More about C1X →", and the coffee card with "Buy me a coffee".
3. Nowhere on Home is there a "Show us your build" link, a "Built with C1X" strip, "What you take to the shop" or "Measure twice".

## Requirements
1. **Plans section** (`id="projects"`): eyebrow "Plans"; `h2` "Projects to build with C1X"; link "All plans →" to `/plans` (44 px tall); then the first three plans from the list, in list order, as CR-07 cards in their Home form (price pill, picture, name as `h3`, blurb, button; no area or skill line). With fewer than three plans, it shows the ones there are and the grid doesn't leave empty slots. The list is the same single request the page's other parts use.
2. **About teaser** (`id="about-c1x"`), Robert's words as in the revised design: the `h2` "About"; the paragraph "C1X started with one wall of tote shelving in my own basement. I wanted plans I could size to my space instead of redrawing someone else's, so I built the tool to do it." (18/28); "— Robert"; a link "More about C1X →" to `/about`. The "Measure twice. / Cut once." heading is gone.
3. **Coffee card** beside the teaser (below it on phones): the ST-02 card in its Home form: cup icon, `h3` "Fueled by coffee.", "If one saved you a sheet of plywood, you can buy me a coffee." and an orange "Buy me a coffee" button that links to `/about#coffee`. On Home the button always shows, because it goes to the About page, not to a tip link.
4. **Retired.** Remove the "What you take to the shop" section, the "Built with C1X" strip (reviews roll and "Be the first" card) and every link from Home to `/share`. Delete the code, styles and tests that existed only for them. Deleting the `/share` route is EP-Site-Shell ST-09's (done).
5. The footer is the shell's. Not in this story: more than three cards on Home, filtering, the About photo.

## Assumptions
- CR-07 and ST-02 are merged; ST-04 and ST-05 can land in either order (all three touch the home page and the later one updates its branch).

## Acceptance criteria
1. **ST-06.AC1** Given a plans list of one live plan, when Home loads, then the plans section shows `h2` "Projects to build with C1X", the link "All plans →" to `/plans` and one card with the "Free" pill, its name and blurb from the list and "Plan your build"; given a made-up list of four, then exactly the first three show, in list order.
2. **ST-06.AC2** Given the page, then the About teaser reads as above, its link goes to `/about`, and the coffee card's "Buy me a coffee" link goes to `/about#coffee`.
3. **ST-06.AC3** Given the page, then no anchor on Home has an address starting `/share`, and no element mentions "Built with C1X", "Be the first", "What you take to the shop" or "Measure twice".
4. **ST-06.AC4** Given the repository, then the removed sections' code and tests are gone and the web build, lint and unit tests pass.
5. **ST-06.AC5** Given Home loads with the default build, then the configure request for each listed plan's default build happens once on the page, counted across the opener, FIG_01 and the cards (ST-01.AC3).
6. **ST-06.AC6** At 375 × 812 with touch the cards stack in one column and the About teaser stacks over the coffee card; at 1280 × 800 three cards sit in a row; no sideways scroll at 360 or 375 px; targets at least 44 px; console clean.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
**Built.** Home's sheet is now the plans section (`#projects`: "Projects to build with C1X", "All plans →", the first three plans as CR-07 `home` cards) and the About teaser (`#about-c1x`) with the ST-02 coffee card beside it. The "What you take to the shop" section, the "Built with C1X" strip and every `/share` link are gone, with their code, styles and the `BuildStory`/`ShopItem` types.

**Decisions the story left open.**
- Home now reads the plan list and each default build from `PlansService` (`plans$`, `defaultBuild`) instead of calling `PlansApi` itself, so the opener and the cards share one list request and one default-build request per plan (AC5). The showcase still uses `PlansApi` (its own calls).
- `CoffeeCard` gained a `form` input (`about` | `home`). `home` renders an `h3` and an always-shown button linking to `/about#coffee`; `about` is unchanged.
- The teaser has no eyebrow above "About": the story lists the contents and an eyebrow isn't among them.
- Fewer than three plans: the cards grid renders only the cards there are (no placeholders); the grid keeps three columns on desktop, so one card is one third wide.
- Cards show whatever the first three list entries are, including coming ones (the cards are the same component the Plans page uses).

**Not done.** No `ng lint` target exists in `web/`; the checks are the build, unit tests, `api:test` and Playwright.

**Tests.** `home.spec.ts` `ST06_AC1` (one plan; four plans → first three in order), `ST06_AC2`, `ST06_AC3`; `ST03_Req1` and the "coming plans" test updated because a plan's card now asks for its own build. `e2e/home-plans.spec.ts`: `ST06_AC1/AC2`, `ST06_AC3`, `ST06_AC5` (default-build requests counted once), `ST06_AC6` (stacking, no sideways scroll, 44 px, screenshot per size to `test-results/shots/`). AC4: web build and unit tests pass; `api:test` passes.

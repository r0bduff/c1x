# CR-09: Nothing on the plan page says "coming soon" (→ ST-01, ST-07)

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Change request → ST-01 (built, #202) and ST-07 (built, #205) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | nothing new |
| Design refs | Revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`), boards `Plan`, `PlanPhone`; PP-D14 |

## Intent
To take every "coming soon" placeholder off the plan page, so the user only sees things they can use, because Robert's rule is that the site never shows unfinished work ("coming soon is not a thing"), and build steps don't belong on the planning page.

## What changes
ST-01 built a "1 Plan → 2 Build" step row whose Build step reads "Coming soon". ST-07 built a "Save design" pill whose note says saving "is coming in the next release", and a greyed Shopping list card tagged "Coming soon". This change removes all three, with their styles and tests. Each comes back as the real thing in the release that builds it:
- the step row, with Build as a link, and the "Start building" buttons, when the build guide exists (0.6);
- Save design and the shopping list, when they're built (0.5).

The rest of ST-01 stays: back link, plan name, model, "Drag to turn", summary pill, settings, Checks and the drawings place.

## Definition of done
This change is complete when the tote wall plan page shows no step row, no Save design pill, no shopping list card and no text reading "coming soon" or "coming in the next release", at phone and desktop sizes.

## Verified when
1. `/tote-wall` opens with "← See all plans", then the plan name and the model; there is no "1 Plan / 2 Build" row.
2. The action row holds only what works (Share link once ST-06 is merged); there is no "Save design" pill.
3. Scrolling to the bottom of the plan column, there is no Shopping list card.

## Requirements
1. **Step row removed** (ST-01 Requirement 3): the ordered list "1 Plan / 2 Build", its "Coming soon" hint and its styles. The top row keeps the back link and the action row.
2. **Save design removed** (ST-07 Requirement 2): the pill, its note and its show/hide state.
3. **Shopping list card removed** (ST-07 Requirements 1, 3 and 5): the card, its tag and its outline. The page's layout keeps its place in the order (model, settings, Checks, drawings, shopping list) so 0.5 can put the real list there with no layout change, but nothing shows there now.
4. **Tests.** Remove the tests for the three pieces; ST-01.AC1 now checks back link, plan name, model, "Drag to turn" and summary pill, with no step row. Add one check that the page has no visible text matching "coming soon" or "coming in the next release" (case-insensitive).
5. Not in this story: the build guide link, Start building, saving, the shopping list (0.5, 0.6).

## Assumptions
- ST-06 (Share link) may land before or after this; the action row simply holds whatever is built.

## Acceptance criteria
1. **CR-09.AC1** Given the default fixture, when `/tote-wall` opens, then the page shows the back link, the plan name, the model, "Drag to turn" and the summary pill, and no element is a step list.
2. **CR-09.AC2** Given the page, then no button reads "Save design" and no element is a Shopping list card or its outline.
3. **CR-09.AC3** Given the page at phone and desktop sizes, then no visible text matches "coming soon" or "coming in the next release", case-insensitive.
4. **CR-09.AC4** The other ST-01 checks (AC2 to AC7) and the ST-02 to ST-06 and ST-08 tests still pass; no sideways scroll at 360 or 375 px; the console is clean.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
**Built.** Removed from the plan page (`web/src/app/pages/plan/`): the "1 Plan / 2 Build" step row, the Save design pill with its note and `saveNote` state, and the Shopping list card with its tag and outline, plus their CSS. The back link stays; the layout's `.checks`/`.figures` order slots stay, with a comment marking order 5 for the 0.5 shopping list. The empty action row is gone too; a comment in `plan.html` marks where Share link (ST-06) goes.

**Left open, decided here.** The `.actions` wrapper and `.pill` style were deleted rather than kept empty; ST-06 adds its own when it lands.

**Sent back (phone browser run).** `ST02_AC9 a vertical swipe on the model scrolls the page` failed because the shorter top row puts the model higher, so after the swipe the sticky header covered part of it in the comparison picture. The test now scrolls back to the top before comparing; it still fails if the swipe turns the model.

**Not done.** Nothing outside the requirements. The Share link, build guide link and shopping list stay for ST-06, 0.5 and 0.6.

**Tests.**
- CR-09.AC1: `ST01_AC1` in `plan.spec.ts` and `e2e/plan.spec.ts` now checks back link, name, model, "Drag to turn", summary, and no `ol`/`ul`.
- CR-09.AC2: `CR09_AC2` (unit) and `CR09_AC2_AC3` (browser): no Save design button, no Shopping list card or outline.
- CR-09.AC3: `CR09_AC3` (unit) and `CR09_AC2_AC3` (browser, phone and desktop): no text matching /coming soon|coming in the next release/i.
- CR-09.AC4: the other ST-01 tests still pass; sideways scroll checked at 375 and 1280 (and 360 by the existing ST01_AC5 phone test). Removed the ST07 tests for the three pieces.

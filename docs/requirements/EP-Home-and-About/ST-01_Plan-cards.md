# ST-01: Plan cards

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | EP-Plan-Engine/CR-17 (provisional number until the files land) (the list needs `summary` and the two plans in the shop); EP-Site-Shell ST-03 (the shared plans service) and its tokens and fonts (colours, drafting grid, type) |
| Design refs | Canvas boards `Plans`, `PlansPhone`, `Home` ("Projects" section); HA-D2; MV-D5, MV-D10 |

## Intent
To give the site one plan card that follows each plan's status, so the user can see at a glance which plans they can start now and which are still being drawn up, because the home page and the plans page both list plans and must not disagree.

## Definition of done
This story is complete when a plan card component renders any plan from the plans list, a live plan with its real model and a button, a plan in the shop with a drawing and no button, and the card is ready for the plans page and the home page to use.

## Verified when
1. A card for the tote wall shows a still picture of the real default build, a "Ready to plan" tag, its name, its blurb and a "Plan your build →" button that opens the plan.
2. A card for a plan in the shop shows a drawing, an "In the shop" tag, its name and "Plan being drawn up now.", with no button and no link.
3. With the plans list stopped, the card area shows a quiet message instead of a broken layout.

## Requirements
1. **Data.** Cards come from `GET /api/v1/plans` (name, status, summary, id). Nothing about a plan is written in the card; position in the list sets its label `PLAN_01`, `PLAN_02`, … shown vertically at the left of the picture panel (decorative).
2. **Live card** (`status: live`): an orange pill "Ready to plan"; the plan's name as a heading (uppercase condensed, from the name); the blurb; an orange pill button "Plan your build →" that links to the plan's own page. The address comes from one shared place that the Plan page epic also uses (today `/tote-wall`); the card holds no plan names.
3. **Picture for a live card:** a still image of the plan's default build, drawn once by the generic viewer from `POST /api/v1/plans/{id}/configure` with no inputs, in the drafting-grid panel (24 px fine, 120 px strong lines). It doesn't spin, animate or take drags. After drawing it releases its 3D drawing surface, so a page of cards never holds more than one at a time.
4. **Shared requests.** The plans list and each plan's default build come from the shared plans service that EP-Site-Shell ST-03 Requirement 5 builds (the plans list and the plan-to-address function); this story extends that service with default builds, fetched once and kept by plan id, and creates no second service; every card, the Home opener and FIG_01 ask that service and never call the API themselves. One default build is never requested twice on a page load.
5. **Card in the shop** (`status: coming`): a dashed-outline pill "In the shop"; the name; the blurb; no button, no link; the whole picture panel at 85% strength. The picture is a static drawing chosen by plan id: `drill-battery-wall` (wall rack with a battery shelf and hanging drills) and `file-cabinet-workbench` (a bench top on two three-drawer cabinets), taken from the finished design. Any other id shows the grid panel with the plan's name and no drawing. These two drawings are the only plan-specific pictures in the front end; they are deleted when those plans are built.
6. **Failure and loading.** While loading, the card area holds its size (no layout jump). If the plans list fails, show "The plans are taking a break. Try again in a moment." where the cards go (MV-D5). If a live plan's default build fails, its card still shows with the grid panel and "The model is taking a break.", and its button still works.
7. **Accessibility.** Each card is a list item; the 3D still has `alt`/label "Model of the <plan name>"; drawings are labelled by what they show; status is text, not colour alone; blurb text isn't dimmed (contrast 4.5:1); button is at least 48 px tall.
8. **Phone:** cards fill the width, picture 320:200, text under it; nothing wider than 360 px.
9. Not in this story: the pages that hold the cards (ST-03, ST-06), categories, prices, filtering.

## Assumptions
- EP-Plan-Engine/CR-17 is merged: the list has three entries and `summary`.
- The generic viewer (EP-Model-Viewer ST-02) can draw a still of a build.
- The site shell supplies the tokens (`--paper`, `--orange`, grid pattern, fonts).

## Acceptance criteria
1. **ST-01.AC1** Given a list with one live plan, when the card renders, then it shows "Ready to plan", the plan's name and summary, a button named "Plan your build" whose link opens that plan, and a model picture drawn from the default-build fixture (TW-GC-01).
2. **ST-01.AC2** Given a plan with status `coming`, when the card renders, then it shows "In the shop", the name and summary, no button and no link, and a drawing; for an unknown teaser id it shows the generic panel.
3. **ST-01.AC3** Given a page that already holds a plan's default build, when its card renders, then no second configure request is made.
4. **ST-01.AC4** Given the plans list fails, when the area renders, then "The plans are taking a break…" shows and no unhandled error reaches the console.
5. **ST-01.AC5** Given a live plan whose default build fails, when its card renders, then the card keeps its text and working button and shows "The model is taking a break."
6. **ST-01.AC6** Given three cards on one page, when they have drawn, then at most one 3D drawing surface is still held by cards.
7. **ST-01.AC7** At 375 × 812 with touch and at 1280 × 800, cards show in full, tap targets are at least 44 px, there is no sideways scroll at 360 or 375 px, and the console is clean.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
(filled in by the build agent)

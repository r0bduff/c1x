# CR-07: Plan cards to the revised design (→ ST-01)

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Change request → ST-01 (built, merged into release/0.4.0 in #212) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | EP-Plan-Engine/CR-24 (live plans only; area, price, skill and time in the list) |
| Design refs | Revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`), boards `Plans`, `PlansPhone`, `Home` ("Plans" section). HA-D10, HA-D12, HA-D15, HA-D16 |

## Intent
To make the shared plan card match the approved design, a whole-card link with a price, a 3D picture, where the plan goes and how hard it is, so the user can compare plans at a glance and open any of them, because every plan the site shows is live (HA-D12).

## What changes
ST-01 built a card with two states: "Ready to plan" with a button, and "In the shop" with a drawing and no link, plus a vertical `PLAN_01` label. This change:
- removes the "In the shop" state, the two teaser drawings (`shop-drawing.ts`) and the `PLAN_0n` label, with their tests;
- makes the whole card one link to the plan's page;
- adds the price pill, the area line and the skill and time line from the list (EP-Plan-Engine/CR-24);
- gives the card two forms: **Plans** (full) and **Home** (compact).

Kept from ST-01: the 3D still of the default build drawn once and released (HA-D10), the shared data service and its one-request-per-build rule, the loading box and both quiet messages.

## Definition of done
This change is complete when every card on `/plans` and Home is a single link showing the plan's 3D picture, price pill, name, blurb and button in the revised design's look, the Plans form also shows the area and the skill and time, and no "In the shop" code remains.

## Verified when
1. On `/plans` the tote wall card shows its 3D picture on the drafting grid with an orange "Free plan" pill, "Garage and home", "Tote storage wall", the blurb, "Beginner · One weekend" and an orange "Plan your build →".
2. Clicking anywhere on the card, picture included, opens the tote wall plan page.
3. On Home the same plan's card shows the "Free" pill, picture, name, blurb and button, without the area and the skill line.

## Requirements
1. **One link.** The card is a single `a` to the plan's page (the shared plan-to-address function), labelled by the plan's name. Nothing inside it is a separate link or button. It sits in a list item.
2. **Picture.** The ST-01 3D still of the default build on the drafting-grid panel (24 px fine and 120 px strong lines), 280 px tall wide and 240 px on phones, with a hairline under it. Its label is "3D model of the <plan name in lower case> at its default size".
3. **Price pill**, mono 13 px, top-left over the picture. A free plan (`access: free`): orange pill, "Free plan" on the Plans form and "Free" on the Home form. A paid plan: white pill with a black hairline showing its whole-dollar price ("$10").
4. **Text**, under the picture: the area name (Plans form only, small, muted); the name as a heading (condensed 800 uppercase, 32 px; 44 px on a featured card); the blurb (16/24); the line "<skill> · <time>" (Plans form only, mono, muted); then the button look at the bottom: "Plan your build →" (orange fill) for a free plan, "See the plan →" (black outline) for a paid one. The heading level is set by the page (`h2` on `/plans`, `h3` on Home).
5. **Look.** White card, 32 px corners, 1 px hairline border; a free plan's card has a charcoal border. Hover and focus darken the button look; the focus ring is the site's (2 px black, 2 px offset).
6. **Featured.** The Plans page can mark a card featured (ST-03 does so for free plans): it spans two grid columns at 900 px and wider. The card itself doesn't decide where it sits.
7. **Removed.** The `coming` state and its "In the shop" pill, `shop-drawing.ts` and its two drawings, the 85% panel, the `PLAN_0n` label, and the tests and fixtures for them. The test-only page `/plan-cards-test` goes once ST-03 puts the cards on `/plans`.
8. **Failure and loading** as ST-01: the box holds its size while loading; "The plans are taking a break. Try again in a moment." if the list fails; "The model is taking a break." in the picture if a default build fails, with the card still a working link.
9. Not in this story: the pages that hold the cards (ST-03, ST-06), the area filter (ST-03).

## Assumptions
- EP-Plan-Engine/CR-24 is merged: the list holds only live plans and each has `area`, `price`, `skill` and `time`.

## Acceptance criteria
1. **CR-07.AC1** Given the tote wall from the recorded list (CR-24 fields), when the Plans form renders, then it shows "Free plan", "Garage and home", the name and summary from the list, "Beginner · One weekend" and "Plan your build", and the card's one link opens the tote wall page.
2. **CR-07.AC2** Given the same plan in the Home form, then it shows "Free", the name, summary and "Plan your build", and no area or skill line.
3. **CR-07.AC3** Given a made-up paid plan priced 10, then the pill reads "$10" in the outline look and the button reads "See the plan".
4. **CR-07.AC4** Given the card, then it contains exactly one link and no `button`, and a click on the picture opens the plan page.
5. **CR-07.AC5** Given the repository, then no code, style or test mentions "In the shop", `coming` cards, `shop-drawing` or `PLAN_0`, and the web build, lint and unit tests pass.
6. **CR-07.AC6** ST-01.AC3 to AC6 still pass (one configure per build, both quiet messages, at most one 3D drawing surface held).
7. **CR-07.AC7** At 375 × 812 with touch and 1280 × 800 the card shows in full with a 240 or 280 px picture, the link target is the whole card, there is no sideways scroll at 360 or 375 px, and the console is clean.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
**Built.** `PlanCard` is one `a` (labelled by its name heading with `aria-labelledby`) holding the 3D still on the drafting grid (240 px, 280 px from 900 px wide), a price pill (orange "Free plan" / "Free", or an outline "$<price>"), the area and skill-and-time lines (Plans form only), the name heading (`h2` or `h3` by `level`; larger when `featured`), the blurb and a button look ("Plan your build" or "See the plan"). `PlanCards` now takes the plan list as an input (undefined = loading, empty = the quiet message) plus `form`, `level` and `featureFree`; its grid is one column, three from 900 px, and a featured item spans two. `plans/areas.ts` holds the area names and order (shared with ST-03). Removed: the `coming` state, `shop-drawing.ts`, the `PLAN_0n` label, the 85% panel, `/plan-cards-test` and the old card e2e file.

**Decisions left open by the story.** The viewer's own hidden popup close button is still in the DOM inside the link; it is `hidden` in a still, so it is not reachable (the unit test excludes it). The site header's own "In the shop" rows and the shared `.chip-shop` style belong to the header and were left alone; the card's code, styles and tests have none.

**Tests.** `plan-cards.spec.ts`: CR07_AC1 to AC4, and AC6 (the ST-01 AC3 to AC5 cases). AC5 by search of the repository. AC7 in `e2e/plans.spec.ts` (layout, 240/280 px picture, whole-card link by clicking the picture, no sideways scroll at 375 and 360).

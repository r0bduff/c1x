# ST-04: Plans menu

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-03 (the header it opens from, and the shared plan list), ST-02 (the status chips) |
| Design refs | [decisions.md](decisions.md) SS-D4, SS-D5; artifact board "Header · used on every page" (the open Plans menu, wide and phone) |

## Intent
To show every plan from the header, each with whether it is ready, so the user can jump straight to a ready plan or see what is coming, because the site will grow from one plan to three and "Plans" should say so from any page.

## Definition of done
This story is complete when "Plans" in the header opens a menu listing the plans the engine lists, each with a Ready or In the shop chip, plus "All plans →", on desktop (from a toggle button next to "Plans") and on a phone (inside the Menu).

## Verified when
1. On a desktop, pressing the ⌄ button next to "Plans" opens a menu listing the tote wall with an orange "Ready" chip and "All plans →"; pressing it again or Escape closes it.
2. On a phone, opening Menu shows the plans under the "Plans" row in the same order, with the same chips.
3. A plan the engine marks `coming` shows as plain text with an "In the shop" chip and does nothing when tapped.

## Requirements
1. **Wide menu.** Under the "Plans" link a 340 px panel (`--paper`, 1 px `--hairline` border, 24 px corners, 8 px padding), opening 8 px below the bar, with one row per plan (52 px tall, 14 px side padding, rounded corners) and a final row **All plans →** (44 px tall, hairline above, `--orange-ink`, weight 600). The ⌄ toggle sits inside the "Plans" pill.
2. **Rows.** Plan name in Barlow Condensed 800, uppercase, 22 px; its chip on the right. A `live` plan: a link to the plan's page (ST-03's function), chip **Ready**; the row of the page you are on has the `--paper-tint` fill. A `coming` plan: not a link (`aria-disabled="true"`), `--graphite` text, chip **In the shop**. Rows follow the order the API returns. Plan names and counts come only from the plan list; if it is empty (loading, failed, or no plans) the panel holds just "All plans →".
3. **Opening and closing (wide): disclosure pattern, no hover.** "Plans" stays a plain link to `/plans`. Next to it sits a separate ⌄ toggle button (44 px target, `aria-label="Show plans"`, `aria-expanded`, `aria-controls`) that opens and closes the panel on click, tap or Enter/Space. Nothing opens by hovering or by focus alone. Escape or moving focus out closes it, returning focus to the toggle; a click elsewhere closes it. The panel is a plain list of links (no `role="menu"`), reached in Tab order; arrow keys are not required.
4. **Phone.** Inside the opened Menu (ST-03), under the "Plans" row: the plans as 48 px rows (condensed 20 px, 12 px side padding, 16 px corners, the current one filled `--paper-tint`) with the same chips, then the "About" row. The "Plans" row itself links to `/plans`. A `coming` plan is text, not a link.
5. **Stays out of the way.** The panel overlays the page (it never pushes the header's width), stays inside the viewport at 900 px and wider, and has a higher stacking order than page content, including the 3D viewer.
6. No plan name, id or page address is written in the menu's code (SS-D5).
7. Not in this story: registering coming plans in the engine (epic.md, Q6), plan pages, and the footer's plan list (ST-05).

## Assumptions
- ST-03 is merged: the header, the shared plan list and its plan-to-address function exist.
- ST-02 is merged: the chip styles exist.

## Acceptance criteria
1. **ST-04.AC1** Given a recorded plan list with one live plan, when the ⌄ toggle is clicked at 1280 × 800, then a panel opens listing that plan with the Ready chip, then "All plans →", and `aria-expanded` is true; hovering alone opens nothing; clicking the toggle again closes it.
2. **ST-04.AC2** Given a recorded list of one live and two coming plans, when the menu is open at 1280 × 800, then the rows follow the API's order, the live row is a link to its page, and each coming row has the "In the shop" chip, is not a link and has `aria-disabled="true"`.
3. **ST-04.AC3** Given the keyboard, when Tab reaches the toggle and Enter is pressed, then the panel opens; Tab goes through its rows then on to "About"; Escape closes it and focus returns to the toggle.
4. **ST-04.AC4** Given the "Plans" link, when it is clicked or tapped, then the address becomes `/plans` and the panel stays as it was.
5. **ST-04.AC5** Given the plan list empty or failing, when the panel opens, then it holds only "All plans →" and no error shows.
6. **ST-04.AC6** Given a phone (375 × 812, touch) with Menu open, when read from top to bottom, then the rows are Home, Plans, the plans with their chips, About; tapping a live plan goes to its page and closes the menu; tapping a coming plan does nothing.
7. **ST-04.AC7** Given the menu open over the plan page's 3D model on desktop, when screenshotted, then the panel is fully visible above the canvas (screenshots at both sizes in the PR).
8. **ST-04.AC8** Given a made-up plan list, when the menu renders, then it shows that plan; a check shows no plan name or id is in the menu's source.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes

**What was built** (all in `web/src/app/layout/site-header/`, plus tests):
- The "Plans" link now sits in a pill with a separate ⌄ toggle button (`aria-label="Show plans"`, `aria-expanded`, `aria-controls="plans-panel"`). The link still goes to `/plans`; the toggle opens and closes a 340 px panel of the plans from the shared list (`PlansService`), one row per plan with a Ready or In the shop chip (ST-02's `.chip` styles), then "All plans →". Nothing opens on hover or focus.
- One list serves both sizes. Wide: the panel is a drop-down shown while open. Below 900 px (CSS only): the same list is always shown under the "Plans" row inside the open Menu as 48 px rows, the toggle and "All plans →" are hidden, and the Plans row links to `/plans`.
- A `live` plan is a link (row of the page you are on has the `--paper-tint` fill and `aria-current="page"`); anything else is a `<span aria-disabled="true">` with `--graphite` text, not focusable, no click action.
- Closing: toggle again, Escape (focus goes back to the toggle), focus moving out of the pill, a click elsewhere, choosing a row, or resizing the window. The "Plans" link leaves the panel as it was (AC4). The panel is a plain `<ul>` of links, no `role="menu"`.
- No plan name, id or address is written in the menu's code; the existing no-plan-names script check (`web/scripts/viewer-generic.test.mjs`) now also runs as `ST04_AC8`.

**Decisions the story left open**
- **Panel alignment.** On a plan's page "Plan your build" is hidden, so the Plans pill sits near the right edge and a panel hung from its left edge ran off the screen (found by the AC7 browser test). The panel hangs from the pill's left edge when it fits (16 px margin) and from its right edge otherwise; measured each time it opens.
- **Toggle size.** The toggle is 44 px wide and as tall as the pill's row (40 px; 44 px on a touch screen), with an invisible `::after` lifting its tap area to 44 px so the bar stays 48 px high.
- **ST-03 tests changed.** The plan rows live inside the bar's `<nav>`, so ST-03's tests that counted every link in it now count only the three bar links (`a.link`), the desktop Tab order gained the toggle, and the 44 px check lists the toggle (40 px visible, 44 px tap area). The three bar links' CSS selector went from `.links a` to `.links .link` for the same reason; nothing about how they look changed.
- A route change does not close the wide panel on its own (AC4 says the Plans link leaves it as it was, so Back and Forward leave it too); choosing a row closes it.
- The toggle's name stays "Show plans" while open (the story fixes the label); `aria-expanded` carries the state.

**Not done:** registering coming plans in the engine (epic.md Q6; EP-Plan-Engine/CR-17), plan pages, the footer's plan list (ST-05), as the story says. The built app has no `/plans` page yet, so tests check where the links go, not the destination.

**Tests that prove each AC**
- AC1: unit `ST04_AC1 the toggle opens the panel…`, `ST04_AC1 crossing the 900 px breakpoint…`; browser `ST04_AC1 desktop: hovering opens nothing…` (sizes, colours, 8 px gap), `ST04_AC1 … hangs from the left edge`.
- AC2: unit `ST04_AC2 rows follow the API order…`, `ST04_AC2 the row of the page you are on is marked on …`; browser `ST04_AC2 the rows follow the API order…` (phone and desktop).
- AC3: unit `ST04_AC3 Escape closes…`, `ST04_AC3 focus leaving the Plans pill…`; browser `ST04_AC3 keyboard…` (Enter, Space, Tab order, Escape, focus back) and `ST04_AC3 a click anywhere else…`.
- AC4: unit `ST04_AC4 the Plans link goes to /plans…`, `ST04_AC4 choosing a plan or "All plans"…`; browser `ST04_AC4 the Plans link goes to /plans…`.
- AC5: unit `ST04_AC5 with the plan list empty / failing / not answered yet…`; browser `ST04_AC5 … empty / failing …`.
- AC6: unit `ST04_AC6 tapping a live plan in the phone Menu…`; browser `ST04_AC6 phone: Menu lists Home, Plans, the plans with their chips, then About…`, plus `ST04 at 360 px wide…` (no sideways scroll, no control under 44 px).
- AC7: browser `ST04_AC7 desktop: the open panel is fully visible above the 3D model, and inside the screen at 900 px` (the topmost element at five points of the panel is the panel). Screenshots: `web/test-results/shots/desktop-plans-menu-open.png`, `phone-plans-menu-open.png`, `phone-plans-menu-360.png`.
- AC8: unit `ST04_AC8 a made-up plan list shows that plan`; browser `ST04_AC8 a made-up plan list shows that plan in the menu`; script `ST04_AC8 the site header, its Plans menu and the shared plan list name no plan…`.

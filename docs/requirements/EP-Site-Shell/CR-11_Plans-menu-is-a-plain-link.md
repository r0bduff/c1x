# CR-11: "Plans" in the header is a plain link (→ ST-04)

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Change request → ST-04 (built, #204) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | EP-Home-and-About ST-03 (the Plans page the link goes to) |
| Design refs | Revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`), board `Header` (desktop and phone); SS-D16 |

## Intent
To make "Plans" in the header go straight to the plans page with no dropdown, so the user reaches every plan in one tap, because Robert decided the Plans menu item goes straight to the all-plans page and the site never shows a plan as "in the shop".

## What changes
ST-04 added a ⌄ toggle beside "Plans" that opens a panel listing each plan with a Ready or In the shop chip, and the same rows under "Plans" in the phone menu. This change removes the toggle, the panel, the chips and the phone menu's plan rows, with their styles and tests. "Plans" stays a plain link to `/plans` and stays marked as current on the plans page and on any plan page.

## Definition of done
This change is complete when "Plans" in the header, on desktop and in the phone menu, is a single link to `/plans` with nothing that opens beside or under it.

## Verified when
1. On a desktop, the header shows "Plans" as a pill link with no ⌄ beside it; clicking it opens `/plans`.
2. On a phone, opening Menu shows the rows Home, Plans, About, and nothing under Plans.
3. On the tote wall plan page, "Plans" shows as the current section.

## Requirements
1. **Desktop:** remove the ⌄ toggle button, the 340 px panel, its rows and chips, and their open and close handling (ST-04 Requirements 1 to 3 and 5). "Plans" stays the plain link to `/plans` it already is.
2. **Phone:** remove the plan rows and chips under "Plans" in the opened Menu (ST-04 Requirement 4). The rows are Home, Plans, About, each a link, 48 px tall.
3. **Current section:** "Plans" is marked current (`aria-current="page"` on `/plans`, the current style on a plan page) as ST-03 already does.
4. **Clean up:** delete the menu's component code, styles and tests that only served the panel and the chips. The header no longer needs the plans list; if nothing else in the header uses it, stop asking for it there (the footer and pages still use the shared service).
5. Not in this story: the footer's plan list (ST-05), the header's other links.

## Assumptions
- No other header feature depends on the panel's code.

## Acceptance criteria
1. **CR-11.AC1** At 1280 × 800, given the header, then there is no button labelled "Show plans" and nothing opens on click, hover or focus next to "Plans"; clicking "Plans" goes to `/plans`.
2. **CR-11.AC2** At 375 × 812 with touch, given Menu open, then the rows read Home, Plans, About from top to bottom, each a link at least 44 px tall, and no chip reads "Ready" or "In the shop".
3. **CR-11.AC3** Given `/plans`, then "Plans" has `aria-current="page"`; given `/tote-wall`, then "Plans" shows the current style.
4. **CR-11.AC4** Given the repository, then no header code, style or test mentions the plans panel, "Show plans", "Ready" chips or "In the shop", and the web build, lint and tests pass.
5. **CR-11.AC5** The other ST-03 header tests (skip link, phone menu open and close, floating header on Home) still pass; the console is clean.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
**Built.** `web/src/app/layout/site-header/`: removed the ⌄ toggle, the 340 px panel, its rows and chips, the phone menu's plan rows, and all their code (open/close signals, Escape/click/focus-out/resize handling, alignment measuring), styles and tests. "Plans" is now rendered like Home and About: one `<a class="link">` to `/plans`.

**Decisions left open.** The header still injects the shared plans list: "Plan your build" points at the live plan and the button hides on a plan page, both from that list, so Requirement 4's "stop asking for it" does not apply. `pagePath` on the component was dropped (the template no longer needs it).

**Not done.** Nothing. The `chip` styles in `styles.css` are shared with the Plans page and footer-side work, so they stay.

**Tests.**
- AC1: `CR11_AC1` (unit, `site-header.spec.ts`) and `CR11_AC1 desktop` (e2e, 1280×800).
- AC2: `CR11_AC2` (unit) and `CR11_AC2 phone` (e2e, 375×812 touch, rows ≥ 44 px).
- AC3: `CR11_AC3` ×2 (unit: `/plans` has `aria-current`, `/tote-wall` has the current style) and `CR11_AC3` (e2e).
- AC4: the old ST-04 panel tests were deleted; the web build, lint and tests are run by `run-checks`.
- AC5: the existing ST03 tests are unchanged and pass; the Tab-order and short-controls e2e tests drop the toggle.

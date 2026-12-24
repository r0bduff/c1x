# CR-16: At a glance fits long words

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Change request (→ CR-10) |
| Agent | Front end |
| Size | XS |
| Release | 0.7.0 |
| Depends on | none |
| Design refs | Readiness review for 0.7.0 (Robert's go-ahead, 2026-12-23); board `ColdFrame` |

## Intent
To keep every fact in At a glance inside its own cell, so a visitor can read it, because the cold frame's "polycarbonate" runs over the next fact on a desktop.

## What changes
- **CR-10** put every fact in one row on a desktop, however many there are. The row now wraps when the facts don't fit.

## Definition of done
This change is complete when no plan's At a glance has text crossing into another cell at either size.

## Verified when
1. On UAT, the cold frame page at 1280 wide shows "26 in corrugated polycarbonate panels" inside its cell.
2. The other three plans' strips still read clearly on a desktop.
3. The phone layout is unchanged.

## Requirements
1. **Desktop.** When the facts would be too narrow in one row, they wrap to a second row. A cell is never narrower than its longest word. Dividers stay clean, with no doubled or missing lines.
2. **Any plan.** This works from the space available, not from a plan's name or a fixed number of facts.
3. **Phone** (375 × 812 with touch, and down to 360 wide): two columns as today, and no text crosses a cell.
4. Text size and wording don't change.

## Assumptions
- Live pages show fewer facts than UAT, because sample facts don't show there. Both must fit.

## Acceptance criteria
1. **CR-16.AC1** Given the cold frame at 1280 × 800, then no cell's text is wider than its cell, with the sample facts shown and with them hidden.
2. **CR-16.AC2** Given each of the other three plans at 1280 × 800 and at 900 wide, then the same.
3. **CR-16.AC3** Given all four plans at 375 × 812 and 360 wide, then the same, in two columns.

## Questions
(none)

## Implementation notes
**Built** (front end, CSS only): from 900 px, `pages/plan/plan.css` draws At a glance as a wrapping flex row instead of a one-row grid. Each cell's minimum width is its longest word, the first cell takes twice the share, and each row fills the strip, so the dividers stay whole. The phone's two columns are unchanged.

**Decision the story left open:** "too narrow" means narrower than the longest word (Req 1), so a long strip such as the cold frame's stays in one row at 1280, with values over several lines.

**Tests** (`e2e/plan-top.spec.ts`): `CR16_AC1…`, `CR16_AC2…`, `CR16_AC3…`, each with sample facts shown (UAT) and hidden (production); `CR16_AC1 Req 1…` for the second row. Each plan is drawn by giving the tote wall page that plan's `glance` words, because no recorded cold frame or power wall answer exists.

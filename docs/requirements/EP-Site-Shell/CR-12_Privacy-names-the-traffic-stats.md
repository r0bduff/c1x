# CR-12: The Privacy section names the traffic stats (→ ST-06)

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Change request → ST-06 (built, #197) |
| Agent | Front end |
| Status | Draft (0.4.0 continuity review, 2026-12-15); filed only on Robert's yes |
| Release | 0.4.0. **Blocks shipping 0.4.0**: once it's live the current wording is false |
| Depends on | none (ST-01 already put the stats tags on every page) |
| Card fields | Front end · Sonnet · Size XS |
| Design refs | ST-06 requirement 2; ST-01 requirement 5; decisions SS-D13 (amended here) and SS-D15 |

Replaces follow-up card #234, which closes when this card is filed.

## Intent
To make the Privacy section say what the site really does with visits, so the user can trust what C1X tells them, because ST-01 added Robert's Umami stats and heat-map script to every page while ST-06's copy still says "C1X uses no analytics", which becomes false the day 0.4.0 goes live.

## What changes
ST-06 requirement 2 set the analytics paragraph to "C1X uses no analytics and no advertising cookies" (SS-D13, written before Robert added the stats tags on 2026-12-12). It now reads as Requirement 1 below. SS-D13's analytics clause is replaced by this CR; the rest of SS-D13 and all of SS-D15 (hosting and 60-day logs) stand. Everything else on the Legal page stays word for word.

## Definition of done
This change is complete when the Legal page's "Analytics and cookies" paragraph names the traffic stats and the heat maps in plain words, and no line on the page says C1X uses no analytics.

## Verified when
1. `/legal#privacy` shows the new paragraph under "Analytics and cookies" at phone and desktop size.
2. Searching the page for "no analytics" finds nothing.
3. The effective date reads the day 0.4.0 goes live.

## Requirements
1. **Copy.** The paragraph under "Analytics and cookies" reads, in Robert's voice like the hosting line:
   "I count visits with Umami, which runs on my own server at stats.cutonce.build. It sets no cookies and doesn't follow you to other sites. It also makes heat maps of where people click and scroll on a page, so I can find what's confusing and fix it. It doesn't record visits or what you type. C1X uses no advertising cookies."
2. The "Do Not Track" paragraph stays; it is still true (nothing follows visitors across sites).
3. The effective date stays in its one place in `legal.ts` (today "December 12, 2026", a placeholder) and is set to the day 0.4.0 goes live in the release's last PR, as ST-06 requirement 2 already says. The release record's notes carry that reminder.
4. Not in this story: the full Legal and Privacy pass (0.10 in the release plan), a cookie banner (none is needed with no cookies).

## Assumptions
- The two Umami tags in `web/src/index.html` (ST-01 requirement 5) stay as they are.
- Robert confirmed on 2026-12-15: Umami is self-hosted, session recording is not enabled, and only heat maps are on.

## Acceptance criteria
1. **CR-12.AC1** Given `/legal`, when the Privacy section renders, then the "Analytics and cookies" paragraph is exactly Requirement 1's text, at 375 × 812 and 1280 × 800, with no sideways scroll at 360 px.
2. **CR-12.AC2** Given the built app, then no page's text contains "no analytics".
3. **CR-12.AC3** Given the Legal page's other sections, then their text is unchanged from ST-06 (the existing ST-06 tests still pass).

## Questions
None. Answered by Robert on 2026-12-15 (see Assumptions).

## Implementation notes
- Replaced the one line under "Analytics and cookies" in `web/src/app/pages/legal/legal.html` with Requirement 1's text, character for character (straight apostrophes, as written in the requirement). Nothing else on the page changed; the effective date stays in `legal.ts` for the release's last PR (Requirement 3).
- Tests (`web/e2e/legal.spec.ts`, phone and desktop; phone runs at 360 px): `CR12_AC1` checks the exact paragraph and no sideways scroll; the same test covers AC2 (the page text has no "no analytics"). Other pages carry no such text (grep of `web/` finds none). AC3 is the existing ST-06 tests, unchanged and still run.

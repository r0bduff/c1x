# ST-01: The ink look's frame: header, footer, Support, Get my plans back and Legal

| Field | Value |
|---|---|
| Epic | EP-Ink-Look |
| Type | Story (changes EP-Site-Shell ST-02, ST-03, ST-05 to ST-07, CR-14) |
| Agent | Front end |
| Size | M |
| Release | 0.7.0 |
| Status | Built first, written after (#560); tracked on the board |
| Depends on | none |
| Design refs | SS-D27; the redesign mockup's header, footer, Support, Get my plans back and Legal boards |

## Intent
To give every page the ink look's header and footer, and to rebuild Support, Get my plans back and Legal in that look, so the first three pages of the redesign are live and the rest of the site can follow on the same styles.

## Definition of done
This story is complete when every page has the new header and footer, and Support, Get my plans back and Legal show the ink look with their forms and links working as before.

## Verified when
1. On UAT, the header on Home shows the logo and one button on a phone, and every other page shows the logo and its three links.
2. The footer on any page has three columns: Plans, Site and Support.
3. `/support#refund` opens the support form set to a refund, and Legal's index stays in view and marks the part being read.

## Requirements
1. **Shared styles.** Stack Sans fonts and `web/src/styles/ink.css`, every rule under `.ink` on a page's `<main>`, so pages without it don't change.
2. **Header, every page.** No Menu pill. On a phone, Home shows its button; every other page shows the three links. On an ink page the header floats over the page, below the UAT banner.
3. **Footer, every page.** Three columns in this order: Plans, Site, Support. The AI help line and safety link stay (EP-Site-Shell CR-15).
4. **Support** rebuilt in the ink look with the same form, spam check and messages. `/support#refund` opens the form on a refund.
5. **Get my plans back** rebuilt in the ink look with the same form and messages.
6. **Legal** rebuilt in the ink look with the same headings and order. Its index stays in view and marks the part being read.
7. **Words.** The site says "purchased", not "bought". `info@cutonce.build` leaves Support and Legal.
8. **Drawings.** The ink drawings of each plan live in `web/public/drawings/` (a full and a small `.webp` each).
9. Not in this story: attaching an image on Support (the endpoint takes text only), and the other ink pages (ST-02, ST-03).

## Assumptions
- The support form endpoint and Get my plans back endpoint are unchanged (EP-Paid-Plans).

## Acceptance criteria
1. **ST-01.AC1** Given any page at 360, 375 and 1280 wide, then the header shows the logo and Home, Plans and About on one row with nothing overflowing, and Home alone shows its button in place of the links on a phone.
2. **ST-01.AC2** Given an ink page, then the header floats over the page below the UAT banner.
3. **ST-01.AC3** Given any page, then the footer shows the brand block, then Plans, Site and Support in that order, and the bottom line.
4. **ST-01.AC4** Given `/support#refund`, then the form opens on a refund with the plan select listing only released paid plans.
5. **ST-01.AC5** Given Legal at 360 wide, then nothing scrolls sideways, and the index stays in view and marks the section being read.
6. **ST-01.AC6** Given Support, Legal and Get my plans back, then none says "bought" or shows `info@cutonce.build`.
7. **ST-01.AC7** Given a page without `.ink` (the plan page), then its look is unchanged.

## Questions
(none)

## Implementation notes
Built in #560 from the redesign mockup, before this story was written. The checks are the existing Site-Shell browser tests, updated for the new look and still named for their first story: `site-header.spec.ts` (ST03_AC1, ST03_AC4, ST03_AC7: AC1, AC2), `site-footer.spec.ts` (ST05_AC1: AC3), `support.spec.ts` (AC4), `legal.spec.ts` (ST06_AC5: AC5), `fine-print.spec.ts`, `shared-look.spec.ts` and the unit tests in `site-header.spec.ts`, `site-footer.spec.ts` and `recovery.spec.ts`. The "no network" check can't run behind the build machine's proxy; it runs in CI.

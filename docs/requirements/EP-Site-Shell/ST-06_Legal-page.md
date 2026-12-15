# ST-06: Legal page

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-02 (the text-page frame) |
| Design refs | [decisions.md](decisions.md) SS-D8; artifact boards "Legal · desktop" and "Legal · phone"; epic.md Q2 |

## Intent
To publish the site's safety notes, terms of use and privacy statement on one page that the footer links to, so the user can read the rules and the risks before they cut anything, because woodworking is dangerous and C1X plans carry no guarantee.

## Definition of done
This story is complete when `/legal` shows the Safety, Terms and Privacy sections as designed, each reachable by its own address (`/legal#safety`, `#terms`, `#privacy`), readable on a phone and desktop.

## Verified when
1. `/legal` shows the heading "Legal", an effective date, three jump pills and the three sections with the designed text.
2. Opening `/legal#privacy` lands on the Privacy section with its heading in view.
3. Privacy mentions `support@cutonce.build` as a working mail link and contains no square-bracket placeholders.

## Requirements
1. Route `/legal`, browser title "Legal · C1X". Use the text-page frame (ST-02): eyebrow "The fine print", heading "Legal", a mono meta line "Effective <date>" and the jump pills Safety, Terms and Privacy; sections `id="safety"`, `id="terms"`, `id="privacy"`, each labelled by its heading (`aria-labelledby`).
2. **Copy** is the artifact's Legal board text (headings and paragraphs exactly as designed) with these changes from Robert's answers (epic.md Q2; the story's Questions below lists what is open): the hosting blank reads "Hosted on a server I run, behind Cloudflare. Server logs are kept for 60 days." (Robert, 2026-12-12; no other logs are mentioned) and the analytics blank reads that C1X uses no analytics; the paragraph "Your saved designs" is removed and replaced by a short paragraph saying a share link holds only the plan's settings, like the number of bays and rows; the effective date is the day 0.4.0 goes live. The effective date lives in one place in the code.
3. Jump pills and the footer's links open the section directly (the app already scrolls to `#` targets). A section reached by address starts below the top of the window with its heading visible, not hidden behind anything.
4. Email addresses on the page are `mailto:` links.
5. Phone (375 × 812): the page is one column with 16 px side padding; the heading scales down (about 56 px); the three pills wrap onto lines of their own if they must; paragraphs are 17/27. Desktop: a 760 px reading column.
6. Not in this story: legal review of the wording, a cookie banner or analytics wording (0.12), and any copy beyond the artifact's.

## Assumptions
- ST-02 is merged: the text-page frame, jump pills and links exist.
- All Q2 answers are in (decisions.md SS-D13, SS-D15); the live date is filled in when the release ships.

## Acceptance criteria
1. **ST-06.AC1** Given `/legal` at 1280 × 800, when it loads, then it shows the eyebrow, "Legal", "Effective …", three pills and, in order, the sections Safety, Terms and Privacy, each with the heading and paragraphs of the approved copy.
2. **ST-06.AC2** Given `/legal#terms` opened directly (and again from the footer's Terms link on another page), when the page loads, then the Terms heading is inside the window and not covered by anything.
3. **ST-06.AC3** Given the page's text, when searched for `[` and `]`, then there are no placeholder brackets; and "Effective" is followed by the approved date.
4. **ST-06.AC4** Given `support@cutonce.build` on the page, when read, then it is a `mailto:` link.
5. **ST-06.AC5** Given a phone (375 × 812, touch) and a desktop, when the page is scrolled top to bottom, then there is no sideways scrolling at 360 px, the pills are at least 40 px tall with 44 px touch areas, and every section reads in one column (browser tests at both sizes; screenshots in the PR).
6. **ST-06.AC6** Given the page, when the header and footer render around it, then no header link is marked current (ST-03.AC5).

## Questions
(none)

## Implementation notes
**Built**
- `/legal` (title "Legal · C1X"): `web/src/app/pages/legal/` (`legal.ts`, `.html`, `.css`) on the ST-02 text-page frame, route added in `app.routes.ts`. Copy is the artifact's `Legal.dc.html` text word for word, with the Req 2 changes: the hosting sentence ("Hosted on a server I run, behind Cloudflare. Server logs are kept for 60 days."), "C1X uses no analytics and no advertising cookies.", and the "Your saved designs" paragraph replaced by a "Share links" paragraph.
- The effective date is one constant (`EFFECTIVE` in `legal.ts`).
- Jump pills are router links with a fragment (`routerLink="/legal" fragment="…"`), not bare `href="#…"`: the app has `<base href="/">`, so a bare hash link leaves the page for `/#…`.
- Angular's anchor scrolling ignores CSS `scroll-margin`, so a section reached by address landed under the sticky UAT banner. `app.config.ts` now sets the viewport scroller's offset to `--env-banner-height` (0 in production). This also applies to the home page's `#how` jumps (they now stop below the banner too).
- `.jump-pill` in `styles.css` gains a 44 px touch area (`::after`, 2 px each side) around its 40 px box.

**Decisions the story left open**
- **Effective date is a stand-in: December 12, 2026 (the build day).** The story says it is the day 0.4.0 goes live, which is not known yet. `ship-release` / Robert must change `EFFECTIVE` in `legal.ts` before the release PR merges.
- The replacement paragraph sits under an h3 "Share links".

**Not done, and why**
- AC2's "again from the footer's Terms link on another page": the footer (ST-05) is not built yet. The router-link path is covered by the pill test (same mechanism); re-check the footer link when ST-05 lands.

**Proof by acceptance criterion** (`web/e2e/legal.spec.ts`, each at phone and desktop)
- AC1: `ST06_AC1 the eyebrow, heading, date, three pills and three sections in order` (screenshots `test-results/shots/<size>-legal.png`).
- AC2: `ST06_AC2 /legal#terms lands on the Terms heading, and a pill takes you to Privacy` (heading in view, nothing at its centre point but itself, below the banner; screenshot `<size>-legal-privacy.png`).
- AC3: `ST06_AC3 no square brackets, and "Effective" is followed by a date`.
- AC4: `ST06_AC4 support@cutonce.build is a mailto link`.
- AC5: `ST06_AC5 one column, no sideways scroll at 360 px, pills 40 px tall with a 44 px touch area`.
- AC6: `ST06_AC6 no header link is marked current`.

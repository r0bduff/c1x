# CR-15: Say the site is made with AI help, in the footer and on the Legal page (→ ST-05, CR-14)

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Change request → ST-05 (site footer) and CR-14 (Legal page) |
| Agent | Front end |
| Status | Draft (Robert, 2026-12-17); filed on his yes |
| Release | 0.6.0 |
| Depends on | none |
| Card fields | Front end · Sonnet · Size XS |
| Design refs | SS-D20 (this change); ST-05 (footer), CR-14 (Legal page to the revised design) |

## Intent
To tell every visitor, on every page, that C1X is designed by its team and built and maintained with the help of AI, so nobody buys a plan thinking it was made without AI and feels misled, because Robert uses AI throughout C1X and wants that to be plain before anyone pays (Robert, 2026-12-17).

## What changes
- **ST-05** gave the footer's bottom row the copyright line and one safety line ("Build safely: …" with a "Safety notes" link). A second line is added beside the safety line. The safety line stays word for word: it protects people building tall and wall-hung furniture.
- **CR-14**'s Legal page gains one short sub-section under "Terms of use", with an anchor the footer links to. Everything else on the page stays word for word.

## Definition of done
This change is complete when every page's footer carries the AI line with its link, and the Legal page explains in a few plain sentences who makes C1X and what AI helps with.

## Verified when
1. Any page's footer shows "Designed by our team, built and maintained with the help of AI." with a "How we use AI" link, under or beside the safety line, at phone and desktop size.
2. The link opens `/legal#ai` and scrolls to the new sub-section.
3. The safety line and its "Safety notes" link are unchanged.

## Requirements
1. **Footer line.** In the footer's bottom row, after the safety line, a line in the same small type: "Designed by our team, built and maintained with the help of AI." followed by a link "How we use AI" to `/legal` with fragment `ai`, styled like "Safety notes". No name, no icon.
2. **Legal sub-section.** In the "Terms of use" section, after "What you can do" and before "No guarantees", a sub-heading `<h3 id="ai">How C1X is made</h3>` and one paragraph:
   "Our team designs the plans, the brand and the site, and makes every decision about them. We use AI tools to help write the site’s code and content and to keep it running. A person on our team reviews what they produce before it goes live."
   The page's typographic apostrophe (’) is used, as in the rest of the page.
3. **Jump pills.** No new pill: the sub-section sits inside "Terms of use", which already has one.
4. **Wording source.** The paragraph follows the common disclosure pattern ("created with the assistance of AI tools and reviewed by a member of our team"); Robert asked for "our team", never his name (2026-12-17).
5. Not in this change: a per-plan or checkout notice, an AI label on images or plan content, a cookie or consent change, any other Legal text.

## Assumptions
- The footer's bottom row already wraps on a phone; a second short line fits without a new layout.

## Acceptance criteria
1. **CR-15.AC1** Given any page, when the footer renders, then its bottom row contains exactly Requirement 1's sentence and a "How we use AI" link whose href is `/legal#ai`, at 375 × 812 and 1280 × 800, with no sideways scroll at 360 px.
2. **CR-15.AC2** Given the footer, then the safety line's text and its "Safety notes" link (`/legal#safety`) are unchanged (the existing ST-05 tests still pass).
3. **CR-15.AC3** Given `/legal#ai`, then the "How C1X is made" sub-section is in view, under "Terms of use", and its paragraph is exactly Requirement 2's text.
4. **CR-15.AC4** Given the Legal page's other sections, then their text is unchanged (the existing ST-06 and CR-14 tests still pass).

## Questions
None. Robert chose the footer, the wording and "our team" on 2026-12-17.

## Implementation notes

The shared footer shows the approved AI disclosure after the safety line. The new link uses the same small type, underline and 44 px phone target as Safety notes. The disclosure sits beside the safety line at desktop width and below it on a phone.

The Legal page adds “How C1X is made” between “What you can do” and “No guarantees.” The existing fragment scrolling handles `/legal#ai` and accounts for the sticky UAT banner. The jump pills and existing Legal copy are unchanged. The change covers the footer and Legal page only.

- **CR-15.AC1** `CR15_AC1` checks the footer wording and link on phone and desktop and checks for horizontal overflow at 360 px. `ST05_AC5` checks touch target heights.
- **CR-15.AC2** `CR15_AC2` and the existing ST-05 tests check the safety copy and destination.
- **CR-15.AC3** `CR15_AC3` follows the footer link and opens the address directly, checking the wording and where the page lands at both sizes.
- **CR-15.AC4** `CR15_AC4` checks the existing Legal headings and pills alongside the ST-06 and CR-14 regression tests. The Legal template diff adds only the new heading and paragraph.

Playwright saves phone and desktop screenshots in `web/test-results/shots/` with the suffixes `-cr15-footer.png` and `-cr15-legal.png`.

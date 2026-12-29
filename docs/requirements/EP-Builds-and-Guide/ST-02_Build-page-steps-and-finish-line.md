# ST-02: Build page: steps, finish line and printing

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | M |
| Depends on | ST-01; EP-Plan-Engine CR-21 and CR-22 for live step text; EP-Model-Viewer CR-16 (step playback); EP-Home-and-About ST-02 (coffee card) |
| Design refs | `docs/design/revised/Build.dc.html` and `BuildPhone.dc.html`, from "Build steps" to the end; design system; release plan items 26, 36, 37, 78 |

## Intent
To show every build step on the build page, grouped in phases, with a still of the model at that step, the parts it uses, its check and caution and a "2 people" badge where the plan says so, then a finish line with the next plans and the tip card, and a print stylesheet that prints the whole guide cleanly, so a builder can follow the plan on paper or on a screen, because deep build steps are what sets C1X apart (Robert, 2026-12-13).

## Definition of done
This story is complete when the build page shows every step of the configure response in the board's layout, phase headings count their steps, each step's still shows the model at that step, the finish line follows, and printing the page gives a clean guide without the site frame.

## Verified when
1. On UAT, the tote wall's build page lists every step under its phase with its text, USES line and check, and each step's still highlights its new parts.
2. Printing from the browser (or the page's print button) gives pages with no header, footer or buttons, and no step split across a page where avoidable.
3. "Report a problem with this step" opens the Support form with the plan, step and page address filled in (DF-013).

## Requirements
1. **Steps lead and phases.** "Build steps", the plan's lead, and a row of phase chips (label and step count, from CR-21's `phase`) that jump to each phase. "Walk through it in 3D" links to the step player (ST-03) with the same query.
2. **Step card.** Per step: phase label and "step N of M in this phase", the title, a badge when the step is the first in a phase, "2 people" when `people` is 2 or more, a still of the model at that step (the viewer's step playback, CR-16, drawn once per step as an image or a paused canvas with "new this step" and "built so far" shading), the text, "USES" with the letters and names of the parts it works on (`worksOn`, CR-22), "Check:" and "Caution:" lines when present.
3. **Report a problem.** Under each step, "Report a problem with this step", a link that opens the Support form (`/support`) in a new tab with the plan name, step number, step title and page address already in the message (Robert, 2026-12-28, DF-013). The photo line from release plan item 78 ("Built it? Send a photo") is a `mailto:` in the finish line to the support address the Legal page lists (EP-Site-Shell ST-06), with the subject "{plan name}, my build" and the page address in the body, so a first-build plan's review ask has somewhere to point (Robert, 2026-12-15).
4. **Finish line.** The board's finish line: caption and lead from the plan (a display draft until CR-27 content), "Your next build" with up to two live paid plans from the plans list (names, prices and descriptions as sent, never written in the front end) and "See the plans", and the coffee card with "Buy me a coffee" as built (EP-Home-and-About ST-02).
5. **Reduced motion.** With reduced motion on, the stills are static. Once the build page is live (ST-01 Req 1), "Watch it build" (EP-Model-Viewer CR-16 Req 7) gains the design's second sentence, pointing to the build steps, on the home page and the plan page.
6. **Print stylesheet.** `@media print` for the build page: no site header, footer, buttons or 3D canvas (each step's still prints as its image), black text on white, the cut list and cutting diagram (ST-11, 0.6.0) on their own pages, steps kept whole where they fit (`break-inside: avoid`), the size stamp and page address on the first page. The print button and the browser's print give the same result.
7. **Print tip.** Beside the print button, the board's one-line tip on printing at 100% for the diagram.
8. **Steps as drafts.** Until steps carry `caption` (CR-21), the steps section on UAT shows the board's tote wall steps as a sample; in production the build page isn't live yet (ST-01 Req 1). When the server leaves a section's field out (as the 0.7.0 lock will for a visitor who hasn't bought a paid plan), that section draws nothing in production instead of failing, so 0.7.0 changes only the server.
9. Not in this change: the step player (ST-03), ticking steps (ST-04), the exploded view (0.6.0, ST-07), the PDF (0.7.0).

## Acceptance criteria
1. **ST-02.AC1** Given a response with steps in three phases, then three phase chips show with their counts and each step sits under its phase in order.
2. **ST-02.AC2** Given a step with `people` 2, then its card shows "2 people"; with `check` and `caution`, then both lines show.
3. **ST-02.AC3** Given a step that works on parts B and C, then its USES line lists B and C with their names.
4. **ST-02.AC4** Given a step, then "Report a problem with this step" opens the Support form with the plan name, step number and page address in the message.
5. **ST-02.AC5** Given print media, then the site header, footer, buttons and canvas aren't printed and every step's still prints as an image.
6. **ST-02.AC6** Given the finish line, then the coffee card is drawn as EP-Home-and-About ST-02 builds it, with or without a tip link.
7. **ST-02.AC7** Given reduced motion, then no step still animates.
8. **ST-02.AC8** Given production and a response whose steps carry no `caption` past the first two, then only those steps are drawn and the page doesn't fail.
9. **ST-02.AC9** Given the finish line, then "Built it? Send a photo" is a `mailto:` to the support address with the plan name in the subject and the page address in the body.

## Questions
(none)

## Implementation notes
**Built** (front end only), in `web/src/app/pages/build/` (`build-data.ts` `stepCards`, `mailto`; `build.html`, `build.css`): the Build steps section after the cutting diagram (lead, phase chips that jump with the same query, "Walk through it in 3D" to `/:planId/build/steps`, the new/built legend), a phase heading with its step count above each phase, and a card per step (title, "Step N of M in this phase", "First in {phase}" badge, "{n} people" pill from 2, the still, text, USES, Check, Caution, "Report a problem with this step"). Then the Finish line (the finished still, caption and lead, "Your next build", the coffee card, "Built it? Send a photo") and the print rules (`build.css` `@media print`, plus the site frame rule in `styles.css`). `PartsViewer` gained two inputs: `eager` (draw at once, so stills exist when someone prints) and `guide` (adds "Every step is in the build guide." to the reduced-motion line; the plan page passes its `showBuild`, Home passes the plan page's rule).

**Choices the story left open**
- *The still (req 2):* the viewer's `still` mode, one image per step. Parts of earlier steps look as they do; the step's own parts (added, or `worksOn`) are redrawn with the `reference-accent` (orange) look; later parts aren't drawn. So no viewer change was needed for the shading. A cut step shows the parts it works on, in place, not loose pieces. Containers keep their own look.
- *Phase heading:* "Phase N: {phase}" and "{n} steps", counted over the steps drawn. A step with no `phase` goes under "Steps".
- *USES:* the parts the step adds (a part's own `step`) plus `worksOn`, one row per part number as "B · Rail ×40", in letter order, parts with no letter last.
- *Steps lead:* "N steps in M phases. Each one shows ..." (the design's sentence, no plan words).
- *AC8:* a step without a `caption` isn't drawn. The ST-01 live rule (`buildLive`) needs at least one captioned step (changed in review from "every step", which made AC8's production case the 404 page), so in production and on UAT the captioned ones draw. The steps sample (`drafts/samples/steps.ts`) shows on UAT when no step has a caption.
- *Finish caption and lead:* no CR-27 field is named yet, so they are a UAT-only sample (`FINISH_SAMPLE`); nothing in production. "Your next build" draws only live paid plans from the list, so it is absent until one exists.
- *Print:* header, footer, banner (via `body:has(.build)`), the top row, the live model, buttons, links to other pages and the finish line aren't printed; the cut list and cutting diagram start their own pages; the page address prints under the size stamp. The print button still calls `window.print()`.
- *Print tip wording:* "Printing the cutting diagram? Set the scale to 100%, not "Fit to page", so the lengths come out true." (the board has no wording for it).
- *Support address:* `CONTACTS[0]` from the Legal page's contact list.

**Not done, and why**
- "Walk through it in 3D" has no page to open until ST-03 adds `/:planId/build/steps`.
- The story stick link under a step (the board's) is ST-05's.
- Print can't be checked as paper here; the browser test checks the print media rules (hidden pieces, break rules, still images).

**Proof by AC** (unit: `build/build.spec.ts`; browser: `e2e/build-steps.spec.ts`)
- AC1: `ST02_AC1` (three phases, counts, order, chips), browser `ST02_AC1` (both sizes, 44 px targets, no sideways scroll). AC2: `ST02_AC2` ×2. AC3: `ST02_AC3` ×2. AC4: `ST02_AC4`, browser `ST02_AC4 AC9`.
- AC5: `ST02_AC5` (still-mode pictures, print-hide markers), browser `ST02_AC5` (print media: frame, buttons, canvas hidden; images visible; break rules).
- AC6: `ST02_AC6`, browser `ST02_AC6`. AC7: `ST02_AC7`, browser `ST02_AC7`. AC8: `ST02_AC8` ×3. AC9: `ST02_AC9`, browser `ST02_AC4 AC9`.
- Changed: `e2e/watch-build.spec.ts` expects the second sentence (the fixtures' build page is live).

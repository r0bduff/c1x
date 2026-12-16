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
3. "Report a problem with this step" opens an email to the support address with the plan, size and step in the subject.

## Requirements
1. **Steps lead and phases.** "Build steps", the plan's lead, and a row of phase chips (label and step count, from CR-21's `phase`) that jump to each phase. "Walk through it in 3D" links to the step player (ST-03) with the same query.
2. **Step card.** Per step: phase label and "step N of M in this phase", the title, a badge when the step is the first in a phase, "2 people" when `people` is 2 or more, a still of the model at that step (the viewer's step playback, CR-16, drawn once per step as an image or a paused canvas with "new this step" and "built so far" shading), the text, "USES" with the letters and names of the parts it works on (`worksOn`, CR-22), "Check:" and "Caution:" lines when present.
3. **Report a problem.** Under each step, "Report a problem with this step", a `mailto:` link to the support address the Legal page lists (EP-Site-Shell ST-06) with the subject "{plan name}, step {N}" and the page address in the body. The photo line from release plan item 78 ("Built it? Send a photo") is a `mailto:` in the finish line with the same address, the subject "{plan name}, my build" and the page address in the body, so a first-build plan's review ask has somewhere to point (Robert, 2026-12-15).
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
4. **ST-02.AC4** Given a step, then "Report a problem with this step" is a `mailto:` to the support address with the plan name and step number in the subject.
5. **ST-02.AC5** Given print media, then the site header, footer, buttons and canvas aren't printed and every step's still prints as an image.
6. **ST-02.AC6** Given the finish line, then the coffee card is drawn as EP-Home-and-About ST-02 builds it, with or without a tip link.
7. **ST-02.AC7** Given reduced motion, then no step still animates.
8. **ST-02.AC8** Given production and a response whose steps carry no `caption` past the first two, then only those steps are drawn and the page doesn't fail.
9. **ST-02.AC9** Given the finish line, then "Built it? Send a photo" is a `mailto:` to the support address with the plan name in the subject and the page address in the body.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

# ST-02: Sizes and rail heights written on the drawing

| Field | Value |
|---|---|
| Epic | EP-Drawings |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 (proposed) |
| Depends on | ST-01, EP-Plan-Engine CR-16 (checks that carry a limit) |
| Design refs | [decisions.md](decisions.md) DR-D6, DR-D7, DR-D11, DR-D13; EP-Plan-Engine CR-16 (checks with limits); the design canvas Plan board's front figure (max height line); [golden-cases.json](golden-cases.json) DR-GC-01, -02, -04; EP-Model-Viewer ST-09 (the 3D dimension lines, same look); `docs/design/brand/BRAND.md` (dimension lines); EP-Configurator ST-07 (fractions on screen) |

## Intent
To write the build's overall size and its rail heights on the drawing in the site's dimension style, so the user can read off the numbers they need to mark and check against their space, because a drawing without sizes is only a picture.

## Definition of done
This story is complete when the tote wall's front drawing shows its overall size and the five rail-top heights, exactly as the engine texts them, readable at phone and desktop widths without overlapping.

## Verified when
1. The default tote wall's front drawing shows `91 1/2"` under it, `84 1/2"` up its right side, and `15 7/8"` to `79 7/8"` down its left side.
2. A different build (the 3 × 4 fixture) shows its own sizes and heights, none from the old one.
3. At 375 px wide every label is at least 12 px tall, none touches another and none is cut off.

## Requirements
1. **Overall sizes** (DR-D7): for the front view the width under the drawing and the height up its right side (other directions follow the same pattern, depth for a side-on view, when a plan first declares one). Text is the extent's `widthText`, `depthText` or `heightText` exactly as sent, with ` in` added only if the text has no unit (as ST-09 does).
2. **Height marks** (DR-D7): if the view names a summary table and column for `heightMarks`, one mark for each of its rows, drawn on the left of the drawing at that height above the floor. The height is that column's value, the label its text. No marks if the view names none.
3. **Look** (BRAND; DR-D7): orange lines 1.5 px with 45° end ticks; each label in the dimension style (IBM Plex Mono) on a paper-coloured gap in its line; a mark is a short tick with its label beside it, not a line across the drawing. Lines sit a small fixed distance outside the drawing and never touch a part. Orange lines are always solid, never dashed (cut lines are the only dashed red).
4. **Never wrong, never silent.** Labels are the API's texts, not re-formatted. When EP-Configurator ST-07's fraction display exists, the labels use it like every other length on the site. If the figure ever lacks a text it needs, the label is left out rather than guessed.
5. **Readable on a phone** (MV-D10). Labels are at least 12 px tall at every width: positions are worked out in pixels at the width given (ST-01 Requirement 7), so text and lines are never scaled. The drawing leaves enough margin that no label is cut off at 375 or 360 px wide. No two labels overlap, for the default, the smallest and the widest-fixture builds; if a build ever would overlap them, the agent stops and asks (it does not hide a label).
6. **Follows the drawing.** When the parts or extent change, the labels change with them in the same frame; there is never a label for an older build.
7. **Screen readers.** The labels are part of the image's text name, not separately focusable; the name from ST-01 stays, and the rail heights are added to it ("rail tops at 15 7/8", 31 7/8", …").
8. **Limit lines** (the design's "max height" line). For each check in the answer that carries a size limit (EP-Plan-Engine CR-16: an axis and a value): a dashed line across the drawing at that height (axis Y), or a dashed vertical line at that width (X on a front view), labelled with the limit's own `label` and `valueText` (for example "Max height 72\""); its `value` only places the line, and the drawing formats nothing (CR-16's limit is `{ axis, value, valueText, label }`). An axis the view doesn't show is not drawn. The line is `graphite` while the check passes and `cut-red` while it warns or fails, and when red its label adds the word "over" so meaning never rests on colour alone (BRAND). The drawing knows no input keys and holds no rule or clearance: the engine decides, and the line follows its check. The drawing is sized to fit both the build and a limit that lies beyond it, so a too-tall build and its line are both fully visible. An over-limit build still draws: the engine only warns (TW-D32, TW-D33).
9. Not in this story: dimensions of single parts, the 3D dimension lines (ST-09 already built them), metric, guide lines running across the drawing.

## Assumptions
- ST-01 is done. The recorded answers carry `extent` with its texts and the `railHeights` table with cell texts.
- The recorded answers include CR-16's checks, with limits, for the limit cases; EP-Tote-Wall ST-06 (or the fixture) supplies the view declarations with `heightMarks`.

## Acceptance criteria
1. **ST-02.AC1** Given the TW-GC-01 fixture and the front view (DR-GC-01), then the labels are `91 1/2"` (under), `84 1/2"` (right side) and, on the left, `15 7/8"`, `31 7/8"`, `47 7/8"`, `63 7/8"`, `79 7/8"` in that order from bottom to top.
2. **ST-02.AC2** Given the same drawing and then the TW-GC-03 fixture, then every label shows the new build's text and none from the old one.
3. **ST-02.AC3** Given TW-GC-02 (DR-GC-02), then the labels are `24"`, `20 1/2"` and one mark `15 7/8"`.
4. **ST-02.AC4** Given a mark's value of 15.875, then its label sits at 15.875 in above the floor line on the drawing's own scale (within 0.01 in); each mark's height is the table value, not a recalculation.
5. **ST-02.AC5** Given a view with no `heightMarks`, then no marks are drawn; given a mark whose text is missing, then that label is left out and no other label moves.
6. **ST-02.AC6** Given the dimension styles, then lines are orange tokens, 1.5 px, solid, with 45° ticks and a paper-coloured gap behind each label, and labels are at least 12 px at 343 and at 1200 px wide.
7. **ST-02.AC7** Given the default, the smallest (TW-GC-02) and the widest recorded builds at 343 px wide, then no label overlaps another, none leaves the drawing's box, and none touches a part.
8. **ST-02.AC8** Given a change from the TW-GC-01 to the TW-GC-03 fixture (same component, new parts and extent), then every label reads the new build's text and none from the old one.
9. **ST-02.AC9** Given the drawing, then its accessible name includes the overall sizes and the rail heights, and no label is separately focusable.
10. **ST-02.AC10** Given the TW-GC-04 inputs (default build, max height 72, DR-GC-04), then a dashed line sits at 72 in on the front drawing, labelled with the check's words and value, in `cut-red` with the word "over", and the 84 1/2 in build is fully inside the drawing above it; given a passing limit check (TW-GC-01 with max height 96), then the line is `graphite` with no "over".
11. **ST-02.AC11** Given an answer with no check that carries a limit, then no limit line is drawn; given a width limit of 72 on the front view, then a dashed vertical line sits at 72 in from the drawing's left edge.
12. **ST-02.AC12** Browser tests at phone (375 × 812, touch) and desktop (1280 × 800): labels inside the drawing's box and at least 12 px tall, none overlapping, no console errors. PR screenshots at both sizes.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
**Built** (all in `web/src/app/drawing/`, no back-end change):
- `layoutDrawing` takes the answer's `summary` and `checks` (new optional 5th argument) and returns `dimensions`: the overall width (under) and height (right side), one tick per row of the view's `heightMarks` table (left), and one dashed line per check that carries an x or y limit. Each has the label text, pixel position and, where wanted, the paper gap behind it. `PlanDrawing` draws them and gains optional `summary` and `checks` inputs; the `/drawing-test` page passes them.
- Labels are the API's own texts. Overall sizes get ` in` only when the text ends in a digit (as ST-09). A missing text leaves that label out and keeps its line or tick; a mark with no number is skipped.
- The accessible name adds `, rail tops at 15 7/8", 31 7/8", …`. The words come from the view's `heightMarks.column` (lower-cased plus "s"), so no plan word is in the code.
- Limit line: `graphite` and dashed while its check is `ok`; `cut-red`, dashed, with " over" added to its label otherwise. The drawing grows (taller or wider) so a limit beyond the build is fully visible. A limit on z is not drawn.

**Decisions the story left open:**
- Left margin widened 56 → 72 px so a `79 7/8"` label (7 letters × 7.2 px) plus its tick fits at 343 px wide. Right 56, top 16, bottom 40 unchanged.
- The limit label sits on a paper gap at the right end of a height line (top end of a width line, turned), so it covers a few inches of the build there. It is the one label that can overlap parts; the requirement puts limit lines across the drawing and leaves no margin room for its longer words.
- An x limit is placed at that world x (the same frame the height limit uses), not at an offset from the build's left edge. They differ only by the extent's min x, which is 0.005 in below 0 for the default build because of the turned brace.
- Text width for the paper gaps and for the unit tests is 7.2 px a letter (IBM Plex Mono at 12 px).
- Existing ST-01 browser tests changed: AC1 now allows the dimension elements (`g`, `rect`, `text`); AC9's name check is a prefix match since rail heights follow.

**Not done:** nothing. The checked fixtures carry no limit check, so limit lines are proved with a check built in the test (shaped like CR-16's) and, in the browser, a re-routed answer.

**Tests:** `src/app/drawing/drawing-dimensions.spec.ts` (ST02_AC1 to AC11, loading `golden-cases.json` DR-GC-01, -02, -04) and `e2e/drawing.spec.ts` (ST02_AC1, AC6, AC12 at phone and desktop, with screenshots `test-results/shots/<size>-drawing-sizes.png` and `-drawing-limit.png`). AC8 is the component test that swaps TW-GC-01 for TW-GC-03.

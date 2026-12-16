# DF-004: The drawing's sizes and rail heights show plain-text fractions

| Field | Value |
|---|---|
| Status | Open (drafted by the 0.4.0 continuity review, 2026-12-15; filed on Robert's yes) |
| Severity | Minor |
| Found in | EP-Configurator/ST-07 (AC2 names "every rail height") with EP-Drawings/ST-02 (labels on the figure) |
| Found in build | `release/0.4.0` at `4d24204` |
| Fixed in build | pending UAT |
| Found by | Build reviews of #238 and #194 (follow-up cards #237 and #192) |
| Golden case that should have caught it | DR-GC-01 and DR-GC-02 labels; DR-GC-02's span corrected in this PR |
| Card fields | Front end · Sonnet · Size S · Release 0.4.0 · Depends on: none |

Replaces follow-up cards #237 and #192, which close when this card is filed.

## Steps to reproduce
1. Open `/tote-wall` at 375 × 812 and at 1280 × 800.
2. Look at the summary line under the model, then at the front drawing beside it.
3. Run `drawing-layout.spec.ts`: ST01_AC1 checks DR-GC-02's shape counts but skips its lumber span, because the golden case said 24 in and the build really spans 24.0245 in.

## Expected
- Every length written on the drawing (width, height, rail-height marks, limit lines) reads as a fraction the way the summary does (`15⅞"`, not `15 7/8"`), at both sizes, so the drawing and the summary beside it match (EP-Configurator ST-07, AC2).
- The labels still fit: no label overlaps a line or another label, and none is cut off at 360 px wide.
- DR-GC-02's lumber span (now 24.0245 in wide, 20.5 in tall, ±0.01, corrected in this PR) is checked by the drawing test, so a wrong span fails.

## Actual
- The drawing's labels are SVG text and show `15 7/8"`; the summary, dimension lines and tote pop-up show built-up fractions.
- The DR-GC-02 span check is switched off in the test.

## Fix notes
- `web/src/app/drawing/plan-drawing.ts` and `drawing-layout.ts`: SVG text can't hold the HTML built-up fraction, so draw the fraction inside the SVG text (smaller raised numerator, fraction slash, smaller lowered denominator, e.g. with `tspan`s or the superscript and subscript digits ST-07's examples show). Take the parts of the length from the same display step (`web/src/app/length/`) so there is one source of truth, and widen `textWidth` to match so label placement stays right.
- Keep the engine's text as the value: only how it's drawn changes (no new numbers in the front end).
- Tests: `DF004_AC1` every label on DR-GC-01 and DR-GC-02 draws its fraction parts (unit); `DF004_AC2` the figure on `/tote-wall` at phone and desktop has no overlapping or clipped labels and no sideways scroll (browser); `DF004_AC3` turn the DR-GC-02 span check back on in `drawing-layout.spec.ts` against the corrected golden case.
- Screenshots of the figure at both sizes in the PR.

### Built
- `drawing-layout.ts`: each label keeps the API text (`text`, the screen-reader name) and carries `frac`, the pieces of its length from `length/length.ts` `builtUp` (one source of truth). `textWidth` measures a built-up label so the paper gaps and placement still fit. Limit labels split into plain words plus the length.
- `plan-drawing.ts`: the SVG text draws `frac` as tspans (raised numerator, slash, lowered denominator); the space before the fraction stays at font-size 0, so copying still gives `15 7/8"`.
- Left open by the defect: digits are 0.7 and the slash 0.8 of the 12 px label, as the length component does.
- Tests: DF004_AC1 (drawing-layout.spec.ts, two tests), DF004_AC2 (e2e/drawing.spec.ts, 375, 360 and 1280, screenshots in test-results/shots), DF004_AC3 (DR-GC-02 span check on again).

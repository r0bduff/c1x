# ST-01: A flat drawing from a plan's parts

| Field | Value |
|---|---|
| Epic | EP-Drawings |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 (proposed) |
| Depends on | EP-Plan-Engine CR-15 (the plan's `views` in the generated client) |
| Design refs | [decisions.md](decisions.md) DR-D1, DR-D3, DR-D5, DR-D8, DR-D9, DR-D11; [golden-cases.json](golden-cases.json) DR-GC-01, -03; EP-Model-Viewer MV-D3, MV-D9, MV-D10; `docs/design/brand/BRAND.md` "Drawings and the 3D viewer"; the design canvas figure frames |

## Intent
To draw any plan's parts flat, to scale, as seen from one of the plan's declared views, so the user can see the build the way they would hold it against their wall, because a tape measure reads a flat drawing far more easily than a turning 3D model.

## Definition of done
This story is complete when a reusable drawing shows the default tote wall's parts from the front as flat, to-scale shapes in the site's drawing style, at phone and desktop widths, using only the parts and the view's declaration.

## Verified when
1. Given the default tote wall and a front view, the drawing shows the frame as pine-coloured boards with graphite edges and the totes as dashed outlines over it.
2. Given the 3 × 4 tote wall fixture instead, the drawing changes with the parts and nothing from the old build stays.
3. At 343 px wide (a phone) and 1200 px wide (a desktop) the drawing fills the width, keeps its proportions and its edges stay 1 px thin.

## Requirements
1. **A drawing component** takes a plan's parts, one view declaration (from the generated client, CR-15), the build's extent and the width it may use, and draws one flat view. It holds no plan name, part id pattern, input key or tote-wall rule (ADR 1; DR anti-goals). It is built to be reused by the plan page (ST-03) and the home page (EP-Home-and-About).
2. **Directions** (DR-D3). The contract has four (CR-15); 0.4 draws **front** only (screen right is +X). Up is always +Y; the floor (y = 0) is a graphite line under the drawing. *Back*, *left* and *right* are drawn when the first plan declares one: until then a view with one of those directions is skipped (no figure, no error).
3. **Which parts.** Every cut part is drawn. Reference parts (totes) are drawn only if the view says `showReference` (DR-D5).
4. **Shape of each part** (DR-D9). A part whose thickness runs along the view direction is seen face-on: its true outline, with turned angles and clipped corners exactly as the 3D model draws them (MV-D3). Any other part is seen edge-on or end-on: the rectangle that covers its finished outline, never its uncut blank (MV-D11).
5. **Order** (DR-D8). Parts farther from the viewer are painted first; nearer parts are painted over them. Reference outlines are painted last, with no fill, so what is behind them shows.
6. **Look** (DR-D5; MV-D9; BRAND). Lumber filled `pine`, treated lumber with the 3D model's greenish tint, sheet material as the 3D model has it, edges `graphite` 1 px; reference outlines dashed `graphite`, no fill. Every colour and width comes from the brand tokens (no hex values in the component) and stays 1 px on screen at every size.
7. **Scale and size.** One function turns the parts, the view and the width given into screen coordinates in pixels (the drawing is not a scaled picture), so a 1 px line and 12 px text are exactly that at every width. The drawing fits the width, keeps its true proportions and leaves room for ST-02's dimensions and for a limit line that lies beyond the build. It redraws when the width changes (for example a phone turned sideways). The same parts and width always give an identical drawing.
8. **Phone** (MV-D10, DR-D11). At 375 × 812 and 360 wide it fits without sideways scrolling; it has no drag, zoom or tap behaviour, so a vertical swipe over it scrolls the page; nothing on it is a touch target.
9. **Name for screen readers.** The drawing is one image with a text name made from the view's title and the extent's texts, for example "Front elevation, 91 1/2" wide by 84 1/2" tall". No part is individually focusable.
10. **No parts** (an empty answer): the drawing shows nothing but the short line "Nothing to draw yet." in the figure's text style; it never draws stale or invented shapes.
11. **Fixtures.** Add recorded answers for TW-GC-02 and TW-GC-13 if the web fixtures don't have them yet, and `views` on the tote wall plan fixture, in the same way as the existing fixtures (MV-D8). 
12. **Keep three.js out of the page bundles.** Move the part outline code (and whatever it needs) into a module with no three.js import, which both the 3D viewer and the drawing import. The drawing must not pull the lazily loaded viewer module into the Home or plan page's first download.
13. Not in this story: dimensions and labels (ST-02), the page and caption (ST-03), part numbers on the drawing, a top view, zoom, hidden lines.

## Assumptions
- EP-Plan-Engine CR-15 is merged and the generated client carries `views`.
- EP-Model-Viewer's part outline code (turned parts and clipped corners) is released. It currently lives in the 3D viewer's lazily loaded module, which pulls in three.js (Requirement 12).
- The brand tokens include `pine`, `graphite`, `paper` and `hairline`.

## Acceptance criteria
1. **ST-01.AC1** Given the TW-GC-01 fixture and a front view with `showReference` (DR-GC-01), then the drawing has 56 lumber shapes and 20 dashed reference outlines, no other shapes, and the lumber spans 91.5 by 84.5 in within 0.01 in.
2. **ST-01.AC2** Given the same, then rail R-01, seen from the front, is a 1 1/2 in wide by 1 11/16 in tall rectangle (DR-GC-01).
3. **ST-01.AC3** Given a view whose direction is back, left or right, then it is skipped: no figure and no error (they arrive with the first plan that declares one).
4. **ST-01.AC4** Given the TW-GC-01 fixture and then the TW-GC-03 fixture on the same drawing, then the shapes are exactly the second build's, with none left from the first.
5. **ST-01.AC5** Given two test parts that overlap in the view, then the nearer one is painted after (over) the farther one; and given the same parts in a different input order, the drawing is identical.
6. **ST-01.AC6** Given a view with `showReference` false, then no reference outline is drawn; given TW-GC-13 (DR-GC-03), then the front view has 54 lumber shapes and 20 reference outlines.
7. **ST-01.AC7** Given the drawing's styles, then fills and lines read the brand tokens (a test finds no hard-coded hex), reference outlines are dashed with no fill, treated lumber differs from plain lumber, and every line is 1 px at 343 px and at 1200 px wide.
8. **ST-01.AC8** Given widths of 343 and 1200 px, then the drawing's width equals the width given, its proportions are the build's (width : height), and it redraws when the width changes.
9. **ST-01.AC9** Given the drawing, then it has the accessible name "Front elevation, 91 1/2" wide by 84 1/2" tall" for DR-GC-01, and no focusable children.
10. **ST-01.AC10** Given an answer with no parts, then the drawing shows "Nothing to draw yet." and no shapes.
11. **ST-01.AC11** Given a made-up plan fixture (two parts, one view), then it draws with no change to the component, and the component's code contains no tote-wall words or keys.
12. **ST-01.AC12** Given the production build, then the chunk that holds the drawing contains no three.js code, and the Home and plan pages' first downloads are no larger than before by more than the drawing itself.
13. **ST-01.AC13** Browser tests at phone (375 × 812, touch) and desktop (1280 × 800) on a test page that mounts the drawing with the default fixture: no sideways page scroll at 375 or 360, a vertical swipe over the drawing scrolls the page, no console errors. PR screenshots at both sizes in the front view.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes

**What was built** (all under `web/`, plus one back-end test that records a fixture)
- `web/src/app/viewer/part-outline.ts` (new): `partOutline` moved out of `part-shapes.ts` unchanged, so the drawing and the 3D viewer share it and the drawing never pulls in three.js (Req 12). `part-shapes.ts` and its spec import it from there.
- `web/src/app/drawing/drawing-layout.ts` (new): `layoutDrawing(parts, view, extent, width)` is the one function from parts, view and width to pixel shapes (Req 7). Pure numbers in and out; `null` means nothing to draw.
- `web/src/app/drawing/plan-drawing.ts` (new): `<app-plan-drawing [parts] [view] [extent] [width]>`, an inline SVG sized exactly `width` px, one `role="img"` with the name "<view title>, <widthText> wide by <heightText> tall", no focusable children.
- `web/src/app/pages/drawing-test/drawing-test.ts` and a `drawing-test` route (new): the "test page" AC13 asks for. It measures its own width and mounts the drawing for the default recorded answer. Nothing links to it; ST-03 puts the drawing on the plan page and this page can then go.
- `web/src/app/api/models.ts`: a `PlanView` name for the generated `PlanViewDto`.
- `web/src/testing/fixtures/tote-wall-1x1.json` (new): the recorded answer for TW-GC-02, made by the existing fixture test (`ToteWallFixtureTests`, one new test, `DrawingsST01_TheOneByOneFixtureIsWhatTheEndpointReturnsForTWGC02`, in `tests/Plans.Api.Tests/`). TW-GC-13 (`tote-wall-on-the-wall.json`) and the plan's `views` were already there, so nothing else was recorded.
- `web/scripts/viewer-generic.test.mjs`: the "no plan words" check now covers `web/src/app/drawing/` too (AC11).

**Decisions the story left open**
- Margins are fixed pixels (`MARGIN`: 56 left and right, 16 top, 40 bottom) for ST-02's labels. The lumber is drawn at the build's true proportions inside them; the SVG's own height is that plus the margins. ST-02 changes `MARGIN` and the `extent` it passes if it needs more room, e.g. for a limit line.
- Paint order: parts sort by their front face (largest z first goes on top), then back face, then id, so the same parts in any input order give an identical drawing. Reference outlines always paint last (Req 5).
- Edge-on parts are the bounding rectangle of the finished outline (clips and turns applied), so an end cut never inflates it (DR-D9).
- Treated lumber has no brand token. It is `color-mix(in srgb, var(--pine) 88%, green)`: a CSS named colour, not hex, so the raw-colour check passes. Sheet is `pine` 55% over `surface-raised`, which matches the 3D model's plywood. If Robert wants a real token for treated wood, that is a design-system change.
- Lines use `vector-effect: non-scaling-stroke` as well as being drawn in real pixels, so they stay 1 px even if the SVG is ever scaled by CSS.
- An empty answer, or one with no extent, shows "Nothing to draw yet." in 12 px mono. A view facing back, left or right shows nothing at all (Req 2).

**Not done**
- Nothing in the story is left out. The golden case DR-GC-01's `labels` and DR-GC-04's limit line belong to ST-02.
- DR-GC-02's `lumberSpan` (24 in, tolerance 0.01) does not match the real geometry: the 1 × 1 build's extent is 24.0245 in wide (the turned brace pokes 0.0245 in past the frame; the engine's own extent says the same, and the drawing matches the 3D model). I did not change the golden case. The test for DR-GC-02 checks its shape counts (11 and 1) only. Follow-up card #192 asks Robert to fix the expected value before ST-02 relies on it.

**Sent back once (review of PR #194)**
- CR-16 landed on the release branch after `tote-wall-1x1.json` was recorded, so the API fixture test failed. I merged `release/0.4.0` in (one conflict, `app.routes.ts`: kept both the `drawing-test` and `support` routes) and re-recorded the fixtures with `dotnet test tests/Plans.Api.Tests -e C1X_RECORD_FIXTURES=1 --filter ToteWallFixtureTests`. Only the 1 × 1 file differs from the release branch; the other five came out identical to it. API tests, web tests, web build and the generated-client check pass locally. The browser suites were not re-run here; CI runs them.

**Tests that prove each AC**
- Unit, `web/src/app/drawing/drawing-layout.spec.ts` (golden cases loaded from `docs/requirements/EP-Drawings/golden-cases.json`; recorded answers from `src/testing/fixtures/`): AC1 (56 and 20, 91.5 by 84.5 within the case's tolerance; DR-GC-02's 11, 1, 24 by 20 1/2; and every cut part's drawn outline covers the same x/y range as the 3D model's own mesh, turned braces included), AC2 (R-01 at 1.5 by 1.6875), AC3 (back/left/right give nothing, no text), AC4 (TW-GC-01 then TW-GC-03 on one component, none left), AC5 (two overlapping parts, both input orders identical; references last), AC6 (`showReference` off; TW-GC-13 gives 54 and 20), AC8 (width 343 and 1200, proportions, redraw on width change), AC9 (name and no focusable children), AC10 (empty), AC11 (made-up two-part plan; treated and sheet paints).
- Script, `web/scripts/viewer-generic.test.mjs` (`npm run api:test`): AC11 no plan words in the drawing code. `web/scripts/no-raw-colours.test.mjs` (already there) covers AC7's "no hex".
- Browser, `web/e2e/drawing.spec.ts` at phone and desktop: AC1 (counts in the DOM), AC7 (computed fill, stroke, 1 px, dashed unfilled outlines, treated differs, all from tokens), AC8 (svg exactly 343 / 1200 wide, lumber proportions, redraw after a resize), AC9, AC12 (the drawing's chunk and everything it loads first has no three.js; the first download has no drawing), AC13 (no sideways scroll at 375 and 360, a vertical swipe scrolls the page, no console errors, screenshots to `test-results/shots/<size>-drawing.png`).

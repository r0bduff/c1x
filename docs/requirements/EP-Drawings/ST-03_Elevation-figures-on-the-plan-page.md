# ST-03: The elevation figures on the plan page

| Field | Value |
|---|---|
| Epic | EP-Drawings |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 (proposed) |
| Depends on | ST-02, EP-Plan-Page ST-01 (the plan page frame and its place for figures) |
| Design refs | [decisions.md](decisions.md) DR-D4, DR-D10, DR-D11, DR-D12; EP-Plan-Page PP-D9, PP-D10, PP-D12; the design canvas "Plan · tote wall" boards (figure frame, `FIG_nn` tag, caption) |

## Intent
To show a plan's elevation drawing on its page, drawn from the design the user is looking at, so the user can check sizes and rail heights against their space while they adjust the design, because the page's 3D model is for looking and the drawings are for measuring.

## Definition of done
This story is complete when `/tote-wall` shows its front elevation in a figure frame under the model (after Checks on a phone), numbered and captioned as in the design, and they always show the same build as the model.

## Verified when
1. On a desktop, a figure frame sits under the model: "FIG_01 · Front elevation", with its sizes and rail heights.
2. On a phone they sits in one column after the model, settings and Checks, full width, with no sideways scroll.
3. When the design changes (or a shared link with another size is opened), the figures show that design, never an older one.

## Requirements
1. **One figure per declared view**, in the plan's declared order, in the "figures place" the plan page frame reserves (EP-Plan-Page ST-01: below the model on desktop; after Checks on a phone, PP-D12). A plan that declares no views shows no figures and no empty box.
2. **Frame** (design canvas): a rounded sheet (`radius-md`) with a `hairline` border and the drafting grid behind the drawing; a vertical `FIG_nn` tag in `orange-ink` mono at its left; a caption under the drawing, `FIG_nn · <view title>`, in graphite mono 12 px. Numbers run FIG_01, FIG_02… in the order shown on the page (DR-D10); the plan never stores a figure number.
3. **Same answer as the model.** The figures use the page's current configure answer, the one that drives the model and summary: no request of their own, and a figure and the model never show different builds. Changes (typing, sharing links, back and forward) update the figures at once, with no animation.
4. **Invalid design** (PP-D9, DR-D12). While the page shows the last working design dimmed, the figures show the last working drawing dimmed the same way; the first load with an invalid answer shows no figures.
5. **Network failure** keeps the last good figures (PP-ST-03 requirement 6); the plan page shows its own message.
6. **Phone** (MV-D10). One column at 375 × 812 and 360 wide, each figure the full content width with no sideways scroll; vertical swipes over a figure scroll the page; reduced motion is not an issue (no motion).
7. **Desktop.** The figure sits below the model in the left column at 1280 × 800.
8. **Reusable frame.** The figure frame (grid, tag, caption) is a component the Home page can use for its own FIG_01 (EP-Home-and-About), taking the drawing, a number and a caption.
9. **Plan view declarations come from the plan's own answer** (the generated client's `views`). No figure, title or number is written in the page.
10. Not in this story: the Home page's figure and its caption, Checks that point at a figure, detail figures (0.5), print layout, anything that changes the drawing itself (ST-01, ST-02).

## Assumptions
- ST-02 is done; EP-Plan-Page ST-01 has built the page frame and its places; EP-Plan-Page ST-03 (live configure, PP-D9) supplies the current answer and the "last working design" state.
- EP-Tote-Wall ST-06 is merged for UAT; until then the fixture's `views` stand in.
- If EP-Plan-Page ST-03 is not merged yet, the figures follow the page's current answer from whatever the page already holds; nothing here waits on it.

## Acceptance criteria
1. **ST-03.AC1** Given the default fixture (DR-GC-01, DR-GC-04), when `/tote-wall` opens, then one figure shows: `FIG_01 · Front elevation`, with its overall sizes and five rail heights from ST-02.
2. **ST-03.AC2** Given a made-up plan fixture with no views, then no figure and no empty place shows; given a made-up plan with one view, then it shows `FIG_01` and its title with no change to the page code, which contains no tote-wall words or keys.
3. **ST-03.AC3** Given the page switches from the TW-GC-01 fixture to the TW-GC-03 fixture the way EP-Model-Viewer ST-07's browser tests do, then the model, the summary and the figure show the new build in the same frame, with no old label left over.
4. **ST-03.AC4** Given an invalid answer after a good one (TW-GC-10's inputs; TW-GC-04 now builds with a warning), then the figures stay, dimmed like the model; given an invalid first load, then no figure shows.
5. **ST-03.AC5** Given a failed configure call after a good one, then the figures stay as they were.
6. **ST-03.AC6** Given the figure frame, then it has the `hairline` border, the grid, the vertical orange-ink `FIG_nn` tag and a graphite 12 px mono caption, all from brand tokens (no hard-coded hex).
7. **ST-03.AC7** Given the page's requests, then opening it and changing the design make no request that exists only for the figures.
8. **ST-03.AC8** Browser tests at phone (375 × 812, touch) and desktop (1280 × 800): on the phone the order is model, then (once built) settings and Checks, then the figures, one column, no sideways scroll at 375 or 360, a vertical swipe over a figure scrolls the page; on desktop the figures sit under the model; no console errors. PR screenshots at both sizes.
9. **ST-03.AC9** Manual check in UAT on Robert's phone and a desktop: sizes and rail heights match the numbers in the Summary and the rail heights table, and the drawings look like the design's figures.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
**Built.** `FigureFrame` (`web/src/app/drawing/figure-frame.ts`): grid, vertical `FIG_nn` tag, caption, and it measures the room for the drawing (`width()`, read through a template reference). `PlanFigures` (`plan-figures.ts`): one frame and drawing per declared view, in order, numbered by position. The plan page puts `<app-plan-figures class="figures">` in its figures place (left column under the model on desktop; order 4 on a phone) and passes it the plan's `views` and the build it already holds. No new request, no plan words in the code.

**Decisions the story left open.**
- The frame takes a `dimmed` input (half opacity) for AC4's "dimmed like the model". The page never sets it yet: the page has no "last working design" state until EP-Plan-Page ST-03 (live configure) lands, and until then an invalid or failed answer simply shows no model and no figures (the story's first-load case). ST-03's build passes its dim state to `PlanFigures`.
- `/drawing-test` stays: ST-01 and ST-02's browser tests still use it.

**Not done.** AC3 and AC4's "after a good one" cases can't be driven through the page in a browser yet (nothing on the page changes the build); they are proved on `PlanFigures` by changing its inputs. AC9 is Robert's check in UAT.

**Tests.** Unit: `plan-figures.spec.ts` (ST03_AC1, AC2, AC3, AC4, Req8) and `plan.spec.ts` (ST03_AC1/AC7, AC2, AC4, AC5). Browser (`e2e/figures.spec.ts`, phone and desktop): ST03_AC1, AC6, AC8 (phone order, no sideways scroll at 375 and 360, swipe scrolls; desktop under the model; screenshots `test-results/shots/<size>-figures.png`); the fixtures fail on any console error or unrecorded request (AC7).

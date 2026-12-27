# ST-02: The drawn build page and its step player

| Field | Value |
|---|---|
| Epic | EP-Drawn-Plans |
| Type | Story (a second build page beside EP-Builds-and-Guide ST-01 to ST-04) |
| Agent | Front end |
| Size | L |
| Release | 0.7.0 |
| Status | Built first, written after (#564; the last-step save in #569); tracked on the board |
| Depends on | ST-01, EP-Ink-Look ST-01 |
| Design refs | SS-D28, PE-D40; the redesign mockup's tote wall build board |

## Intent
To give a plan whose steps describe their pictures a build page that draws exactly what each step says, with its checklist and cut list, so a builder can follow any size step by step and the next plan needs no website change.

## Definition of done
This story is complete when the tote wall at version 2 opens on the new build page, every step draws its own picture, and progress is kept and saved through the last step.

## Verified when
1. On UAT, the tote wall's build page shows the checklist, the cut list with its boards and the step player, and every step's picture matches its words.
2. Tapping a part's letter lights that part; the list jumps to a step.
3. Finishing the last step and reloading keeps every tick, on this device and in the saved build.

## Requirements
1. **The route** picks this page for a plan version the plans list marks with `picturesFrom`. Every other plan, and a build saved on an older version, keeps today's pages. `/:planId/build/steps` goes to this page for such a plan.
2. **The page** (`pages/build/drawn-build`): checklist, cut list with its boards, step player. It holds no plan's name.
3. **The step player** (`pages/build/step-player`, drawn by `ink/step-poses.ts` and `ink/step-scene.ts`): the step's words, letters and buttons, and a picture that draws every part installed so far, every part a move names and the step's extra pieces, from the step's view and focus, with new parts coming in from where the step says.
4. **Letters.** Tapping a letter lights its part.
5. **Progress.** Ticks and the current step are kept over a reload and saved with the build. The step that screws the build to the wall waits for its box to be ticked (EP-Builds-and-Guide ST-10). Finish opens the end of the page; the site footer waits until the last step is done.
6. **Saving the end.** The page saves the last step's position, never a position past it (the server refuses one past the end).
7. Home's last slide draws its plans with the same code (EP-Ink-Look ST-03).
8. Not in this story: the plan page (ST-03), sheet layouts and tools in the pictures (ST-06).

## Assumptions
- ST-01's pictures are in the configure answer.
- Saved builds keep their version (EP-Paid-Plans CR-13).

## Acceptance criteria
1. **ST-02.AC1** Given the tote wall at version 2 at 4 × 5, then all 18 steps show their words, their picture and their letters at phone and desktop size, and Finish opens the end of the page.
2. **ST-02.AC2** Given a letter tapped, then its part lights; given a step picked in the list, then the player jumps to it.
3. **ST-02.AC3** Given ticks and a step, when the page reloads, then both are kept.
4. **ST-02.AC4** Given the wall step, then Next waits until its box is ticked.
5. **ST-02.AC5** Given the last step finished, then the saved position is the last step's, never one past it, and the server accepts it.
6. **ST-02.AC6** Given a build saved on version 1, then it opens on today's build page.
7. **ST-02.AC7** Given the page's code, then the generic-code check finds no plan id or name in it.

## Questions
(none)

## Implementation notes
Built in #564, before this story was written; the last-step save was fixed in #569 (the page sent one past the last step, so the end stayed on the device only). Checks: `drawn-build.spec.ts` ("PE40 every step has its words…": AC1; "PE40 a letter lights its part…": AC2, AC3; "ST10 the step that screws the build to the wall waits for its tick": AC4; "finishing saves the last step, and never a position past it": AC5), `step-poses.spec.ts`, `board-rows.spec.ts`, `plan-text.spec.ts`, and `viewer-generic.test.mjs` (AC7). Looked at on desktop and phone at 4 × 5, and most steps at 1 × 1, 2 × 3 and 5 × 5.

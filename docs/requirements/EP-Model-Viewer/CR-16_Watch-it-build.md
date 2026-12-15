# CR-16: Watch it build

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-02) |
| Agent | Front end |
| Status | Draft, not filed. Proposed release 0.5.0 (release plan item 22). |
| Depends on | EP-Plan-Engine/CR-21 (steps in phases with words); EP-Tote-Wall/CR-09 (the tote wall's 15 steps), for its recorded response |
| Design refs | Revised design, Home and Plan pages, "Watch it build" (`revised-site/project/Home.dc.html` and `Plan.dc.html`, `watch()` and `stepWatch()`; behaviour pinned by `revised-site/planwatch.js`); MV-D9, MV-D10, MV-D13; design system, Model viewer |

## Intent
To let a visitor press "Watch it build" and see their build put together one step at a time, cut parts waiting on the floor and each step lifting its parts into place with a caption, so they see how simple it is before they start, because Robert approved this from the revised Home page and wants the real site to do it.

## What changes
- **ST-02** drew the build and played one load animation (each part grows, drops or slides in, by its display hint). The viewer can now also **play the build by its steps**, on request, and then return to the normal spinning model.

## Definition of done
This change is complete when the Home hero and the tote wall planning page each have a "Watch it build" button that plays the current build step by step with a caption, can be skipped at any moment, puts everything back where it was when it ends, and respects reduced motion, on phones and desktop.

## Verified when
1. On UAT, at phone and desktop size, pressing "Watch it build" on the Home hero plays the default tote wall's 15 steps with a caption for each, then shows the finished model spinning again.
2. Pressing "Skip to the end" mid-play shows the finished model at once, with the planning page's dimension lines back where they were.
3. With reduced motion on, the button shows the finished model and the reduced-motion line instead of playing.

## Requirements
1. **Where.** A "Watch it build" button under the model on the Home hero and on the tote wall planning page, in the design's place and style (pill button, design tokens). While playing it reads "Skip to the end". It shows only when the 3D model is drawn (no button in the empty state, MV-D5).
2. **Before the first step.** Every part that a later step installs moves off its place to a pile on the floor in front of the build (cut parts stacked flat, the way boards wait on a shop floor); reference parts (totes) wait beside it. Dimension lines and other extras hide while playing.
3. **Each step.** The caption reads "Step {n} of {N}: {title}". The step's added parts move from the pile into place using their display hint (`grow`, `drop`, `slide-in`) and glow in the highlight colour for the step; earlier parts stay as they are; worked-on parts glow where they are without moving. A step that adds and works on nothing shows its caption only.
4. **Timing.** Each step lasts 0.9 s plus 0.04 s per added part, capped at 2.1 s; a step that only works on parts lasts 1.1 s; a step with neither, 0.7 s (the design's timings). The model keeps its slow spin while playing.
5. **The end.** After the last step the caption clears, extras come back, and the model returns to its normal state with the user's rotation kept.
6. **Skip and interrupt.** "Skip to the end" ends play at once with everything in place. On Home the showcase stops cycling builds while playing (ST-08) and picks up again after. On the planning page, changing the size mid-play ends play and shows the new size as today (ST-07, MV-D13). Leaving the page ends play.
7. **Reduced motion.** With reduced motion set, the button shows the finished model and the line "Reduced motion is on, so this shows the finished build. Every step is in the build guide." No movement plays.
8. **Generic.** Playback uses only the configure response's steps and parts (step numbers, phases, titles, added and worked-on parts, display hints). Nothing names a plan or a part id, so a new plan plays with no front-end change (foundational decision 1).
9. **Phones first** (MV-D10). The button is a full-size tap target under the model on phones; the caption fits one or two lines at 375 px wide without covering the model's top half.
10. **Tests.** Unit tests for the step timeline (order, durations, pile and placement per step) from the recorded default tote wall response, and Playwright browser tests at 375 × 812 with touch and at 1280 × 800: play shows step 1's caption; skip ends play with every part in place and dimension lines restored; reduced motion shows the line and no caption.
11. **Recorded response.** Re-record `web/src/testing/fixtures/tote-wall-default.json` (MV-D8) once EP-Tote-Wall CR-09 is merged, so tests use the real 15 steps.
12. **Only the animation on the planning page.** The step-by-step steps list and Steps view live only on the build guide (Robert, 2026-12-15: build steps don't belong on the planning page). Watch it build is the animation alone, with its one-line caption; the planning page shows no list of steps or step text beyond that caption.
13. Not in this story: the step player with Back and Next (release 0.6 build guide), the exploded view, camera moves per step, sound, and showing step text for paid plans (0.7).

## Assumptions
- EP-Plan-Engine CR-21 and EP-Tote-Wall CR-09 are merged into the release branch before this is built.
- The new Home hero from EP-Home-and-About may land before or after this; the button goes on whichever Home hero is live when this is built, and the Home story keeps it.

## Acceptance criteria
1. **CR-16.AC1** Given the default tote wall on the Home hero, when "Watch it build" is pressed, then the caption reads "Step 1 of 15: Check your tote" and the button reads "Skip to the end".
2. **CR-16.AC2** Given play has reached "Fit the first pair of rails", then exactly two rails have moved into place and the other rails are still in the pile.
3. **CR-16.AC3** Given play is running, when "Skip to the end" is pressed, then every part is in place, the caption is gone and, on the planning page, the dimension lines show again.
4. **CR-16.AC4** Given play runs to the end, then the model looks as it did before play (same parts, same places, user's rotation kept).
5. **CR-16.AC5** Given play is running on the Home hero, then the showcase doesn't change builds until play ends, and given play has ended, the showcase cycles again.
6. **CR-16.AC6** Given play is running on the planning page, when the size changes, then play ends and the new size draws as today.
7. **CR-16.AC7** Given reduced motion, when "Watch it build" is pressed, then no part moves and the reduced-motion line shows.
8. **CR-16.AC8** Given a recorded response for a test plan other than the tote wall, then playback runs its steps with no plan-specific code.
9. **CR-16.AC9** Given the phone size (375 × 812, touch) and the desktop size (1280 × 800), then AC1, AC3 and AC7 pass in the browser tests.

## Questions
- Watch it build on the planning page: kept, because you liked it in your Dec 14 review and the design keeps it there; only the steps list moved to the build guide. Say if you want it on Home only.
- The reduced-motion line: the design says "…shows the finished wall. Every step is under Build steps." Proposed "build" and "build guide" so it fits every plan; keep the design's words if you prefer.

## Implementation notes
(filled in by the build agent)

# CR-16: Watch it build

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-02) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Depends on | EP-Plan-Engine/CR-21 (steps in phases with words); EP-Tote-Wall/CR-09 (the tote wall's 15 steps), for its recorded response. Builds on EP-Home-and-About/ST-04 (the Home opener with its resize handle, built in 0.4.0) |
| Design refs | Revised design, Home and Plan pages, "Watch it build" (`revised-site/project/Home.dc.html` and `Plan.dc.html`, `watch()` and `stepWatch()`; behaviour pinned by `revised-site/planwatch.js`); MV-D9, MV-D10, MV-D13; design system, Model viewer |

## Intent
To let a visitor press "Watch it build" and see their build put together one step at a time, cut parts waiting on the floor and each step lifting its parts into place with a caption, so they see how simple it is before they start, because Robert approved this from the revised Home page and wants the real site to do it.

## What changes
- **ST-02** drew the build and played one load animation (each part grows, drops or slides in, by its display hint). The viewer can now also **play the build by its steps**, on request, and then return to the normal model.
- Reworked in the 0.5.0 card review to fit what 0.4.0 built: the Home opener (EP-Home-and-About ST-04) replaced the cycling showcase with one wall the visitor resizes with a handle, so play now pauses the sway and hides the handle instead of pausing a showcase.

## Already built, kept as is
The per-part motion in `web/src/app/viewer/model-stage.ts` (grow and drop on load, the morph between sizes from ST-07, the pull-out slide from ST-10), the reduced-motion check in `parts-scene.ts`, the framing (ST-06) and the Home opener's sway, handle and drag-to-turn (ST-04). Playback drives that same per-part motion with a step timeline; it doesn't add a second animation system or a second scene.

## Definition of done
This change is complete when the Home opener and the plan page each have a "Watch it build" button that plays the build on screen step by step with a caption, can be skipped at any moment, puts everything back where it was when it ends, and respects reduced motion, on phones and desktop.

## Verified when
1. On UAT, at phone and desktop size, pressing "Watch it build" on the Home opener plays the default tote wall's 15 steps with a caption for each, then shows the finished model swaying again with its handle back.
2. Pressing "Skip to the end" mid-play shows the finished model at once, with the plan page's dimension lines back where they were.
3. With reduced motion on, the button shows the finished model and the reduced-motion line instead of playing.

## Requirements
1. **Where.** A "Watch it build" button under the model on the Home opener and on the plan page (every live plan, since the page is generic), in the design's place and style (pill button, design tokens). While playing it reads "Skip to the end". It shows only when the 3D model is drawn (no button in the empty state, MV-D5, or in the flat-drawing fallback when 3D can't run).
2. **Before the first step.** Every part that a later step installs moves off its place to a pile on the floor in front of the build (cut parts stacked flat, the way boards wait on a shop floor); reference parts (totes) wait beside it. The camera frames the build and the pile together, so the pile stays in view at the widest build. Dimension lines, the limit box (EP-Plan-Page ST-08), the Home resize handle and its hint line hide while playing; a pulled-out tote (ST-10) slides back first, and taps on the model do nothing until play ends.
3. **Each step.** The caption reads "Step {n} of {N}: {title}". The step's added parts move from the pile into place using their display hint (`grow`, `drop`, `slide-in`) and glow in the highlight colour for the step; earlier parts stay as they are; worked-on parts glow where they are without moving. A step that adds and works on nothing shows its caption only.
4. **Timing.** Each step lasts 0.9 s plus 0.04 s per added part, capped at 2.1 s; a step that only works on parts lasts 1.1 s; a step with neither, 0.7 s (the design's timings). On the plan page the model keeps its slow spin while playing; on Home the opener's sway pauses (ST-04 Req 4), and a sideways drag still turns the model.
5. **The end.** After the last step the caption clears, extras and the Home handle come back, the Home sway resumes, and the model returns to its normal state with the user's rotation kept.
6. **Skip and interrupt.** "Skip to the end" ends play at once with everything in place. Home plays whatever width the visitor has dragged to; its handle is hidden while playing, so the width can't change mid-play there. On the plan page, changing a setting mid-play ends play and shows the new size as today (ST-07, MV-D13). Leaving the page, or the canvas going off screen (ST-04 Req 12), ends play.
7. **Reduced motion.** With reduced motion set, the button shows the finished model and the line "Reduced motion is on, so this shows the finished build." No movement plays. (The design's second sentence points to the build steps; EP-Builds-and-Guide ST-02 (0.5.0) adds it once the build page is live, so the page never points to something that isn't there.)
8. **Generic.** Playback uses only the configure response's steps and parts (step numbers, phases, titles, added and worked-on parts, display hints). Nothing names a plan or a part id, so a new plan plays with no front-end change (foundational decision 1).
9. **Phones first** (MV-D10). The button is a full-size tap target under the model on phones; the caption fits one or two lines at 375 px wide without covering the model's top half.
10. **Tests.** Unit tests for the step timeline (order, durations, pile and placement per step) from the recorded default tote wall response, and Playwright browser tests at 375 × 812 with touch and at 1280 × 800: play shows step 1's caption; skip ends play with every part in place and dimension lines restored; reduced motion shows the line and no caption.
11. **Recorded response.** Re-record `web/src/testing/fixtures/tote-wall-default.json` (MV-D8) once EP-Tote-Wall CR-09 is merged, so tests use the real 15 steps.
12. **Only the animation on the plan page.** The step-by-step steps list and Steps view live only on the build guide (Robert, 2026-12-15: build steps don't belong on the planning page). Watch it build is the animation alone, with its one-line caption; the plan page shows no list of steps or step text beyond that caption.
13. Not in this story: the step player with Back and Next (release 0.6 build guide), the exploded view, camera moves per step, sound, and showing step text for paid plans (0.7).

## Assumptions
- EP-Plan-Engine CR-21 and EP-Tote-Wall CR-09 are merged into the release branch before this is built.
- The Home opener from EP-Home-and-About ST-04 is built on the release branch (it names this change as the one that adds the button).

## Acceptance criteria
1. **CR-16.AC1** Given the default tote wall on the Home opener, when "Watch it build" is pressed, then the caption reads "Step 1 of 15: Check your tote", the button reads "Skip to the end" and the resize handle is hidden.
2. **CR-16.AC2** Given play has reached "Fit the first pair of rails", then exactly two rails have moved into place and the other rails are still in the pile.
3. **CR-16.AC3** Given play is running, when "Skip to the end" is pressed, then every part is in place, the caption is gone, on Home the handle is back, and on the plan page the dimension lines show again.
4. **CR-16.AC4** Given play runs to the end, then the model looks as it did before play (same parts, same places, user's rotation kept).
5. **CR-16.AC5** Given the Home opener dragged to 6 bays, when "Watch it build" is pressed, then the 6-bay build plays (its own step count in the caption), the sway is paused while playing and resumes after.
6. **CR-16.AC6** Given play is running on the plan page, when a setting changes, then play ends and the new size draws as today; and given a tote pulled out before play, then it is back in place when the first step shows.
7. **CR-16.AC7** Given reduced motion, when "Watch it build" is pressed, then no part moves and the line "Reduced motion is on, so this shows the finished build." shows.
8. **CR-16.AC8** Given a recorded response for a test plan other than the tote wall, then playback runs its steps with no plan-specific code.
9. **CR-16.AC9** Given the phone size (375 × 812, touch) and the desktop size (1280 × 800), then AC1, AC3 and AC7 pass in the browser tests.

## Questions
- Watch it build on the planning page: kept, because you liked it in your Dec 14 review and the design keeps it there; only the steps list moved to the build guide. Say if you want it on Home only.
- The reduced-motion line: the design says "…shows the finished wall. Every step is under Build steps." Proposed for 0.5: "Reduced motion is on, so this shows the finished build.", with the pointer to the steps added in 0.6 when the build guide exists. Keep the design's words if you prefer.

## Implementation notes
(filled in by the build agent)

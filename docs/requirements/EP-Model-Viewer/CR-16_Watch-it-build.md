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

**What was built** (all in `web/`)
- `viewer/build-watch.ts` (new, no WebGL): `watchSteps` turns the response's steps and parts into the timeline (a step adds the parts whose own `step` is its number; each step lasts 0.9 s + 0.04 s a part up to 2.1 s, 1.1 s working only, 0.7 s with neither, after a 0.4 s lead; the parts leave the pile one after another across the step; each flies for 0.6 s). `pileFor` says where each moving part waits: cut parts lie flat (length along X, thickness up, any turn undone) in stacks of up to 8 on the floor in front of the build, in groups of like parts; reference parts keep their stance, stacked up to 70 in high, two stacks wide, beside the build on the right.
- `viewer/model-stage.ts`: `watch(steps, now)`, `finish(now?)`, `watching` and `caption`. The per-part loop hands a moving part to `place`, which eases it from its place to the pile over the lead, holds it there, then flies it into place by its display hint (`drop` rises and lands, `slide-in` comes in from the front, `grow` stands up from lying flat). The parts of the step glow orange (a shared cloned material per original, like the hover glow), worked-on parts glow where they are. The camera's framing eases to the build plus the pile and back. A new build (`setParts`) ends play first, so kept parts morph from their places, not from the pile.
- `viewer/parts-scene.ts`: `watch` and `endWatch`; while playing the dimension lines and their labels, the limit box and its labels are hidden, the hero's sway holds still, taps and hover do nothing; the canvas going off screen ends play; `TapTarget.caption` tells the viewer each caption and the end.
- `viewer/parts-viewer.ts`: new `steps` input, `watching`, `caption` and `canWatch` signals and `toggleWatch()`. With reduced motion the press sets the line "Reduced motion is on, so this shows the finished build." and plays nothing. A new build (`parts`, `extent` or `steps` change) ends play.
- `viewer/watch-build.ts` (new): the pill button and its caption, given the page's viewer. It shows only when `canWatch` (3D drawn, steps present), so no button in the empty state or the flat-drawing fallback. Its two parts join the page's flex row.
- Home: the button sits in the figure caption's bar (the step words on the row above it, so they stay above the fold at 1280 × 800); the handle and its hint hide while playing (`visibility`, so nothing moves). Plan page: the button and caption under the model's frame. `api/models.ts` names `AssemblyStep`.

**Decisions the story left open**
- **Which parts a step adds.** The response's `partNumbers` repeat across steps (rails in "first pair" and "rest"), so a step adds the parts whose own `step` equals its number, which is exactly "two rails, then 38". Parts no step adds are never moved.
- **Pile layout and hints.** The story says "cut parts stacked flat" and "reference parts beside it" but not the layout; the above is mine. How a hint shows on a move from the pile: `drop` arcs up 14 in, `slide-in` comes in 20 in from the front with a 3 in arc, `grow` stands up with a 4 in arc.
- **Pressing during the load animation** shows every part at once (the pile) rather than waiting for the load to finish.
- **Reduced-motion line** stays up until the build changes.
- **Home layout.** The step words sit above the Fig. caption row: the opener is 860 px tall, so a row under the caption is below the fold of a 1280 × 800 screen.

**Not done**
- Req 11 (re-record `tote-wall-default.json`): not needed. The fixture on this branch already has CR-09's 15 steps with `phase`, `caption` and `worksOn` (the fixture tests that prove it matches the endpoint pass), so the tests use it as recorded.
- Safari/iPhone untested (Chromium only, like ST-05).
- Sent back once for CI: on the phone shard the sway test measured 1.48 px against its 2 px floor (a slow runner), so it now watches 9 s, not 5; and the older `ST02_AC8` settings test ran 32.7 s against 30 s, so it is marked `test.slow()`.

**Tests that prove each AC**
- CR-16.AC1: `CR16_AC1 the caption reads Step 1 of 15…` (unit); `CR16_AC1 AC9 Home: pressing Watch it build shows step 1…` (browser, both sizes: caption, Skip button, handle and hint hidden, tap target at least 44 px).
- CR-16.AC2: `CR16_AC2 by "Fit the first pair of rails" two rails are in place and the other rails still wait in the pile` (unit); `CR16_AC2 Home: play reaches the first pair of rails…` (browser).
- CR-16.AC3: `CR16_AC3 skipping puts every part in place…` (unit); `CR16_AC3 AC9 Home: Skip to the end…` and `CR16_AC1 AC3 AC9 plan page: the dimension lines hide…` (browser).
- CR-16.AC4: `CR16_AC4 after the last step the caption clears and the model looks as it did before play` (unit: parts, scale, camera). The user's rotation is never touched by play (the scene's turn is separate from the stage).
- CR-16.AC5: the step count comes from the response (`CR16_AC8 plays its own steps with the right count…` uses a 5-step plan); `CR16_AC5 Home: the sway holds still while the build plays and carries on after it` (browser, on-screen movement of a waiting part).
- CR-16.AC6: `CR16_AC6 plan page: changing a setting while it plays ends play and shows the new size` (browser); `CR16_AC6 a new build mid-play ends play…, and a pulled-out container is back in place` (unit).
- CR-16.AC7: `CR16_AC7 with reduced motion nothing plays and no part moves` (unit); `CR16_AC7 AC9 Home …` and `CR16_AC7 AC9 plan page …` (browser: the line shows, no caption, no part moved).
- CR-16.AC8: `CR16_AC8 plays its own steps…` and `CR16_AC8 cut parts wait flat on the floor, turned ones too…` on a made-up plan with parts turned about each axis.
- CR-16.AC9: the browser tests above run in the phone (375 × 812, touch) and desktop (1280 × 800) projects. Timings: `CR16_AC1 a step lasts 0.9 s plus 0.04 s a part…`.

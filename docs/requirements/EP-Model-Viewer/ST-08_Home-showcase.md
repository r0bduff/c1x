# ST-08: The home page model changes builds as it spins

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-03, ST-07, EP-Plan-Engine CR-10, EP-Tote-Wall ST-05 |
| Design refs | [decisions.md](decisions.md) MV-D12; `docs/design/SPEC.md` "Home" |

## Intent
To have the home page model slowly change between a plan's showcase builds while it spins, so a visitor sees that the rack adapts to their space before clicking anything, because "configurable" is the product's promise and a still model doesn't show it.

## Definition of done
This story is complete when the home hero cycles the live plan's showcase builds every 6 seconds while spinning, on phone and desktop, using only what the API returns.

## Verified when
1. On `/`, the tote wall spins and changes to the next build about every 6 s, smoothly, staying centred.
2. A small caption under the model names the build and its size line (e.g. "Five wide · 114 in wide · 25 totes").
3. With reduced motion, the hero shows the first build and stays still.

## Requirements
1. Read the plan's `showcase` (CR-10). Draw the first preset (the default) as ST-03 does today; once drawn, configure the others once each and keep the results.
2. Every 6 s, hand the viewer the next result (ST-07 morph and re-centre); loop. Spin continues throughout at its current slow speed.
3. Caption below the model: the preset name, then the result's headline summary values using their API text, e.g. "Five wide · 114 in wide · 25 totes". No plan field names in page code.
4. A preset that fails to configure or comes back invalid is skipped. With 0 or 1 usable presets, show the default build without cycling (as ST-03).
5. Pause the cycle (and spin) when the tab is hidden or the hero is off-screen; resume where it left off.
6. **Phones:** same cycle and caption below 900px; caption fits 360px on one or two lines; the hero still doesn't catch touch (page scrolls through it).
7. Reduced motion: first build only, no spin, no cycle (as ST-02).
8. Not in this story: dimension lines or tote taps on the home page (`/tote-wall` only, MV-D14).

## Assumptions
- ST-03 and ST-07 are done; the API returns the tote wall's four presets (EP-Tote-Wall ST-05).

## Acceptance criteria
1. **ST-08.AC1** Given a mocked plan with 3 presets, when 6 s pass (fake timers), then the viewer receives preset 2's parts; after 12 s, preset 3's; after 18 s, preset 1's again.
2. **ST-08.AC2** Given a preset whose configure call fails, then it is skipped and the cycle continues without a console error.
3. **ST-08.AC3** Given the page hidden, then no configure call or viewer update happens until it is visible again.
4. **ST-08.AC4** Given reduced motion, then only the first preset is drawn and no timer runs.
5. **ST-08.AC5** Browser tests (ST-05) with recorded responses for the four tote wall presets: the caption changes with each build; phone project: caption fits 375 px, a vertical swipe over the hero scrolls; both: no console errors. PR screenshots of two builds at both sizes.
6. **ST-08.AC6** Manual check in UAT on Robert's phone and a desktop: the home page cycles the four tote wall builds smoothly and centred.

## Questions
(none)

## Implementation notes
**Built:** the home hero now cycles the live plan's showcase builds every 6 s while the viewer keeps spinning. `pages/home/home.ts` draws the default build as ST-03 does; once it is drawn and someone can see the page, it reads the plan (`GET /api/v1/plans/{id}`), takes the first preset as the default build already on screen, and configures each other preset once (kept). A timer then hands the viewer the next build (ST-07 does the morph and re-centre). The caption under the model (`.build-caption`, in the switcher block) is the preset name, then the headline summary values as `"{text} {label}"` in the API's own text (e.g. `Default · 91 1/2" wide · 20 totes`); no plan field names in page code.

**Decisions the story left open:**
- Caption text uses each headline value's API `text` plus its `label` in lower case (`91 1/2" wide`), since the API gives the unit in the text and the noun in the label. The story's "114 in wide" is an example, not the API's wording.
- The caption has a small backing pill (like the floor-line label) because the rack runs behind it on desktop; it is not a live region (it changes every 6 s).
- "Hidden or off-screen" is a hidden tab (`visibilitychange`) or the hero stage out of view (IntersectionObserver). While paused, nothing is fetched and the build stays where it is; resuming carries on from it. The viewer already stopped drawing and spinning in both cases.
- Reduced motion still reads the plan (to name the first build for the caption) but configures no other preset and starts no timer.
- A coming plan being picked in the switcher pauses the cycle and hides the caption; coming back to the live plan carries on from the build it was on.
- AC3 is read as the showcase calls: the default build is still asked for in a hidden tab, as ST-03 does (requirement 1), so the page isn't empty when it's first seen.
- Recorded responses: `tote-wall-3x4.json` (TW-GC-03), `tote-wall-on-the-wall.json` (TW-GC-13) and `tote-wall-plan.json` (the plan's own description, with its four showcase presets) were added to `ToteWallFixtureTests`, which records and checks them against the real endpoint like the two existing ones. `tote-wall-5x5.json` (TW-GC-17) is the "Five wide" build.
- Browser-test server (`e2e/fixtures.ts`) now answers a tote wall configure call by its posted inputs (no inputs = default, else the matching preset).

**Not done / notes:** AC6 is Robert's manual check in UAT. In a full local run of the whole browser suite (all workers at once, software WebGL) a few older timing tests (`CR12_AC7` 3 s, ST-07 and ST-06 tests) failed under load; every one passes when run in smaller groups, and the new tests pass in both runs. CR-14 already covers those.

**Tests:**
- ST-08.AC1: `home.spec.ts` `ST08_AC1 every 6 s the viewer gets the next preset's parts…` (fake timers; 6, 12, 18 s).
- ST-08.AC2: `ST08_AC2 a preset that fails is skipped…` (no console error); also `ST08_Req4` invalid / no usable preset / no showcase / failed plan call.
- ST-08.AC3: `ST08_AC3 a hidden page` (nothing asked until visible; holds the build while hidden) and `ST08_Req5` (hero out of view pauses and resumes).
- ST-08.AC4: `ST08_AC4 reduced motion…` (unit, no 6 s timer, no other configure call) and `e2e/home-showcase.spec.ts` `ST08_AC4 reduced motion…`.
- ST-08.AC5: `e2e/home-showcase.spec.ts` `ST08_AC5 the caption changes with each build…` (four builds in order, caption inside the screen on one or two lines at 375 px, and at 360 px, no sideways scroll, no console errors) and `ST08_AC5 phone: a vertical swipe over the hero scrolls the page`; screenshots of two builds at both sizes from `screenshot home showcase` (`test-results/shots/`).
- ST-08.AC6: manual, by Robert in UAT.

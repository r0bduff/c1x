# ST-03: The model and sizes follow your changes

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-02 (the values it sends) |
| Design refs | EP-Model-Viewer MV-D13 (model changes in place), ST-07, ST-09; EP-Plan-Engine ST-08 (configure answer: notices, validation, outcome); decisions PP-D3, PP-D9 |

## Intent
To re-run the engine whenever a setting changes and update the model, dimension lines and summary, so the user sees the effect of each choice at once, because a plan page that only shows the first build is a picture, not a tool.

## Definition of done
This story is complete when changing any setting updates the model and summary to the engine's new answer, shows the engine's notices beside the input they are about, and never leaves the model blank or showing an older answer than the settings.

## Verified when
1. Pressing + on Bays changes the model and the summary after a moment, and the model moves smoothly into the new shape.
2. Typing a gap of `1.6` shows `1 1/2` and a note beside the box saying it was snapped (TW-GC-07).
3. Setting a max height lower than the build still shows the new model, with a red limit box around it and a red failed check; only a design the engine can't build (TW-GC-10, a custom tote whose lip isn't below its height) keeps the old model, dimmed, with the engine's error.

## Requirements
1. **Live configure:** a change to any setting calls the configure endpoint with the current values (ST-02). Rapid changes wait about 300 ms for the last one (typing is sent when the box is left); a newer answer always wins over an older one that arrives late, and an older call in flight is cancelled. Build it with RxJS `debounceTime` and `switchMap`, no hand-written sequencing.
2. **Update in place:** a good answer updates the model through the viewer's change-in-place behaviour (EP-Model-Viewer ST-07), the dimension lines (ST-09) and the summary pill. A small "Updating" cue shows while a call is out; the model is never emptied.
3. **Values the engine used:** after each answer, every control shows the value the engine used (the answer's `inputs`), so a snapped or limited value appears in its box.
4. **Notices:** each notice from the answer shows beside the input it names, in plain words from the engine, until the person changes that input again. Nothing is changed silently.
5. **Invalid answers (PP-D9):** only when the outcome is `invalid` (the engine can't build it). A build over the person's max height or width is still outcome `ok`: the new model shows normally, and its failed check (ST-05) and the limit box (ST-08) say so. When the outcome is `invalid`, the model and summary keep the last good answer, dimmed, with a short line "Showing your last working design"; errors appear per ST-05. The first load with an invalid answer shows the empty state.
6. **Network failure:** if a call fails, the last good model stays, a message says the update didn't go through with a "Try again" button, and the settings keep the person's values.
7. **Length display:** summary texts and dimension labels show the API's text; when EP-Configurator ST-07's display step exists they use it.
8. **Phones:** a change is visible without scrolling away from the control only if the model is on screen; no sticky model in 0.4.0. The "Updating" cue doesn't move the layout. Reduced motion: the model jumps instead of animating.
9. Not in this story: the address (ST-04), Checks rows (ST-05).

## Assumptions
- ST-02 is built. EP-Model-Viewer ST-07 (morph and re-centre) works with a changed part list.
- The configure endpoint answers within the performance the engine has today; no caching on the page beyond "latest wins".

## Acceptance criteria
1. **ST-03.AC1** Given five changes within 300 ms, then one configure call goes out with the last values (fake timers).
2. **ST-03.AC2** Given two calls where the first answers after the second, then the page shows the second's answer.
3. **ST-03.AC3** Given the TW-GC-07 inputs (gap `1.6`), then the answer's notice shows beside Gap and Gap shows `1 1/2`.
4. **ST-03.AC4** Given the TW-GC-10 inputs (outcome `invalid`), then the model and summary keep the previous answer, dimmed, with "Showing your last working design", and the engine's error shows beside its input. Given the TW-GC-04 inputs (max height 72 on the default build, outcome `ok` with parts), then the new model shows undimmed.
5. **ST-03.AC5** Given a failing call, then the last good model stays, a retry button shows, and pressing it re-sends the current values.
6. **ST-03.AC6** Given a good change, then the viewer receives the new part list without being recreated (the same viewer instance), and the camera keeps the person's rotation.
7. **ST-03.AC7** Browser tests with recorded answers at phone and desktop: change Bays and see the summary change; the model never disappears between answers; no console errors. PR screenshots of the dimmed state at both sizes.
8. **ST-03.AC8** Manual check in UAT: on Robert's phone, changing Rows redraws the model within 3 s and never blanks it.

## Questions
(none — build agents add questions here and stop)

## Implementation notes

**Built**
- `web/src/app/pages/plan/plan.ts`: each change from the settings goes into one RxJS stream: `debounceTime(300)` then `switchMap` to the configure call, with `takeUntil` on the next change so an older call is dropped the moment a newer change arrives (not only once the newer call starts). A new plan id starts the stream afresh. The page keeps the engine's latest answer (`answer`) and the last answer with a model (`result`): the model, figures and summary show `result`; the controls, notices and errors follow `answer`.
- `plan.html` / `plan.css`: the "Updating" cue is always in the frame's corner (absolutely placed, empty when idle), so it never moves the layout. An invalid answer dims the model frame and summary and adds "Showing your last working design"; a failed call shows "That update didn't go through." and **Try again**, which re-sends the current values.
- `web/src/app/settings/plan-settings.*`: a new `errors` input shows the engine's errors under the input they name (error ink), and keeps a collapsed group open while one of its inputs has an error. The page now binds `[values]` / `(valuesChange)` instead of `[(values)]`, so it can tell a person's change from an answer coming back.
- Recorded answers (the endpoint's own, by `ToteWallFixtureTests.PlanPageST03_…`): `tote-wall-gap-snapped.json` (TW-GC-07), `tote-wall-lip-invalid.json` (TW-GC-10), `tote-wall-over-height.json` (TW-GC-04). This adds one test case to `tests/Plans.Api.Tests/` (the recording mechanism lives there); no back-end code changed.
- `web/e2e/fixtures.ts`: a configure call is answered with the recording whose sent values match (the values the engine used, with any value it changed put back as sent); values with no recording get the default build with the sent values as the ones used (marked `shortcut:`), so the ST-02 settings tests can step and type.

**Decisions the story left open**
- **AC3's "Gap shows `1 1/2`"** (Robert, 2026-12-15, on #141: fix it in review, engine-side, no second formatter in the browser, address links keep working). Fixed in review: the answer gains `inputText`, the inch inputs as the engine's one length formatter writes them without the inch mark (`"gap": "1 1/2"`; `NormalizedInputs.ToInchText`). Each box shows that text while it still holds the value the engine used; `inputs` stays the canonical decimal, so CR-18 Req 4, ST-04 Req 6 and ST-08's `inputs` are unchanged, the address (ST-04) carries decimals, and + / − step from the number with no fraction reader in the browser. Echoing fractions in `inputs` itself (option 2 as first written) was not done: the steppers would have needed that second reader (CR-18 Req 5). `inputText` is a new field in the configure answer, an addition to ST-08's response for Robert to record.
- Errors that name no input (none in the tote wall today) show under the dimmed model, since they have no box to sit under.
- The figures dim with the model and summary while the latest answer has no model, since their sizes are the old build's too. An `ok` answer with no parts counts as no model (MV-D5), like `invalid`.
- Moving to another plan's page clears the "Updating" cue and any "Try again" message from the last plan.
- The tote facts under the tote select follow the latest answer, so they match the tote chosen in the box.

**Not done, and why**
- AC8 is Robert's manual check on his phone in UAT.
- "Camera keeps the person's rotation" (AC6) is the viewer's own change-in-place behaviour (EP-Model-Viewer ST-07, its tests); this story proves the page hands new parts to the same viewer instance.
- Checks rows (ST-05), the address (ST-04) and warnings beside inputs (ST-05 req 3) are other stories.

**Tests that prove each AC** (`web/src/app/pages/plan/plan.spec.ts` unless named)
- AC1: "ST03_AC1 five changes within 300 ms send one configure call, with the last values" (fake timers; also the Updating cue on and off).
- AC2: "ST03_AC2 a newer change cancels the older call, so the page shows the newer answer".
- AC3: "ST03_AC3 the engine's notice shows beside Gap, Gap shows the value it used as 1 1/2, and the notice goes when Gap changes" (TW-GC-07 recording; + then steps 1.5 → 1.75); `NormalizedInputsTests.PlanPageST03_AC3_InchInputsAlsoReadAsATapeMeasureDoes`; `ConfigureTests.PlanPageST03_AC3_InchInputsComeBackAsATapeMeasureReadsThemToo`.
- AC4: "ST03_AC4 an invalid answer keeps the last model and summary, dimmed, with its error beside its input" (TW-GC-10) and "ST03_AC4 a build over the max height is an ordinary answer: the new model shows, not dimmed" (TW-GC-04).
- AC5: "ST03_AC5 a failed call keeps the last model and the typed value, and Try again re-sends the current values".
- AC6: "ST03_AC6 a good answer goes to the same viewer, which changes in place rather than being made again".
- AC7: `web/e2e/model-follows.spec.ts` at phone and desktop: "+ changes the summary to the recorded 5 × 5 answer, and the model never disappears" (a page observer watches for the model going blank) and "an answer the engine cannot build keeps the last model, dimmed, with its error by its input" (no sideways scroll). No console errors (fixtures.ts). Screenshots: `test-results/shots/{phone,desktop}-plan-stale.png` and `-plan-updated.png`.
- Fixtures: `ToteWallFixtureTests.PlanPageST03_TheRecordedAnswerIsWhatTheEndpointReturns` (×3) fails when a recording stops matching the endpoint.

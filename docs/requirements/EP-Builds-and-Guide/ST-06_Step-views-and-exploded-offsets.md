# ST-06: Step views and exploded offsets

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story (engine change, → EP-Plan-Engine CR-21, ST-03) |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine CR-21 (steps in phases), CR-11 (overall extent) |
| Design refs | Release plan items 12 and 27; revised design `Plan.dc.html` (How it goes together still), `StepPlayer.dc.html`; concept models in `c1x-research/concept-models/` (each model sets an explode offset per part and a camera direction) |

## Intent
To let a plan say where the camera looks for each step and how far each part moves out in the exploded view, so the step player and the exploded view (ST-07) can show every plan well with no plan code in `web/`, because a generic viewer can't guess which side of a cold frame shows the lid hinges.

## What changes
- **EP-Plan-Engine ST-03** defined a part's position and size. A part gains an optional **`explode`** offset.
- **EP-Plan-Engine CR-21** defined steps in phases. A step gains an optional camera **`view`**, and the plan gains a **default view**.

## Already built, kept as is
Parts, steps, phases, captions, the shared step check and the configure pipeline. Nothing here changes a part's size, position, cut or letter, so every golden case and the cut list stay the same.

## Definition of done
This change is complete when a plan can declare a default camera view, a view per step and an exploded offset per part, the configure response carries them, the shared step check refuses a zero view, and the tote wall declares all three.

## Verified when
1. TW-GC-01's response has a `defaultView`, and its rails, braces and totes carry the offsets in Req 5.
2. A test plan with a step view of (0, 0, 0) fails the shared step check naming the step.

## Requirements
1. **Default view.** A plan may declare `DefaultView`, a direction `(x, y, z)` from the model's centre toward the camera, in the house coordinates (Y up, Z out of the wall). It need not be unit length; it must not be (0, 0, 0). A plan that declares none gets (0.6, 0.35, 1), the viewer's current fixed angle.
2. **Step view.** A step may carry `View`, the same kind of direction. A step without one uses the plan's default view. The viewer keeps its own distance and framing (MV-D11); a view sets only the direction.
3. **Explode offset.** A part may carry `Explode`, a vector in inches added to its position in the exploded view only. It changes nothing else: not the extent, not the cut list, not a check. Reference and context parts may carry one too. A part without one stays put.
4. **Check.** The shared step check (CR-21) also fails, naming the step or the plan, when a view is (0, 0, 0). Offsets need no check.
5. **Tote wall.** The tote wall declares default view (0.6, 0.35, 1); explode (0, 0, 8) on every rail, (0, 0, −8) on every brace, (0, 0, 20) on every tote; uprights and every other part stay put. Its steps carry no views of their own. Robert may change these numbers in review; they are display hints, not golden values.
6. **API.** The configure response gains `defaultView` `{ x, y, z }`; parts gain optional `explode` `{ x, y, z }`; steps gain optional `view`. The OpenAPI document and the generated client follow. The build may also re-record the tote wall responses in `web/src/testing/fixtures/` in this card, so the exact-match tests stay in place (Robert, 2026-12-21); only the new fields may differ.
7. Not in this change: drawing the exploded view or moving the camera (ST-07), animations between views, per-step zoom.

## Assumptions
- Directions and offsets are `decimal`, like every other number in Core (foundational decision 3).

## Acceptance criteria
1. **ST-06.AC1** Given TW-GC-01, then `defaultView` is (0.6, 0.35, 1), every rail has `explode` (0, 0, 8), every brace (0, 0, −8), every tote (0, 0, 20), and every upright has none.
2. **ST-06.AC2** Given a test plan with no default view, then `defaultView` is (0.6, 0.35, 1).
3. **ST-06.AC3** Given a test plan whose step 2 has view (1, 0, 0), then step 2's `view` is (1, 0, 0) and step 1 has none.
4. **ST-06.AC4** Given a test plan with a step view or default view of (0, 0, 0), then the shared step check fails naming it.
5. **ST-06.AC5** Given every existing golden case, then sizes, positions, letters, cut list and extent are unchanged.
6. **ST-06.AC6** Given the committed OpenAPI document, then it describes `defaultView`, `explode` and `view` and the generated client compiles.

## Questions
(none)

## Implementation notes
The configure response now carries the plan's default camera direction, optional step overrides and optional part offsets. The tote wall declares offsets on rails, braces and totes. The viewer work is in ST-07.

The default lives on the versioned plan identity, so configure includes it even when validation prevents the model from being generated. The shared result checker takes that identity for its default-view check and checks step directions even when captions are absent. Directions and offsets reuse the engine's decimal vector.

- AC1 through AC3 are covered by the `ST06_AC1` through `ST06_AC3` tests in `StepViewsApiTests`.
- AC4 is covered by `ST06_AC4_AZeroViewFailsTheSharedStepCheck` for both a plan and a step.
- AC5 is covered by the existing tote wall golden and geometry tests, `ST06_AC5_ExplodeOffsetsDoNotChangeTheExtent`, and the exact-match response tests. Removing the added fields reproduces the eight previous configure fixtures.
- AC6 is covered by `ST06_AC6_OpenApiDescribesTheCameraDirectionsAndExplodeOffset`, the API client generation check and the web build.
- After bringing in the release changes, re-recorded the turned-parts configure fixture. Its only change is the inherited default camera direction. The exact-match test still checks the entire response.
- The garage-mode browser test now uses Playwright's retrying attribute assertions on the document root. After reload it checks both the saved button state and the dark theme. It still checks the player and print behavior.

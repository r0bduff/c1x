# CR-16: The step player draws a step's own parts

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Change request (→ ST-03 step player) |
| Agent | Front end |
| Size | S |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine CR-40 (`layout` in the configure response) |
| Design refs | Follow-up #485 |

## Intent
To draw a step's own layout when it has one, so a builder sees the plywood flat while cutting it instead of the finished box.

## Requirements
1. When the current step has `layout`, the model shows only those parts (none of the build, no ghost, no tools), from the step's view, framed to fill the model area like any other model.
2. Leaving the step restores the build as it would be had the layout step never been shown, going forward, back or jumping.
3. Layout parts are drawn with the same shapes, cuts and looks as other parts. They don't open, pull out or move.
4. No plan code in `web/`: any plan's layout draws this way.
5. Not in this change: letters or dimension lines drawn on parts.

## Acceptance criteria
1. **CR-16.AC1** Given a step with a layout, then only the layout's parts are shown.
2. **CR-16.AC2** Given the next or previous step without one, then the build for that step is shown and no layout part remains.
3. **CR-16.AC3** Given a 390 px wide screen and a desktop, then the layout fits inside the model area.

## Questions
(none)

## Implementation notes
**Built.** When a step has `layout`, the step player draws those parts instead of the build, from the step's view, framed by the box around them (`build-data.ts`, `steps.ts`). The response marks layout parts `context` (CR-40), which the viewer draws as a ghost wall, so the player gives them back a solid role (`cut`, or `reference` for metal) and keeps their appearance, shape and cuts. Their ids are prefixed so nothing morphs between a layout and the build. The box carries no size words, which tells the scene to draw no dimension lines and take no taps (`parts-scene.ts`). No plan is named.

**Choices the story left open.**
- "Show finished" on a layout step shows the finished build while it is on.
- The finished size's dimension lines are hidden on a layout step, since they are not the layout's size.
- The build page's step pictures are unchanged: this change request is the step player only.
- Zoom the person chose stays from step to step, as before.
- The screen reader label on a layout step is "Step N of M: its own pieces in 3D."

**Not done.** No plan sends a layout yet (CR-40 req 6), so the browser tests add one to the recorded tote wall answer.

**Tests.**
- CR-16.AC1: `steps.spec.ts` (unit) `CR16_AC1`; `e2e/steps.spec.ts` `CR16_AC1 CR16_AC3` (phone at 390 px and desktop).
- CR-16.AC2: unit `CR16_AC2` (Next, Back, phase jump); e2e `CR16_AC2` (steps 1 and 3 draw the same parts in the same places, within 1 px, with and without a layout step between).
- CR-16.AC3: e2e `CR16_AC1 CR16_AC3` (every layout part, including a block at each far corner, lands inside the canvas); screenshots `web/test-results/shots/*-steps-layout.png`.

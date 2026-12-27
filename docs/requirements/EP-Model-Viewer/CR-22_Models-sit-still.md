# CR-22: Models sit still and change size at once

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-02, ST-07, CR-16, CR-20, CR-21; EP-Home-and-About ST-04) |
| Agent | Front end |
| Size | S |
| Release | 0.7.0 |
| Status | Built first, written after (#559); tracked on the board |
| Depends on | none |
| Design refs | MV-D23 (replaces MV-D13's fades and 0.8 s) |

## Intent
To stop the 3D models rocking, spinning and fading, so a builder sees a steady model that changes size the moment they change a number, because the motion was distracting and the fades felt slow.

## What changes
- **Home:** the model sits still at its three-quarter angle. No sway, and scrolling doesn't turn it. Dragging still does.
- **Plan page and build guide:** no auto-spin, and so no zoom in and out (it was the camera following the spin).
- **A new size:** parts that go disappear at once, new ones are there at once, and boards and camera settle in 0.15 s (was 0.8 s with fades).

## Already built, kept as is
The arrival when a page loads, the step player's arriving parts, Watch it build, and drag, tilt and zoom.

## Definition of done
This change is complete when no model moves unless the visitor drags it or a step plays, and a size change shows at once.

## Verified when
1. On UAT, Home's model stays still while the page sits and while it scrolls.
2. The plan page's model doesn't spin.
3. Changing the number of bays shows the new rack at once, with no fade.

## Requirements
1. As under What changes.
2. Only a drag turns a model.

## Assumptions
- none

## Acceptance criteria
1. **CR-22.AC1** Given Home, the plan page or the build guide left alone, then the model neither turns nor zooms.
2. **CR-22.AC2** Given a new size, then removed parts are gone and new parts are there in the first frame, and boards and camera settle within 0.15 s.
3. **CR-22.AC3** Given a drag, then the model turns, at phone and desktop size.

## Questions
(none)

## Implementation notes
Built in #559, before this change was written. Checks: the new "left alone" browser tests for Home, the plan page and the build guide (AC1), `model-update.spec.ts` (AC2), `orbit.spec.ts` (AC3), and `framing.spec.ts` and `model-stage.spec.ts`. Removed: tests of the sway, the spin and the fade. Home was later redrawn in the ink look (EP-Ink-Look ST-03), which keeps this rule.

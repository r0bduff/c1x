# ST-10: Wall-hung plans in the guide: anchoring steps and the notice

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story (→ ST-02, ST-03, ST-04) |
| Agent | Front end |
| Size | S |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine CR-32 (anchor flag, `wallHung`, `wallHungNotice`); ST-02, ST-03, ST-04 |
| Design refs | Robert, 2026-12-15: a wall-hung plan gets an anchoring step that can't be skipped, and no load rating, only one generic notice; `StepPlayer.dc.html`, `Build.dc.html`; design system (badges, check boxes) |

## Intent
To make sure nobody moves past the step that fastens a wall-hung build into the studs without saying they did it, and to show the one generic notice that the builder checks their own wall, because a rack pulled off drywall is the one failure that can hurt someone.

## What changes
- **ST-02** step cards, **ST-03** the player and **ST-04** progress handle steps with `anchor: true`.
- A plan with `wallHung` shows `wallHungNotice` on its plan page and build page.

## Already built, kept as is
Step cards, the player, progress keys and garage mode. The tote wall sends no anchoring steps and is unchanged.

## Definition of done
This change is complete when an anchoring step shows its badge and check on the build page and in the player, the player won't go past it until its check is ticked, and the wall-hung notice shows on the plan page and build page, on UAT for the paid wall-hung plans and in a test.

## Verified when
1. On UAT, the power tool wall's anchoring steps show "Into the studs" and Next stays off until their check is ticked.
2. Its plan page and build page show the wall-hung notice, and no weight anywhere.

## Requirements
1. **Badge.** A step with `anchor: true` shows the badge "Into the studs" (the design system's caution badge) on its build page card and in the player.
2. **Check gate.** On such a step the check line becomes a required tick box, "I checked it's in the studs". In the player, Next is disabled (with the reason read to screen readers) until it is ticked; ticking it marks the step finished (ST-04). On the build page, the step's own tick box is that same tick. Back and the step list still move freely.
3. **Pick up.** "Pick up at step N" (ST-04) never skips an unticked anchoring step: N is never past the first one not ticked.
4. **Notice.** When the plan detail has `wallHung`, `wallHungNotice` shows as sent (no words of its own in `web/`): on the plan page under the buy panel's "Check first" list (EP-Plan-Page CR-14), on the build page above the steps, and under the anchoring step's tick box in the player. No weight, "holds up to" or rating is drawn anywhere.
5. **Print.** In print (ST-02 Req 6) the anchoring step keeps its badge and an empty box.
6. Not in this change: the engine rules (CR-32), the walls and studs in the model (EP-Model-Viewer CR-18).

## Assumptions
- At least one wall-hung plan is served on UAT in 0.6.0; if not, a sample response in `web/src/app/drafts/samples/` drives the checks.

## Acceptance criteria
1. **ST-10.AC1** Given a step with `anchor: true`, then its card and player screen show "Into the studs".
2. **ST-10.AC2** Given the player on that step, then Next is disabled until the tick box is ticked, and enabled after.
3. **ST-10.AC3** Given steps 1 to 6, 8 and 9 finished and anchoring step 7 not ticked, then the player offers "Pick up at step 7?".
4. **ST-10.AC4** Given a plan detail with `wallHung` and `wallHungNotice`, then the notice shows word for word on the plan page, the build page and the anchoring step in the player.
5. **ST-10.AC5** Given the tote wall, then no badge, gate or notice shows anywhere.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

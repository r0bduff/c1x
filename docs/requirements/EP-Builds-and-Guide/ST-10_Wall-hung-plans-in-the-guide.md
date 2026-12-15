# ST-10: Wall-hung plans in the guide: anchoring steps and the safety line

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story (→ ST-02, ST-03, ST-04) |
| Agent | Front end |
| Size | S |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine CR-32 (anchor flag, `wallHung`); ST-02, ST-03, ST-04 |
| Design refs | Robert, 2026-12-15: a wall-hung plan gets an anchoring step that can't be skipped, and "no promises whatsoever on the load rating. Generic and blanket CYA statement" (PRODUCT-RULES 21); `StepPlayer.dc.html`, `Build.dc.html`; design system (badges, check boxes) |

## Intent
To make sure nobody moves past the step that fastens a wall-hung build into the studs without saying they did it, and to show every wall-hung plan the same blanket safety line instead of any weight rating, because a rack pulled off drywall is the one failure that can hurt someone.

## What changes
- **ST-02** step cards, **ST-03** the player and **ST-04** progress handle steps with `anchor: true`.
- A plan with `wallHung: true` shows one fixed safety line, the same words on every wall-hung plan.

## Already built, kept as is
Step cards, the player, progress keys and garage mode. The tote wall sends no anchoring steps and is unchanged.

## Definition of done
This change is complete when an anchoring step shows its badge and check on the build page and in the player, the player won't go past it until its check is ticked, and the safety line shows on the plan page and the anchoring steps, on UAT for the paid wall-hung plans and in a test.

## Verified when
1. On UAT, the power tool wall's anchoring steps show "Into the studs" and Next stays off until their check is ticked.
2. Its plan page and anchoring steps show the safety line, and no weight figure shows anywhere.

## Requirements
1. **Badge.** A step with `anchor: true` shows the badge "Into the studs" (the design system's caution badge) on its build page card and in the player.
2. **Check gate.** On such a step the check line becomes a required tick box, "I checked it's in the studs". In the player, Next is disabled (with the reason read to screen readers) until it is ticked; ticking it marks the step finished (ST-04). On the build page, the step's own tick box is that same tick. Back and the step list still move freely.
3. **Pick up.** "Pick up at step N" (ST-04) never skips an unticked anchoring step: N is never past the first one not ticked.
4. **Safety line.** A plan with `wallHung: true` shows this line, word for word, under its plan page's glance row and on each anchoring step's card and player screen: "C1X doesn't rate how much weight this holds. That depends on your wall, your studs and how you build it. Fasten it into the studs as the steps show, load it a little at a time, and build and use it at your own risk. Read the safety notes." "safety notes" links to `/legal#safety`. The words live in one place in the front end, never in a plan, and no weight limit or rating shows anywhere (PRODUCT-RULES 21).
5. **Print.** In print (ST-02 Req 6) the anchoring step keeps its badge, an empty box and the safety line.
6. Not in this change: the engine rules (CR-32), the walls and studs in the model (EP-Model-Viewer CR-18).

## Assumptions
- At least one wall-hung plan is served on UAT in 0.6.0; if not, a sample response in `web/src/app/drafts/samples/` drives the checks.

## Acceptance criteria
1. **ST-10.AC1** Given a step with `anchor: true`, then its card and player screen show "Into the studs".
2. **ST-10.AC2** Given the player on that step, then Next is disabled until the tick box is ticked, and enabled after.
3. **ST-10.AC3** Given steps 1 to 6, 8 and 9 finished and anchoring step 7 not ticked, then the player offers "Pick up at step 7?".
4. **ST-10.AC4** Given a response with `wallHung: true`, then the plan page and each anchoring step show the safety line word for word, with "safety notes" linking to `/legal#safety`.
5. **ST-10.AC5** Given the tote wall, then no badge, gate or safety line shows anywhere.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

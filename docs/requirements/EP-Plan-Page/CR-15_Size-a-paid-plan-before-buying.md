# CR-15: Size a paid plan before buying

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Change request (→ CR-14) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.6.0 (Robert, 2026-12-16: moved from 0.5.0; no paid plan is live yet) |
| Size | S |
| Depends on | CR-14 (merged), CR-11 |
| Design refs | CR-14's preview boards (`docs/design/revised/PowerToolWall.dc.html`, `PowerToolWallPhone.dc.html`); PP-D16; Robert, 2026-12-16 |

## Intent
To let a visitor size a paid plan to their space before buying, with the same size controls the plan has once it's owned, so every plan's first visit has the resize moment the free tote wall has, while the cut list and build steps stay behind the purchase. Robert, 2026-12-16, after the Storage Network review (that site lets anyone size any plan free, then sells it): the model and overall size can move before buying, cut sizes stay locked.

## What changes
- **CR-14 Req 3** gave a paid plan's preview the common sizes only and replaced the steppers and "More options" with "Buy the plan to size it to your space." Now the preview's size panel is the same panel the owned state shows (CR-14 Req 9): common sizes first, then whatever size inputs the plan declares.
- Everything else CR-14 withholds before buying stays withheld: no cut list or part dimensions anywhere, no "Start building →", no Build step, no "Ready to build" card, and Watch it build stops after two steps (CR-14 Req 4).

## Definition of done
This change is complete when, on UAT, a paid plan that isn't owned can be sized with its own controls, the model, overall size and shopping list follow, and no part size, cut list or build step past the second shows.

## Verified when
1. On UAT, the power tool wall's page (or any served paid plan) with "Sample owned" off shows its common sizes and its steppers; changing one moves the model and the overall size.
2. The page still shows no cut list, part dimension label or "Start building →".
3. The tote wall's page is unchanged.

## Requirements
1. **Size panel in preview.** Before buying, the size panel shows what the owned state shows: the "Start from a common size" pills first (CR-11 Req 2), then the plan's steppers and "More options". The model, the dimensions drawing and the shopping list follow every change, as on the free plan. A plan that declares few size inputs shows few controls; no plan needs new inputs for this change (Robert, 2026-12-16: most plans besides the tote wall don't resize as freely yet, so their common sizes stay the main choice).
2. **Line under the panel.** "Buy the plan for the cut list and build steps at this size." replaces "Buy the plan to size it to your space."
3. **Dimensions drawing before buying:** overall width, height and depth only. No part dimension labels (CR-14 Req 3 already draws none; this keeps it so at every size).
4. **The address holds the size.** A sized preview's address carries its inputs, as for the free plan (ST-04), so a visitor can come back to their size, and the buy and unlock in 0.7.0 open the plan at it (EP-Paid-Plans ST-03 Req 2).
5. **0.7.0 lock.** EP-Paid-Plans ST-01 serves the locked preview at any valid size (PA-D4 as amended 2026-12-16), so this panel never meets `PLAN_LOCKED`.
6. Not in this change: the server lock, payments, the PDF, new plan inputs, prices.

## Assumptions
- As CR-14: if no paid plan generator is served on UAT, the draft route `/drafts/paid-plan` is where this is checked.

## Acceptance criteria
1. **CR-15.AC1** Given a paid plan not owned, then the size panel shows the common sizes and the same steppers and "More options" as the owned state, and the line reads "Buy the plan for the cut list and build steps at this size."
2. **CR-15.AC2** Given a paid plan not owned, when the visitor changes a stepper, then the model, overall size and shopping list update and the address carries the new inputs.
3. **CR-15.AC3** Given a paid plan not owned at any size, then no cut list, part dimension label, "Start building →" or step past the second shows (CR-14.AC3 and AC4 hold apart from "only common sizes").
4. **CR-15.AC4** Given a plan with `price` 0, then nothing changes.

## Questions
(none)

## Implementation notes

- Paid previews use the same plan-defined size controls as owned plans, including the existing warning fixes. The purchase note follows the controls. The existing configure and URL flow updates the model, the overall dimensions and the shopping list, and restores the selected size on reload.
- The preview uses the engine's overall extent in the Dimensions summary and omits detailed drawing annotations. The 3D pop-up keeps the part name and withholds its measurements. The Build links, cut list and steps beyond the first two remain withheld.
- Browser coverage uses the existing paid draft with recorded tote-wall responses. It covers the shared size controls and copy (CR15_AC1), the resized model, drawing, shopping list and reload (CR15_AC2), the preview restrictions at the new size (CR15_AC3), and the free tote wall (CR15_AC4). The same tests run on phone and desktop. No UAT deployment is part of this build step.

# CR-10: Plan page top: Plan and Build steps, at a glance, how it goes together

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Change request (→ ST-01, CR-09) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | M |
| Depends on | EP-Site-Shell CR-13 (draft sections: used for the sections whose data comes later) |
| Design refs | `docs/design/revised/Plan.dc.html` and `PlanPhone.dc.html`: the top row, title block, At a glance, Dimensions, How it goes together; design system; PP-D14, PP-D15, SS-D18 |

## Intent
To give the plan page the revised design's top half, the Plan and Build steps with "Start building", a title block, an at-a-glance strip, a dimensions list and a lettered "how it goes together", so the user can see what they're taking on before they scroll and step straight into the build guide, because the revised design makes the plan page the start of a two-step plan-then-build flow.

## What changes
- **ST-01** built the frame and a Plan → Build step indicator; **CR-09** took the indicator out (nothing unfinished on the live page). It comes back as the board's "1 Plan · 2 Build" steps with a real "Start building →" link to `/:planId/build?<the same query>` (EP-Builds-and-Guide ST-01). In production the Build step and the link show only when the build page is live (the rule is in EP-Builds-and-Guide ST-01, Req 1); in UAT they always show.
- **New sections** under the title, in the board's order: a one-line kicker (price label and area, from the plans list: "Free plan · Storage"), At a glance, Dimensions, How it goes together.

## Already built, kept as is
The back link, Share link, title, model, figures, settings and address handling (ST-01 to ST-08). This card adds markup around them; it doesn't move the model or settings, except where the board's order needs Dimensions beside the figures.

## Definition of done
This change is complete when the plan page shows the board's top row, kicker, At a glance, Dimensions and How it goes together at phone and desktop size, every figure in them comes from the configure response or the plans list, and parts not yet sent by the server show only in UAT.

## Verified when
1. On UAT, the tote wall's plan page matches the board's top half at 375 × 812 and 1280 × 800, with sample cells tagged "Sample".
2. On production, the page shows only live cells: Size, what the build holds, Time, Skill, and Cost once the shopping list is live; no People cell until the server sends it.
3. "Start building →" opens the build guide for the same design (same query), on UAT now and on production once the build page is live.

## Requirements
1. **Top row.** "← See all plans", the "1 Plan · 2 Build" steps (Plan current; Build a link to the build page), Share link, and "Start building →" as the primary pill. No Save button (SS-D19). On phones the steps sit under the back link and "Start building →" is a full-width pill under the title block, as on `PlanPhone`.
2. **Kicker and lead.** The kicker is the plan's price label and area from the plans list (EP-Plan-Engine CR-24 card facts), e.g. "Free plan · Storage". The lead line under the title is the plan's one-line summary from the same list.
3. **At a glance.** A strip of up to six cells (key, value, optional note), as on the board: two columns on phones, one wide plus five on desktop. Cells and their sources:
   - **Size**: the overall width × height × depth from the result's extent (`extent`), formatted as the summary does.
   - **Holds** (or the plan's own first summary item): from `summary`. No plan's wording is written in the front end: the cell shows the summary items the plan marks for the glance strip; until a plan marks them (EP-Plan-Engine CR-27), the first summary item is shown.
   - **Cost**: "About $N" from the shopping list's estimate (CR-12), live when the shopping list is.
   - **Time** and **Skill**: live now, from the plan detail's `time` and `skillText` (EP-Plan-Engine CR-17).
   - **People**, and any note that depends on the chosen inputs (the board's "New skill: ripping rails to width"): drafts until EP-Plan-Engine CR-27 adds `glance` facts to the configure response. Shape the sample as CR-27 says: a list of `{ key, value, note? }`; when `glance` is present its cells replace the plan-detail ones with the same key.
4. **Dimensions.** The built figures stay; beside them (below on phones) a key/value list of every summary item (`summary`), lengths drawn with the fraction display (EP-Configurator ST-07).
5. **How it goes together.** A list of the build's letters, each with the part name and how many, from the parts (`letter`, EP-Plan-Engine CR-22), in letter order; reference parts (no letter) aren't listed. Live once letters arrive. Two parts are drafts: the exploded still above the list (until the 0.6.0 exploded view, EP-Builds-and-Guide ST-07) and the plan's own sentence per letter (until EP-Plan-Engine CR-27's `assembly` notes; shape `{ letters, text }`).
6. **Generic.** Nothing in the markup or code names a plan, a part or an input (foundational decision 1). A new plan gets every section with no front-end change.
7. **Stale and failed states.** While the page shows the last working design (ST-03), At a glance and Dimensions show that design's numbers with the same faded style as the model.
8. **Phones first.** Every section is checked at 375 × 812 with touch and at 1280 × 800; nothing overflows sideways; the steps and pills have 44 px touch areas.
9. Not in this change: the size panel (CR-11), the shopping list (CR-12), the lower sections (CR-13), paid-plan states (CR-14), Watch it build (EP-Model-Viewer CR-16).

## Assumptions
- EP-Plan-Engine CR-24 (card facts on the plans list) is merged (0.4.0).
- EP-Plan-Engine CR-22 (letters) lands in 0.5.0; until it does, How it goes together's list is a draft too.

## Acceptance criteria
1. **CR-10.AC1** Given TW-GC-01 in UAT, when the plan page opens, then the top row, kicker, At a glance, Dimensions and How it goes together show in the board's order at 375 × 812 and 1280 × 800.
2. **CR-10.AC2** Given TW-GC-01 in production, then At a glance shows Size equal to the response's extent, Time and Skill equal to the plan detail's, and no People cell.
3. **CR-10.AC3** Given a response with letters (CR-22), then How it goes together lists each letter once, in order, with the part name and count, and no reference part.
4. **CR-10.AC4** Given UAT, when "Start building →" is pressed, then the build guide opens with the same query string as the plan page.
5. **CR-10.AC5** Given production and a response the build page can't draw yet (EP-Builds-and-Guide ST-01 Req 1), then neither the Build step link nor "Start building →" shows.
6. **CR-10.AC6** Given the Dimensions list, then it holds every summary item of the response, in its order, with the same text as the summary line.
7. **CR-10.AC7** Given a stale design (an input that fails validation), then At a glance and Dimensions show the last working design's values in the faded style.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

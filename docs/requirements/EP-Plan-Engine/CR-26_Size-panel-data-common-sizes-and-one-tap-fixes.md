# CR-26: Size panel data: common sizes and one-tap fixes

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ CR-10, CR-16, ST-05, ST-08) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | S |
| Depends on | CR-16 (checks list) |
| Design refs | `docs/design/revised/Plan.dc.html`, "Size your build": "Start from a common size" and the check rows with their fix pills; release plan items 19 and 20 |

## Intent
To have each plan declare its common sizes and attach a one-tap fix to the checks it can fix, so the size panel can offer "Start from a common size" and "Drop a row" without the page knowing anything about the plan, because a beginner should be one tap from a size that works, and the front end must never work out a fix.

## What changes
- **CR-10** gave plans `Showcase` presets for the home page and plans list. They stay as they are. Plans gain a separate list, `CommonSizes`: the sizes a visitor starts from on the plan page, each setting only the inputs that make the size.
- **CR-16**'s checks gain an optional `fix`.
- **ST-08**'s plan detail gains `commonSizes`; the configure response's checks carry `fix`.

## Definition of done
This change is complete when the tote wall's plan detail lists its four common sizes, its ceiling and width warnings each carry a fix that clears them, and the OpenAPI document and client describe both.

## Verified when
1. `GET /api/v1/plans/tote-wall` returns Closet, Default, Garage and Basement with their labels.
2. Configuring a tote wall that hits the ceiling returns the ceiling check with a fix; configuring again with the fix's inputs clears that check.

## Requirements
1. **Common sizes.** A plan may declare `CommonSizes`: a list of `{ Name, Label, Inputs }`. `Inputs` names only the inputs that make the size (for the tote wall, bays and rows); the page keeps every other value. `Label` is the plan's short text for the pill, written by the plan. Each entry must normalize without errors against the plan's schema (the plan's tests check this). A plan with none sends an empty list.
2. **Tote wall sizes**, in this order (the design's four):
   - Closet: bays 3, rows 4, label "3 x 4, 12 totes"
   - Default: bays 4, rows 5, label "4 x 5, 20 totes"
   - Garage: bays 5, rows 4, label "5 x 4, 20 totes"
   - Basement: bays 5, rows 5, label "5 x 5, 25 totes"
   The labels are the plan's text, in plain ASCII like all API text (PE-D26), and their tote counts must equal bays × rows; a test checks it.
3. **Fixes.** A check may carry `fix: { text, label, inputs }`: `text` one sentence saying what changes ("Drop to 4 rows to clear your 84" ceiling."), `label` the pill's words, two or three ("Drop a row"), `inputs` the values to set. Only a plan's own rule knows a fix, so a fix is set by the rule that raised the check, and only when configuring with `inputs` would clear that check without making the build fail. No fix on a pass, and none when no input change would clear it.
4. **Tote wall fixes.**
   - `CEILING_EXCEEDED` (warn): drop rows one at a time from the current value until the height clears, down to the schema's minimum; `inputs` sets `rows`. If even the minimum doesn't clear, no fix.
   - `WIDTH_EXCEEDED` (warn): the same with `bays`.
   - `STRINGER_TOO_LONG` (fail): drop bays until the stringers fit the longest stock; `inputs` sets `bays`.
   - The custom-tote errors (`TOTE_LIP_INVALID`, `TOTE_RIM_TOO_NARROW`) carry no fix: the visitor measured their tote, and C1X doesn't guess it.
5. **Golden cases.** Add the next free tote wall golden cases (TW-GC-26 and TW-GC-27 at the time of writing; take the next numbers if another card used them): a 5-row build with an 84" ceiling, whose ceiling check's fix sets rows to the value that clears it; and the same build with that fix applied, which has no ceiling warning.
6. **API.** Plan detail gains `commonSizes`; `CheckDto` gains `fix` (absent when none). The OpenAPI document and generated client describe both.
7. Not in this change: "Fit to my space" (fit-within suggestions, after 1.0), the page (EP-Plan-Page CR-11), changing `Showcase`.

## Assumptions
- CR-16 is merged and the ceiling and width checks are the shared rules in `SharedRules`; their fix is worked out by a callback the plan passes in, so the shared rule stays plan-agnostic.

## Acceptance criteria
1. **CR-26.AC1** Given `GET /api/v1/plans/tote-wall`, then `commonSizes` lists Closet, Default, Garage and Basement in that order with the inputs and labels in Requirement 2.
2. **CR-26.AC2** Given every tote wall common size, when configured with the plan's defaults for every other input, then the build succeeds.
3. **CR-26.AC3** Given the first golden case in Requirement 5, then the ceiling check has a `fix` whose `inputs` sets `rows`, and the second golden case (with that value) has no ceiling warning.
4. **CR-26.AC4** Given a build that hits the max width, then the width check's fix sets `bays` and configuring with it clears the warning.
5. **CR-26.AC5** Given a custom tote with an invalid lip, then its error has no `fix`.
6. **CR-26.AC6** Given any passing check, then it has no `fix`.
7. **CR-26.AC7** Given the committed OpenAPI document, then it describes `commonSizes` and `fix`, and the generated client compiles.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

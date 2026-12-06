# ST-06: Rules library

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-03 |
| Design refs | design doc §5.4; [decisions.md](decisions.md) PE-D13, PE-D14 |

## Intent
To provide shared checks for the fit and safety questions most plans share (will it fit under my ceiling, can I reach the top, could it tip), so the user gets the same clear warnings on every plan, because each plan inventing its own wording and logic leads to inconsistent and missed warnings.

## Definition of done
This story is complete when any plan can call one function each to check ceiling fit, reach height and tip-over risk, supplying its own limits, and get back a ready-to-show message or nothing.

## Verified when
1. A 76" rack under a 72" ceiling gets an error that names both heights.
2. A top rail at 74 3/8" with a 72" reach limit gets a warning showing `74 3/8"`.
3. A tall, shallow, unanchored unit gets a tip-over warning; the same unit anchored gets none.

## Requirements
Each rule is a pure function returning zero or one `ValidationMessage`, formatting numbers with ST-02 and filling `Values` with the numbers involved.
1. **Ceiling** `CheckCeiling(overallHeight, ceilingHeight?, inputKey)`: no ceiling → none; `overallHeight > ceilingHeight` → `Error` `CEILING_EXCEEDED`, e.g. *"76" tall, but your ceiling is 72": 4" too tall."*
2. **Reach** `CheckReach(height, threshold, whatLabel, inputKey)`: `height > threshold` → `Warning` `REACH_HIGH`, e.g. *"Top row rail is at 74 3/8", above 72": lifting a loaded tote down will be awkward."*
3. **Tip-over** `CheckTipOver(height, baseDepth, maxRatio, isAnchored, inputKey)`: anchored → none; `height / baseDepth > maxRatio` (or `baseDepth` = 0) → `Warning` `TIP_RISK`, e.g. *"At 76" tall on a 15" deep base, anchor it to the wall."*
4. Codes are constants in one place.
5. Not in this story: shelf span/sag; choosing thresholds (plans do that).

## Assumptions
- ST-03 (`ValidationMessage`) and ST-02 (formatter) are done.
- PE-D13 stands: plans supply thresholds.

## Acceptance criteria
1. **ST-06.AC1** Ceiling: (76, null) → none; (76, 72) → one `Error` `CEILING_EXCEEDED` with values 76 and 72 and a message containing `76"` and `72"`; (76, 76) → none.
2. **ST-06.AC2** Reach: (74.375, 72) → one `Warning` `REACH_HIGH` containing `74 3/8"`; (72, 72) → none.
3. **ST-06.AC3** Tip-over: (76, 15, 4, false) → `TIP_RISK`; (76, 15, 4, true) → none; (60, 15, 4, false) → none (exactly 4).
4. **ST-06.AC4** No rule throws for non-negative input; `baseDepth` 0 returns `TIP_RISK`.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

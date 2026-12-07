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
Raised by the build agent (2026-12-06). Neither blocks the story; each was built to the most conservative reading.

1. **Reach wording is tote-specific in the example.** Req 2's example ends "lifting a loaded tote down will be awkward", but the rule is shared (the paper-test organizer calls it too) and the signature only lets a plan set the label (`whatLabel`). *Built:* the example's shape with generic wording: *"Top row rail is at 74 3/8", above 72": lifting things down from there will be awkward."* If plans should name what's being lifted, a CR could add an optional wording parameter.
2. **Tip-over wording can't be customised.** The signature has no wording parameter, so every plan gets *"At 76" tall on a 15" deep base, anchor it to the wall."* That already recommends wall attachment, which is what EP-Tote-Wall/ST-01 Req 6.5 and TW-D4 ask for, so the tote wall needs nothing more. A braced rack (paper test §8 point 8) would need different wording later. *Built:* the example's wording, fixed.

## Implementation notes
- **Files:** `src/Plans.Core/Rules/SharedRules.cs` (`CheckCeiling`, `CheckReach`, `CheckTipOver`) and `src/Plans.Core/Rules/RuleCodes.cs` (`RuleCodes`: the three codes; `RuleValueKeys`: the `Values` keys). Namespace `Plans.Core.Rules`. Tests: `tests/Plans.Core.Tests/Rules/SharedRulesTests.cs`. No other file changed; `Plans.Core` still references nothing.
- **Return type:** each rule returns `ValidationMessage?`: the message, or `null` for "nothing". `inputKey` is `string?` and passed through unchanged (null = the build as a whole, as in ST-03).
- **Values** (keys are stable constants in `RuleValueKeys`): ceiling `overallHeight`, `ceilingHeight`; reach `height`, `threshold`; tip-over `height`, `baseDepth`, `maxRatio`. The excess over the ceiling and the actual ratio aren't stored: AC1 names exactly the two heights, both are derivable, and the ratio is undefined for a zero base.
- **Boundaries:** exactly at a limit is never a violation (`>` throughout). The tests write codes and value keys as literals, so renaming a constant fails a test.
- **Tip-over without overflow:** `decimal` throws on overflow (e.g. `decimal.MaxValue / 1e-28`). The check uses `h / d > r` when `d ≥ 1` (the quotient can't exceed `h`) and the equivalent `h > r × d` when `0 < d < 1` (the product can't exceed `r`), so no intermediate is larger than an input.
- **Zero base:** `baseDepth ≤ 0` always returns `TIP_RISK` when not anchored, whatever the height (Req 3 reads "or `baseDepth` = 0" without a height condition, so even 0 / 0 warns).
- **Negative input (decided here):** no rule throws for any decimal, negatives and `decimal.MinValue`/`MaxValue` included (PE-D14). A negative base depth is treated like no base (`TIP_RISK`, the safe answer); otherwise the plain comparison applies (a negative height never warns; a positive height over a negative ceiling is `CEILING_EXCEEDED`). If `height − ceiling` would overflow, the ceiling message says "more than 79228162514264337593543950335"" instead of a wrong number.
- **Code review (medium) outcomes, all nits:** (1) a ratio over the limit by less than decimal's 28-digit precision counts as equal; accepted and documented, it needs a 28-digit `maxRatio` to happen. (2) A height or reach over its limit by under 1/32" prints both numbers the same (`72"` vs `72"`); not changed, because inputs snap to steps of 1/16" or coarser, so plan sizes don't land there. (3) A zero or negative base prints `0"` / `-15"` in the message; kept, because Req 3 and AC4 require `TIP_RISK` for a zero base and plans' input ranges keep depth positive. (4) The reach wording is Question 1. (5) Overflowing excess: fixed as above.
- **Excess under 1/16":** a height over the ceiling by less than 1/16" would print "0" too tall", which contradicts the error; it prints "less than 1/16" too tall" instead.
- **Boundary tests proven:** each comparison was mutated in turn and a test failed every time: ceiling `<=`→`<` (`ST06_AC1_ExactlyAtCeilingIsNotAViolation`), reach `<=`→`<` (`ST06_AC2_ExactlyAtReachIsNotAViolation`), ratio `>`→`>=` for bases ≥ 1 (`ST06_AC3_RatioExactlyAtMaxIsNotAViolation` and the 90/30/3 case) and for bases under 1 (the 2/0.5/4 case), zero-base guard `<= 0`→`< 0` (`ST06_AC4_ZeroBaseDepthIsATipRiskWhateverTheHeight`, added after this mutant first survived), and the `≥ 1` split moved to 100 (the no-throw tests catch the overflow).

| AC | Proven by (`SharedRulesTests`) |
|---|---|
| ST-06.AC1 | `ST06_AC1_NoCeilingGivesNoMessage`, `ST06_AC1_TallerThanCeilingIsAnErrorNamingBothHeights`, `ST06_AC1_ExactlyAtCeilingIsNotAViolation` |
| ST-06.AC2 | `ST06_AC2_AboveReachIsAWarningShowingTheHeight`, `ST06_AC2_ExactlyAtReachIsNotAViolation` |
| ST-06.AC3 | `ST06_AC3_TallShallowUnanchoredUnitIsATipRisk`, `ST06_AC3_AnchoredUnitIsNeverATipRisk`, `ST06_AC3_RatioExactlyAtMaxIsNotAViolation` (+ `ST06_Req3_ComparesRatioAgainstMax`, incl. TW-D14's 5 × 6 and 5 × 5) |
| ST-06.AC4 | `ST06_AC4_NoRuleThrowsForNonNegativeInput`, `ST06_AC4_HugeHeightOnTinyBaseIsATipRiskNotAnOverflow`, `ST06_AC4_ZeroBaseDepthIsATipRisk`, `ST06_AC4_ZeroBaseDepthIsATipRiskWhateverTheHeight`, `ST06_AC4_ZeroBaseDepthAnchoredIsFine` |
| Req 4 | `ST06_Req4_CodesAreTheStableStrings` |
| Negative input | `ST06_Negative_*` (4 tests) |

# CR-18: Typed fractions are accepted

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-04) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only. Release [0.4.0](../releases/REL-0.4.0.md). |
| Depends on | none |
| Design refs | EP-Plan-Engine PE-D3, PE-D5; Plan page inputs (typed values) |

## Intent
To let a number input read what a woodworker types ("1 1/2", "3/4", "91 1/2"), so the plan page can send the typed text as it is, because tape measures show fractions, and one reader in the engine is better than a second copy in the browser.

## What changes
- **ST-04** read numbers as decimals only (`0.75`, `.75`, `-1`). It now also reads a whole number plus a fraction (`1 1/2`), a plain fraction (`3/4`), and a negative of either. Decimals read exactly as before. Everything after reading (stepping, clamping, notices) is unchanged.

## Definition of done
This story is complete when typing a fraction in any number input gives the same result as typing its decimal, and anything that isn't a clear number is still refused the way it is today.

## Verified when
1. Configuring the tote wall with gap `1 1/2` gives the same result as gap `1.5`.
2. `3/4` and `0 3/4` read as 0.75; `3/0` and `1/2/3` are refused.
3. Every existing input test passes unchanged.

## Requirements
1. Accepted forms: decimal (as today); `N/D`; `W N/D` with one space; a leading `-` on any. Surrounding spaces are ignored.
2. `D` must not be zero. `N/D` with N ≥ D (`5/4`) is allowed and means 1.25. Anything else (two slashes, a fraction with decimals, `1/2 1`, letters) is refused as a non-number, exactly like today's bad text.
3. Exact decimal result (`1 1/2` = 1.5, `1/3` = 0.333… as far as decimal goes); then the normal snapping to the input's step applies and says so in a notice.
4. The echoed input (what the response returns and the page puts in its address) stays the canonical decimal, as today.
5. One reader: the normalizer's existing number parsing is extended; no second parser elsewhere. Not in this story: fractions in the display (EP-Configurator ST-07), metric.

## Assumptions
- Number inputs go through one parse step (checked: the normalizer calls `InputValues.TryParseNumber`).

## Acceptance criteria
1. **CR-18.AC1** Each of `1 1/2`, `3/4`, `0 3/4`, `5/4`, `-1/2`, `-1 1/2`, ` 1 1/2 ` reads as 1.5, 0.75, 0.75, 1.25, -0.5, -1.5, 1.5.
2. **CR-18.AC2** Each of `3/0`, `1/2/3`, `1 1/2/3`, `1.5/2`, `1/2 1`, `a/b`, `1  1/2` (two spaces) and an empty string is refused as a non-number.
3. **CR-18.AC3** Given TW-GC-01 with gap `1 1/2` instead of `1.5`, the result and echoed inputs are identical to TW-GC-01.
4. **CR-18.AC4** Given gap `1 3/8` (not on the ¼ in step), the value snaps and a notice says so, as for `1.375`.
5. **CR-18.AC5** All existing input and golden-case tests pass unchanged.

## Questions
- (none) The hyphen form (`1-1/2`) is refused for now (decided 2026-12-12, Claude per Robert's delegation).

## Implementation notes
**Built.** `InputValues.TryParseNumber` (the one number reader) now falls back to a fraction reader when the decimal read fails: optional `-`, optional whole number and exactly one space, then `N/D` with plain digits and `D` not zero. The normalizer is unchanged, so stepping, clamping, notices and the echoed decimal behave as before.

**Decisions left open by the story.** `TryParseNumber` now trims its own input (the normalizer already did), so ` 1 1/2 ` reads the same called directly. `- 1/2` and `1-1/2` are refused (the story refuses the hyphen form).

**Not done.** Nothing outstanding.

**Tests** (`tests/Plans.Core.Tests/Inputs/TypedFractionTests.cs`):
- AC1: `CR18_AC1_FractionsReadAsTheirDecimal`
- AC2: `CR18_AC2_NotAClearNumberIsRefusedAsBefore`, `CR18_AC2_EmptyStringIsStillMissing`
- AC3: `CR18_AC3_ToteWallWithTypedGapMatchesTW_GC_01` (TW-GC-01 loaded from `golden-cases.json`)
- AC4: `CR18_AC4_FractionOffTheStepGridSnapsWithANoticeLikeItsDecimal`
- AC5: existing input tests pass unchanged (full run under `run-checks`).

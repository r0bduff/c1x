# ST-02: Units: formatting and snapping

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | none |
| Design refs | design doc §5.2, §5.4; [decisions.md](decisions.md) PE-D3, PE-D4, PE-D5 |

## Intent
To give the engine one way to write lengths and one way to round typed values, so the user always reads measurements like a tape measure (`13 3/8"`) and every typed value lands on a buildable step, because numbers that disagree or land on awkward fractions make plans hard to trust and hard to build.

## Definition of done
This story is complete when the system can turn any decimal inch value into a tape-measure string and snap any typed value onto its input's step grid, matching every units golden case.

## Verified when
1. `13.375` formats as `13 3/8"` and `114` as `114"`.
2. Typing `30.3` into a ¼" input gives `30 1/4"` and says it was snapped.
3. Typing `9` bays when the maximum is 8 gives `8` and says it was clamped.

## Requirements
1. All lengths in `Plans.Core` are `decimal` inches; no `double` or `float` in any calculation path.
2. **Formatter:** a pure function from a decimal inch value to a display string:
   1. Round to the nearest 1/16" with `MidpointRounding.AwayFromZero`.
   2. Reduce the fraction (8/16 → 1/2).
   3. Write `W N/D"` (whole and fraction), `W"` (no fraction) or `N/D"` (no whole part). ASCII double quote as the inch mark. Negative values get a leading `-`.
   4. Rounding that reaches a full inch carries into the whole number (never `1 16/16"`).
3. **Snapper:** a pure function taking a raw decimal and a numeric input definition (min, max, step), returning the normalized value and a notice kind (`None`, `Snapped`, `Clamped`):
   1. Snap to the grid `min + k × step` by rounding `(raw − min) / step` with `MidpointRounding.AwayFromZero`.
   2. Then clamp to `[min, max]`.
   3. Notice is `Clamped` if clamping changed the value, else `Snapped` if snapping changed it, else `None`.
4. Both live together in one units namespace in `Plans.Core` (e.g. `Plans.Core.Units`).
5. Not in this story: input schema types (ST-04), metric.

## Assumptions
- The solution builds and `tests/Plans.Core.Tests` runs in CI (M0 is done).
- PE-D4 (grid anchored at min, midpoint away from zero) and PE-D5 (display style) stand.

## Acceptance criteria
1. **ST-02.AC1** Each `format` case PE-GC-01…13 in [golden-cases.json](golden-cases.json) produces exactly its `expected` string.
2. **ST-02.AC2** Each `snap` case PE-GC-20…30 produces its `expected` value and `notice` kind.
3. **ST-02.AC3** Tests load the golden cases from the JSON file at run time (copied to the test output), not from values duplicated in test code.
4. **ST-02.AC4** `Plans.Core.csproj` still has no package or project references.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

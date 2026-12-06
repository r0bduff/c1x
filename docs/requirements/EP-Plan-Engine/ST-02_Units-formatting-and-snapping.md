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
- **Files:** `src/Plans.Core/Units/InchFormatter.cs` (`InchFormatter.Format`), `src/Plans.Core/Units/StepSnapper.cs` (`StepRange`, `StepSnapper.Snap`, `SnapResult`, `SnapNotice`). Namespace `Plans.Core.Units`.
- **Formatter** splits off the whole inches (`Math.Truncate`, kept as `decimal`) and rounds only the fraction to sixteenths (`AwayFromZero` on the magnitude, which equals away-from-zero on the signed value). 16/16 carries into the whole inch. Nothing is multiplied up, so every decimal formats without overflow, `decimal.MaxValue` included. A value that rounds to zero prints `0"` (no `-0"`).
- **`StepRange` throws** `ArgumentOutOfRangeException` for `Step ≤ 0`, `Min > Max`, `Max` off the grid (`(Max − Min) % Step ≠ 0`), or a range too large for decimal arithmetic: each is a bug in a plan's definition, not user input. ST-04's schema self-check reports these at startup, so the throw is a backstop. Rejecting off-grid `Max` matters: otherwise snapping can return a value that isn't a step, with a false `Clamped` notice.
- **`Snap` caps the raw value at one step beyond each limit** before dividing. Anything further out snaps past the limit and is clamped either way, so results are unchanged; it means an absurd value from a URL (e.g. `decimal.MaxValue`) clamps instead of throwing `OverflowException`. With the construction check above, `Snap` cannot overflow for any valid range.
- **Notice for values just past a limit:** per Req 3.3, `6.1` on a 0–6 ¼" input snaps to `6` and reports `Snapped`, not `Clamped`, because clamping didn't change the snapped value. Raised to Robert as a UX question ("Verified when" #3 reads as if out-of-range input always says clamped); unchanged until he decides.
- **Golden cases** are read at test time from `docs/requirements/EP-Plan-Engine/golden-cases.json`, linked into the test output as `GoldenCases/EP-Plan-Engine.json` (`GoldenCases.Load`). A guard test checks the case counts so a missing file can't pass as an empty theory.
- **Gap found and covered:** every midpoint in PE-GC-07, 22 and 30 rounds to an even number, so those cases also pass under .NET's default banker's rounding. Extra tests at odd midpoints (`0.15625 → 3/16"`, `2.03125 → 2 1/16"`, snapping `0.125` on a ¼" grid → `0.25`) fail under banker's rounding and pass under away-from-zero (checked by swapping the mode). Suggest adding them as golden cases PE-GC-14…16 and PE-GC-31 when requirements Claude next edits the file.
- **AC4** is checked two ways by `ArchitectureTests`: `Plans.Core.csproj` and the shared `Directory.Build.props` (imported by every project) contain no `PackageReference`/`ProjectReference` (an unused reference never reaches the compiled assembly, so this needs the files), and the compiled assembly references only `System.*`. Verified by adding a reference to Core and watching the test fail.

| AC | Proven by |
|---|---|
| ST-02.AC1 | `UnitsGoldenCaseTests.ST02_AC1_FormatsGoldenCase` (one run per PE-GC-01…13) |
| ST-02.AC2 | `UnitsGoldenCaseTests.ST02_AC2_SnapsGoldenCase` (one run per PE-GC-20…30) |
| ST-02.AC3 | `ST02_AC3_GoldenCasesAreLoadedFromTheRequirementsFile` + the JSON link in `Plans.Core.Tests.csproj` |
| ST-02.AC4 | `ArchitectureTests.ST02_AC4_CoreProjectFilesHaveNoPackageOrProjectReferences` (both files) and `ST02_AC4_CoreAssemblyReferencesOnlyTheDotNetRuntime` |

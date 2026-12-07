# ST-03: Plan result model

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | Gate PE-G1 (paper test reviewed; any contract CRs applied) |
| Design refs | design doc §5.3, §5.7; [decisions.md](decisions.md) PE-D6–PE-D9, PE-D14 |

## Intent
To define the one output shape every plan returns (parts with their cuts, hardware, steps and summary), so the user sees the same kind of 3D model, cut list and guide for every plan, because downstream features must never need plan-specific code.

## Definition of done
This story is complete when the system can represent any plan's output (the tote wall's boards and totes, and the organizer's slotted, drilled and clipped plywood panels and drills) in one set of types, and check that any such output is internally consistent.

## Verified when
1. A post standing upright reports its world size as 1½ × 76 × 3½ from its length, width, thickness and orientation.
2. A plywood side with a cord hole and a clipped corner can be described, and a twin side without the hole gets a different part number.
3. The checker flags a result whose step lists a part number that doesn't exist.

## Requirements
1. Immutable types (records) in `Plans.Core` for:
   - **`Vec3`** (decimal X, Y, Z).
   - **`Part`**: `Id` (unique within a result, stable across resizes), `PartNumber`, `Name`, `Role` (`Cut`, `Reference`), `Stock` (stock id or reference object id), `Length`, `Width`, `Thickness` (decimal inches), `Min` (`Vec3`, the minimum corner of the blank in world coordinates), `Orientation`, `Cuts` (list, may be empty), `Appearance`, `Assemble`, `Step`, optional `Group` (id shared by the boxes of one reference object), optional `ContainerHints` (`LipHeight`, `Rim`, `BottomInsetX`, `BottomInsetZ`; visual only).
   - **`Orientation`**: which part dimension (`Length`, `Width`, `Thickness`) runs along world X, Y and Z, each used once. `Part` exposes a computed **`Size`** (`Vec3`, world extent of the blank) and **`FaceAxes`** (the two world axes other than the thickness axis, in X → Y → Z order: these are the part's u and v).
   - **`Cut`** (per PE-D6), placed on the face in (u, v) from the blank's minimum corner:
     - `Hole`: `U`, `V`, `Diameter` (through the thickness).
     - `Slot`: `Edge` (`UMin`, `UMax`, `VMin`, `VMax`, the edge it opens from), `Center` (position along that edge), `Width`, `Length` (from the edge to the far end of the round end).
     - `Clip`: `Corner` (`UMinVMin`, `UMinVMax`, `UMaxVMin`, `UMaxVMax`), `DU`, `DV` (how far the cut runs along u and v from the corner).
   - **`Appearance`** enum: `Lumber`, `LumberTreated`, `Sheet`, `Container`, `ReferenceBody`, `ReferenceAccent`. **`AssembleStyle`** enum: `Grow`, `Drop`, `SlideIn`.
   - **`HardwareItem`**: `Code`, `Name`, `Quantity` (int), `Unit` (`each`, `ft`), optional `Note`.
   - **`AssemblyStep`**: `Number` (1-based), `TitleKey`, `Title`, `PartNumbers`, `HardwareCodes`.
   - **`SummaryValue`**: `Key`, `Label`, `IsHeadline`, and exactly one of a single value (`Value` + `Unit`: `in`, `count`, `sqft`) or a table (`Columns` + `Rows` of cells; numeric cells carry value and unit).
   - **`ValidationMessage`**: `Severity` (`Error`, `Warning`), `Code` (stable UPPER_SNAKE), `InputKey` (nullable), `Message`, `Values` (string → decimal).
   - **`PlanResult`**: `Parts`, `Hardware`, `Steps`, `Summary`.
2. **`PlanResultChecker`** returns a list of problems (empty when valid):
   1. Part ids are unique.
   2. All three blank dimensions are > 0.
   3. Parts sharing a `PartNumber` have equal `Stock`, dimensions, `Role` and `Cuts`; parts with different part numbers differ in at least one of those.
   4. Every part's `Step` exists; every step's `PartNumbers` exist; steps are numbered 1…n without gaps.
   5. Every cut lies within its blank's face (holes and slot round ends inside the face, clip distances no larger than the face).
   6. No `Cut` part has a negative `Min.Y` (reference parts may, e.g. a drill hanging below a wall unit).
   Plan tests call the checker; it is not run in production.
3. Not in this story: the plan interface and pipeline (ST-05), input types (ST-04), API DTOs (ST-08).

## Assumptions
- Gate PE-G1 is cleared and any contract change requests from the paper test are applied to this story first.
- PE-D6 (blanks with cuts), PE-D7 (identity includes cuts) and PE-D8 (appearances, groups) stand.

## Acceptance criteria
1. **ST-03.AC1** A part 76 × 3.5 × 1.5 with orientation {X: Thickness, Y: Length, Z: Width} has `Size` (1.5, 76, 3.5) and face axes (Y, Z). All six orientation permutations are tested.
2. **ST-03.AC2** An orientation using a dimension twice cannot be constructed (exception acceptable: programming error).
3. **ST-03.AC3** A valid result containing lumber parts, a sheet part with a hole, a slot and a clip, and a three-box reference group passes the checker.
4. **ST-03.AC4** For each checker rule 2.1–2.6, a result breaking only that rule returns exactly that problem.
5. **ST-03.AC5** Two parts with identical blanks but different cuts and the same part number fail rule 2.3.
6. **ST-03.AC6** A summary value cannot be both single and table (enforced by construction).

## Questions
Raised by the build agent (2026-12-06). None of them block the story. Each was built to the most conservative reading, noted with the question.

1. **Container hints on a part that isn't a `Container`** (from code review): CR-C only asks the checker to flag hints on a container that isn't upright. Should it also flag `ContainerHints` on, say, a `Lumber` part? *Built:* not flagged, because the requirement doesn't ask for it.
2. **Container hints on a turned container:** a container whose thickness runs along Y, turned in the X–Z plane by CR-A. The hints use world axes (`BottomInsetX`, `BottomInsetZ`), so they would be wrong on a turned tote. Should that be flagged too? *Built:* not flagged, because CR-C names orientation only.
3. **Rule 2.6 for turned parts with a slot flush with an edge** (from code review): CR-A builds the finished outline from clips only. A slot whose side lies on an edge is allowed by rule 2.5, and it also removes a corner. So the checker can reject a turned part that actually clears the floor. *Built:* exactly as CR-A says, clips only. This errs on the strict side: the checker may reject such a part, but it never passes a part that goes below the floor. Accept this, or should slots count too?
4. **CR-B group identity is stricter than written:** CR-B says groups that share a part number need "pairwise-equal dimensions (in output order)". *Built:* each pair of boxes must match on the full rule 2.3 identity: stock, role, dimensions **and cuts**. Also, a part number used by both grouped and ungrouped parts fails rule 2.3. Please confirm.

## Implementation notes
Built on `story/EP-Plan-Engine/ST-03`, **stacked on ST-01** (the paper test). It was built **ahead of Gate PE-G1** with Robert's go-ahead, to the paper test's proposed **CR-A, CR-B and CR-C** (§5–§6). Where a CR changes this story, the build follows the CR. If Robert rejects a CR at the gate, see "Backing out a CR" below.

**Where things are**
- `src/Plans.Core/Results/`:
  - `Geometry.cs`: `Axis`, `PartDimension`, `Vec3`, `FaceAxes`
  - `Orientation.cs`
  - `InPlaneRotation.cs` (CR-A)
  - `Cut.cs`: `Hole`, `Slot`, `Clip`
  - `Part.cs`: `Part`, `PartRole`, `Appearance`, `AssembleStyle`, `ContainerHints`
  - `PlanResult.cs`: `PlanResult`, `HardwareItem`, `AssemblyStep`
  - `SummaryValue.cs`: `SingleSummaryValue`, `TableSummaryValue`, `TextCell`, `NumberCell`
  - `ValidationMessage.cs`
  - `PlanResultChecker.cs`: `Check`, `CheckRule`, `ResultProblem`
  - `Immutable.cs`: an internal helper that copies collections
- `src/Plans.Core/Units/DecimalMath.cs`: the shared decimal square root. CR-A puts it "in the units namespace". It is in its own file, so it can't conflict with ST-02's `Units` files.
- Tests: `tests/Plans.Core.Tests/Results/*` and `tests/Plans.Core.Tests/Units/DecimalMathTests.cs`. `SampleResults.Valid()` builds one valid mixed result: tote wall lumber and a tote, an organizer side with a hole, a slot and a clip, two three-box drills, and a turned brace. Each rule test breaks one thing in a copy of it.

**Decisions left to the builder**
- **Immutability:** every type is a record. Lists and dictionaries are copied when they are set, so a caller can't change a result afterwards. `Orientation`, `InPlaneRotation` and the summary values have get-only properties, so a `with` expression can't get around their checks.
- **Equality:** C# records compare lists by reference, not by contents. So a `Part`, `AssemblyStep`, `PlanResult`, `TableSummaryValue` or `ValidationMessage` is never `==` to a separately built copy with the same values. The checker compares cuts value by value, in any order. This is documented on `PlanResult`. If ST-05 needs to show that a build "regenerates identically", compare the contents (or the serialized JSON), not `==`.
- **Closed kinds:** `SummaryValue`, `Cut` and `SummaryCell` each have an `internal abstract Kind`, so no other assembly can add a new kind. A private constructor alone isn't enough, because a non-sealed record always gets a protected copy constructor. The AC6 test caught this.
- **Construction checks:** `Orientation` (AC2) also rejects enum values that aren't defined. `InPlaneRotation` throws `ArgumentOutOfRangeException` when Run ≤ 0 or Rise = 0 (CR-A AC3). That makes rule 2.8 impossible to break, so it isn't a checker rule.
- **Turned `Size`:** cos and sin are computed from Run and Rise after scaling both by the larger of the two, so very large values can't overflow. The size is exact for a 3-4-5 slope; otherwise it is correct to about 1e-26".
- **`DecimalMath.Sqrt`:** Newton's method starting from max(value, 1) and stopping when a step no longer goes down. It never uses `double`, always gives the same answer, is exact for short perfect squares (25, 15500.25, 240637656.25), and is safe at `decimal.MaxValue`.
- **Rule 2.6 tolerance:** a turned part may compute up to 1e-20" below Y = 0 and still pass. This is `PlanResultChecker.FloorTolerance`, the paper test's M14 tolerance. The lowest corner of the §5.5 brace computes about 1e-26" from 0. Parts that aren't turned are checked exactly. A part turned about Y (thickness along Y) stays level, so its `Min.Y` is used.
- **Rule 2.6 applies to every part (CR-C):** reference parts too. So the AC3 drills sit at Y ≥ 0, as if the organizer were lifted by a mounting height (M3).
- **Rule 2.3:** a part number stands for either one ungrouped part, or one consistent group's boxes in output order (CR-B).
  - Within one number, every unit must match the first.
  - Across numbers, no two numbers' first units may match.
  - Cuts are compared as a set with repeats allowed, so their order doesn't matter.
  - Rotation, `Min`, orientation and appearance are placement, not identity.
- **Rule 2.4:** steps must be numbered exactly 1, 2, … n in list order. Any gap, duplicate or reordering gives one problem.
- **Rule 2.5:** zero-diameter holes, zero-width slots and zero or negative clip distances are reported too. A cut may touch the edge of the face (≤, not <).
- **CR-B group rule:** reported as `CheckRule.GroupConsistency`, because CR-B doesn't give it a number. A broken group is left out of rule 2.3, so one mistake gives one problem.
- **No double reporting:** rule 2.7 skips what rule 2.4 already reports (a missing step, or a part number that no part has). Steps that share a number have their lists pooled for rule 2.7. So each test that breaks one rule gets exactly one problem.
- **`QuantityOf(partNumber)`** on `PlanResult` implements the CR-B count: the number of distinct groups plus the number of ungrouped parts.
- **Table rows** must have one cell per column. Anything else throws `ArgumentException`, because it is a programming error.
- **Out of scope:** CR-A's `rotation` field on the part DTO belongs to ST-08, which isn't built yet. CR-E (text for count and sq ft values) also belongs to ST-08.

**Backing out a CR if Robert rejects it at the gate**
- *CR-A:* delete `InPlaneRotation`, `Part.Rotation`, the turned branch of `Part.Size`, the turned branch of `LowestY`, `OutlinePoints`, and the `CRA_*` tests. `DecimalMath` can stay or go. Parts that aren't turned are unaffected, because `Rotation` is optional and null-safe everywhere.
- *CR-B:* delete `CheckGroups`, treat each grouped part as its own unit in `CheckIdentity`, and delete `QuantityOf` and the `CRB_*` tests.
- *CR-C:* limit `CheckFloor` to `Role == Cut`, then delete `CheckCrossReferences`, `CheckContainerHints`, the slot detail in `SlotProblem`, `TextCell` and the `CRC_*` tests.

**Proving the risky tests can fail.** Each mutation below was made temporarily, the tests were run, and the change was reverted:

| Mutation | Caught by |
|---|---|
| Size of an unturned part swaps Y and Z | ST03_AC1 (6 cases), CRA_AC2 (6 cases) |
| Turned bounding box swaps cos and sin | CRA_AC1, CRA_TurnedPartBoundingBox*, CRA_AC4, CRA_Rule26_* (9 tests) |
| Rule 2.3 compares cut lists by reference | ST03_AC5_EqualCutsInSeparateListsAreTheSamePart, _CutOrderDoesNotMatter, _SameCutsDifferentNumbersFail |
| Rule 2.3 ignores cuts | ST03_AC5_SameBlankDifferentCutsSameNumberFails, ST03_VerifiedWhen2 |
| Turned outline ignores the sign of Rise | CRA_AC4_NegativeRiseLowCornerIsTheOtherEnd |
| Turned floor check uses the bounding box's `Min.Y` | CRA_AC4_ClippingTheLowCornerMakesItPass, CRA_AC4_NegativeRiseLowCornerIsTheOtherEnd |

**Code review (medium)** found 5 issues:
- Fixed test-first:
  - A negative clip distance now gets its own message (`ST03_AC4_Rule25_NegativeClipDistanceIsReportedAsOutsideTheFace`).
  - `ValidationMessage.Values` keeps the caller's key comparer, e.g. case-insensitive keys (`ST03_ValidationValuesKeepTheCallersKeyComparer`).
- Documented: record equality on lists (see Decisions above).
- Raised as Questions 1 and 3: hints on a part that isn't a container, and edge-flush slots in the turned outline. The code comment that claimed rule 2.5 keeps slots off corners was wrong and has been corrected.

**AC / CR → test**

| AC | Test(s) |
|---|---|
| ST-03.AC1 | `PartGeometryTests.ST03_AC1_SizeAndFaceAxesFollowOrientation` (all six orientations) |
| ST-03.AC2 | `PartGeometryTests.ST03_AC2_OrientationUsingADimensionTwiceCannotBeConstructed` |
| ST-03.AC3 | `PlanResultCheckerTests.ST03_AC3_ValidMixedResultPasses` |
| ST-03.AC4 (2.1) | `ST03_AC4_Rule21_DuplicatePartIds` |
| ST-03.AC4 (2.2) | `ST03_AC4_Rule22_DimensionNotPositive` (L, W, T, negative) |
| ST-03.AC4 (2.3) | `ST03_AC4_Rule23_SameNumberDifferentLength`, `_SameNumberDifferentStockOrRole`, `_IdenticalPartsWithDifferentNumbers` |
| ST-03.AC4 (2.4) | `ST03_AC4_Rule24_PartStepDoesNotExist`, `_StepListsAPartNumberThatDoesNotExist` ("Verified when" 3), `_StepsNotNumberedOneToN` |
| ST-03.AC4 (2.5) | `ST03_AC4_Rule25_CutOutsideTheFace` (10 cases), `_NegativeClipDistanceIsReportedAsOutsideTheFace` |
| ST-03.AC4 (2.6) | `ST03_AC4_Rule26_CutPartBelowTheFloor` |
| ST-03.AC5 | `ST03_AC5_SameBlankDifferentCutsSameNumberFails`, `_EqualCutsInSeparateListsAreTheSamePart`, `_CutOrderDoesNotMatter`, `_SameCutsDifferentNumbersFail`; "Verified when" 2: `ST03_VerifiedWhen2_TwinWithoutTheHoleGetsItsOwnNumber` |
| ST-03.AC6 | `ResultModelTests.ST03_AC6_SummaryValueIsSingleOrTableNeverBoth` |
| CR-A AC1 | `PartGeometryTests.CRA_AC1_TurnedPartSizeIsItsBoundingBox` (Rise ±3); also `CRA_TurnedPartBoundingBoxInEachPlane`, `CRA_TurnedPartBoundingBox_PaperTestBraceExample`, `CRA_OnlyTheSlopeRatioMatters` |
| CR-A AC2 | `PartGeometryTests.CRA_AC2_WithoutRotationSizeIsUnchanged` |
| CR-A AC3 | `PartGeometryTests.CRA_AC3_RunMustBePositiveAndRiseNonZero` |
| CR-A AC4 | `CRA_AC4_TurnedPartLowestCornerBelowTheFloorFails`, `CRA_AC4_ClippingTheLowCornerMakesItPass`, `CRA_AC4_NegativeRiseLowCornerIsTheOtherEnd`; also `CRA_Rule26_PaperTestBraceWithPlumbEndsSitsOnTheFloor`, `CRA_Rule26_TurnedFlatPartUsesItsMinY`, `CRA_Rule26_TurnedAboutXUsesTheUAxisForHeight`, `CRA_RotationIsNotPartOfIdentity` |
| CR-A square root | `DecimalMathTests.CRA_Sqrt*` (5 tests) |
| CR-B AC | `CRB_SixThreeBoxDrillsPassAndCountAsSix`, `CRB_GroupMissingItsBatteryFails`; also `CRB_GroupBoxesComparedInOutputOrder`, `CRB_IdenticalGroupsWithDifferentNumbersFail`, `CRB_GroupOnACutPartFails`, `CRB_GroupMembersMustShareStock`, `CRB_GroupMembersMustSharePartNumberAndStep`, `CRB_GroupedAndUngroupedPartsCannotShareANumber`, `CRB_QuantityCountsGroupsOnceAndOtherPartsEach` |
| CR-C AC (2.6 tightened) | `CRC_Rule26_ReferencePartBelowTheFloorFails` |
| CR-C AC (2.7) | `CRC_Rule27_PartNumberNotListedByItsOwnStep`, `_StepListsANumberWithNoPartInThatStep`, `_StepHardwareCodeNotInHardware`, `_APartNumberMayAppearInTwoSteps`, `CRC_StepWithNoPartsIsAllowed` |
| CR-C slots (2.5) | `CRC_Rule25_CutsUpToTheEdgePass`, plus the slot cases in `ST03_AC4_Rule25_CutOutsideTheFace` |
| CR-C hints | `CRC_ContainerHintsOnASidewaysContainerFail` |
| CR-C table cells | `ResultModelTests.CRC_TableCellsAreTextOrNumberWithUnit` |
| Req 1 (immutability, closed kinds) | `ST03_PartCutsAreCopiedOnConstruction`, `ST03_CollectionsAreCopiedSoResultsCannotChange`, `ST03_CutAndCellKindsAreClosed`, `ST03_TableRowMustHaveOneCellPerColumn`, `ST03_ValidationValuesKeepTheCallersKeyComparer` |

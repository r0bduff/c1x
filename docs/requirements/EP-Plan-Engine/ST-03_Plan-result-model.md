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
(none)

## Implementation notes
(filled in by the build agent)

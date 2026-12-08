# CR-11: The result says how big the whole build really is

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, ST-08) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | none |
| Design refs | CR-A turned parts; `PlanResultChecker` rule 2.6 (finished outline); EP-Model-Viewer MV-D11 |

## Intent
To give every configure result the true overall size of the build, measured on the finished parts, so the viewer can frame the model and draw height, width and depth lines that match the summary, because a turned part's box includes the waste cut off its ends and makes the build look bigger than it is.

## What changes
- ST-03 said a result has parts, hardware, steps and summary. Now it also has `Extent`: min and size of the union of every part's finished shape.
- ST-08 said configure returns the result. Now it also returns `extent: { min, size, widthText, heightText, depthText }` (X, Y, Z sizes formatted by the shared inch formatter).

## Definition of done
This story is complete when every configure result returns its overall extent from finished outlines, with formatted text, and the default tote wall's extent matches its summary size.

## Verified when
1. Configuring the default tote wall returns an extent 91½ wide × 84½ tall × 31½ deep, with matching text.
2. A build with no turned parts returns exactly the union of its parts' boxes.
3. The generated TypeScript client has `extent`.

## Requirements
1. Extent of a part: not turned → its box. Turned → the finished outline already used by rule 2.6 (blank corners with clipped corners replaced by the clip end points, turned and placed), through the thickness. Reuse that code; don't copy it.
2. Extent of the result: the union over all parts (cut and reference), computed in `Plans.Core`.
3. API: `extent.min`, `extent.size` (decimal inches) and `widthText` (X), `heightText` (Y), `depthText` (Z) from the shared inch formatter. Invalid results (no parts) have no extent.
4. Not in this story: changing `min`/`size` of parts (they stay bounding boxes), the viewer (EP-Model-Viewer ST-06, ST-09).

## Assumptions
- CR-A turned parts and rule 2.6's outline code are in `Plans.Core` (0.1.0).
- EP-Tote-Wall ST-02 is done for AC1; until then AC1 uses a test result with one brace.

## Acceptance criteria
1. **CR-11.AC1** Given TW-GC-01, when configured, then `extent` is X 0 … 91.5, Y 0 … 84.5, Z 0 … 31.5 within 1/16 in, and its three texts equal the summary's `overallWidth`, `overallHeight` and `overallDepth` texts.
2. **CR-11.AC2** Given a result with no turned parts, then `extent` equals the union of the parts' `min`/`size` exactly.
3. **CR-11.AC3** Given a single turned, clipped part, then `extent` equals its finished outline's bounds (within 1e-20 in), smaller than its `size` box.
4. **CR-11.AC4** Given an invalid result, then the response has no `extent`.

## Questions
(none)

## Implementation notes

**What was built**
- `Plans.Core/Results/PlanExtent.cs`: a small value type, `PlanExtent(Min, Size)`, with `Max` and an internal `Union`.
- `Plans.Core/Results/FinishedOutline.cs`: the finished-outline code that used to live privately in `PlanResultChecker` (rule 2.6), moved here so it is shared. `Corners` is the old `OutlinePoints`, unchanged; `TurnedPoints` turns and places it; `BoundsOf(part)` gives one part's box (the part's own box when not turned, the outline's bounds plus the thickness when turned).
- `PlanResult.Extent` (`PlanExtent?`): the union of `BoundsOf` over every part, cut and reference; `null` with no parts.
- `PlanResultChecker.LowestY` now reads `FinishedOutline.TurnedPoints` instead of its own copy (Req 1: reuse, don't copy). The floor-check tests (CR-A, ST-03 AC4) pass unchanged.
- `Plans.Api`: `ConfigureResponseDto.Extent` (`ExtentDto`: `min`, `size`, `widthText`, `heightText`, `depthText`), always present on the wire and `null` when the outcome is `invalid`. Texts come from the shared `DisplayText.Inches` (X = width, Y = height, Z = depth).

**Left open by the story, my call**
- Thickness side of a turned part: the extent runs from `Min` to `Min + Thickness` on the thickness axis, as `Part.Size` does.
- A slot or hole is ignored when working out the outline, as rule 2.6 already does, so a part's extent can only be a hair larger than the part, never smaller.
- `extent` is a required, nullable field in the OpenAPI document, matching how `rotation` is described. The existing ST-08 test that lists the response's required fields now includes `extent`.

**Not done**
- **AC1 on the real tote wall.** EP-Tote-Wall ST-02 isn't built, so there is no tote wall plan to configure and no `overallWidth`/`overallHeight`/`overallDepth` summary to compare texts with. As the story's Assumptions allow, the AC1 test uses a stand-in rack: a stringer, upright and rail spanning 91 1/2 × 84 1/2 × 31 1/2 plus the paper test's turned back brace. It does not read TW-GC-01 from `golden-cases.json`. When ST-02 lands, a test that configures `tote-wall` with TW-GC-01's inputs and compares the three texts with the summary's is still needed.
- **The generated TypeScript client** isn't in the repo yet (EP-Configurator generates it), so AC3 ("the generated client has `extent`") is proven on the OpenAPI document the client is generated from.
- No `web/` change (the viewer reads `extent` in EP-Model-Viewer ST-06/ST-09).

**Tests** (acceptance criteria are the story's `CR-11.AC1`–`AC4`)
- `Plans.Core.Tests/Results/PlanExtentTests.cs`
  - `CR11_AC1_ARackWithATurnedBackBraceMeasuresItsFinishedSize` (stand-in rack, within 1/16 in)
  - `CR11_AC2_WithNoTurnedPartsTheExtentIsExactlyTheUnionOfTheBoxes`, `CR11_AC2_APartFarFromTheOriginMovesTheMinimumCorner`
  - `CR11_AC3_ATurnedClippedPartMeasuresItsFinishedOutlineNotItsBox` (to 1e-20 in, smaller than its box), plus the unclipped and other-face-plane cases
  - `CR11_AC4_AResultWithNoPartsHasNoExtent`
- `Plans.Api.Tests/ConfigureTests.cs`: `CR11_AC2_TheResponseCarriesTheOverallExtentWithItsText`, `CR11_AC4_AnInvalidResultHasNoExtent`
- `Plans.Api.Tests/OpenApiTests.cs`: `CR11_AC3_TheConfigureResponseSchemaHasExtent`; `ST08_AC8_…` updated for the new required field.

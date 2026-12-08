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
(filled in by the build agent)

# CR-12: The default tote wall's overall size is checked against its summary

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ CR-11) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | EP-Tote-Wall/ST-02 |
| Design refs | CR-11 AC1 and Assumptions; EP-Tote-Wall `golden-cases.json` TW-GC-01; TW-D19 (summary) |

## Intent
To check CR-11.AC1 on the real tote wall once it exists, so the viewer (EP-Model-Viewer) can trust that the overall size it frames and labels is the same size the summary shows, because CR-11 could only prove AC1 on a hand-built stand-in rack (follow-up from #41).

## What changes
- CR-11's Assumptions said AC1 uses a test result with one brace until EP-Tote-Wall ST-02 is done. Now that check is made on the real `tote-wall` plan, configured through the API with TW-GC-01's inputs read from `golden-cases.json`.
- Nothing else changes: the extent's rules (CR-11 Requirements 1–3) stay as they are.

## Definition of done
This change is complete when configuring the default tote wall returns an overall size, and size text, that match the TW-GC-01 golden case and the plan's own summary, proven by a test that reads the golden case from its JSON file.

## Verified when
1. Configuring the default tote wall returns an extent of 91½ wide × 84½ tall × 31½ deep.
2. The extent's width, height and depth texts read the same as the summary's "Wide", "Tall" and "Deep" values.
3. Changing TW-GC-01's overall size in `golden-cases.json` makes the test fail (no numbers copied into test code).

## Requirements
1. An automated test configures `tote-wall` through `POST /api/v1/plans/tote-wall/configure` with TW-GC-01's `inputs`, read from `docs/requirements/EP-Tote-Wall/golden-cases.json`.
2. Expected sizes come from TW-GC-01's `overallWidth`, `overallHeight` and `overallDepth` in that file, never typed into test code.
3. The extent's three texts are compared with the response's own summary texts for `overallWidth`, `overallHeight` and `overallDepth`.
4. Not in this change: any change to how the extent is computed, or to the tote wall generator. If the check fails, the build agent stops and asks (`record-decision`) rather than changing either.

## Assumptions
- EP-Tote-Wall ST-02 (#43) is built: `tote-wall@1` is registered and returns the `overallWidth`, `overallHeight` and `overallDepth` summary values (TW-D19).
- CR-11 is merged: the configure response carries `extent`.

## Acceptance criteria
1. **CR-12.AC1** Given TW-GC-01's inputs from `golden-cases.json`, when `tote-wall` is configured, then `extent.min` is 0, 0, 0 and `extent.size` is TW-GC-01's `overallWidth`, `overallHeight`, `overallDepth` (X, Y, Z), each within 1/16 in.
2. **CR-12.AC2** Given the same response, then `extent.widthText`, `heightText` and `depthText` equal the `text` of the summary values `overallWidth`, `overallHeight` and `overallDepth`.

## Questions
1. Should the same check run over every confirmed `ok` case in `golden-cases.json`, not only TW-GC-01? It would catch a brace or wall-mounted layout whose extent drifts from its summary, at the cost of a larger test. As written, only TW-GC-01 is required.

## Implementation notes
**Built:** two tests in `tests/Plans.Api.Tests/ToteWallApiTests.cs`, no production code changed. Both configure `tote-wall` through `POST /api/v1/plans/tote-wall/configure` with TW-GC-01's inputs and expected sizes read from `golden-cases.json` (via `ToteWallTestKit`), so changing the golden case makes the test fail.

**Decision left open:** AC1's "each within 1/16 in" is applied to the min corner as well as the size (CR-11.AC1 words it the same way). The default rack's extent min comes out about -0.005 in on one axis, because the turned back brace's finished outline reaches a hair past the origin. Exact 0 would fail. The extent code and the generator are untouched (Requirement 4); if Robert wants an exact 0 min, that is a separate change to the extent or the brace.

**Not done:** the Question (run the check over every confirmed `ok` case) is unanswered, so only TW-GC-01 is checked, as written.

**Tests:**
- CR-12.AC1: `CR12_AC1_TheDefaultToteWallExtentIsTheGoldenCasesOverallSizeFromTheOrigin`
- CR-12.AC2: `CR12_AC2_TheDefaultToteWallExtentTextsEqualTheSummarysOverallSizeTexts`

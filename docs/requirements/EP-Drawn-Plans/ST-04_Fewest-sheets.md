# ST-04: A plan can ask for the fewest sheets

| Field | Value |
|---|---|
| Epic | EP-Drawn-Plans |
| Type | Story (adds a layout beside EP-Plan-Engine CR-23's sheet layouts) |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Status | Built first, written after (#566); tracked on the board |
| Depends on | none |
| Design refs | PE-D41 |

## Intent
To let a plan lay its sheet parts out on the fewest sheets, and say where each part lies, so builders don't buy a sheet they don't need and the page, the PDF and the step pictures draw the same layout.

## Definition of done
This story is complete when a plan that asks for `FewestSheets` gets a layout that never takes more sheets than the old one, with every part's place on its sheet.

## Verified when
1. The default file cabinet workbench at version 2 needs two plywood sheets, not three.
2. Its plan page, build page and PDF draw the same sheet layout.
3. Plans that don't ask for it keep their layouts.

## Requirements
1. **`FewestSheets`** rips full lengths first and cuts more parts from what is left beside and after each, or crosscuts first when that saves a sheet.
2. **Every part says where it lies** (`SheetPart.At`).
3. **Never worse.** It never takes more sheets than the plan's existing layout for the same parts.
4. Two halves of a sheet share the saw cut between them.
5. Plans that don't ask keep their layouts.

## Assumptions
- Sheet goods and their layouts exist (EP-Plan-Engine CR-23).

## Acceptance criteria
1. **ST-04.AC1** Given any parts list the tests try, then no part overlaps another or hangs off its sheet, and the layout never takes more sheets than the old one.
2. **ST-04.AC2** Given two halves of a sheet, then they share one saw cut.
3. **ST-04.AC3** Given the default workbench at version 2, then two plywood sheets.
4. **ST-04.AC4** Given a plan that doesn't ask, then its layout is unchanged.

## Questions
(none)

## Implementation notes
Built in #566, before this story was written. Checks: `FewestSheetsTests` (`NoPartOverlapsAnotherOrHangsOffAndItNeverTakesMoreSheets`: AC1; `TwoHalvesOfASheetShareTheSawCut`: AC2), `FileCabinetWorkbenchV2Tests` (AC3), `CrosscutSheetLayoutTests` and `ReleasedPlansTests` (AC4), `sheet-rows.spec.ts` (the page draws `At`).

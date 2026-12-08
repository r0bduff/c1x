# CR-09: Feet as a summary unit

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request → ST-03 (result model), ST-08 (API display text) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | – (ST-03 and ST-08 are Done and released in 0.1.0) |
| Release | [0.3.0](../releases/REL-0.3.0.md), with EP-Tote-Wall |
| Design refs | PE-D9 (summary values); EP-Tote-Wall TW-D19, TW-D28 |

## Intent
To let a plan show a length in whole feet in its summary, so the user sees which board length to buy ("Boards: 8 ft") while they size the build, because DIYers buy lumber by the foot and want to stay on 8 ft boards where they can.

## Definition of done
This change is complete when a plan can return a single summary value in feet and the API shows it as `8 ft`.

## Verified when
1. A summary value of 8 with unit feet comes back from configure with text `8 ft`.
2. A value of 10.5 feet shows `10.5 ft`.
3. Existing summary values (inches, counts, square feet) are unchanged.

## What changes
1. **ST-03:** add `Feet` to `SummaryUnit` (wire name `ft`, already used by hardware units). Allowed on single values and table number cells, like the other units.
2. **ST-08:** display text for feet is the number with at most one decimal place (midpoint away from zero), no trailing `.0`, then ` ft`: `8 ft`, `10.5 ft`. The OpenAPI description lists the new unit.
3. Nothing else changes: no existing value, plan or endpoint behaves differently.

## Assumptions
- `ft` is already the wire name for the hardware unit `Feet`, so clients already know the spelling.

## Acceptance criteria
1. **CR-09.AC1** `SingleSummaryValue("boards", "Boards", false, 8, SummaryUnit.Feet)` serializes with unit `ft` and text `8 ft`.
2. **CR-09.AC2** Text for 10.5 ft is `10.5 ft`; for 10.25 ft is `10.3 ft`; for 12 ft is `12 ft`.
3. **CR-09.AC3** A table number cell in feet gets the same text.
4. **CR-09.AC4** Every existing ST-03 and ST-08 test still passes unchanged.

## Questions
(none — build agents add questions here and set the change request to Blocked)

## Implementation notes
**Built**
- `SummaryUnit.Feet` (`Plans.Core/Results/SummaryValue.cs`), allowed on single values and table number cells like the other units.
- Display text in `Plans.Api/Contracts/DisplayText.cs`: at most one decimal place, midpoint away from zero, then ` ft`.
- The wire name `ft` needed no change: `ApiJson` already maps `Feet` to `ft` for hardware units.

**AC4 exception (Robert, 2026-12-08, on card #39):** one existing expected value changed. `ST08_Req5_NumbersAreNumbersAndEnumsAreStrings` (`tests/Plans.Api.Tests/OpenApiTests.cs`) listed the summary units as `in`, `count`, `sqft`; the list now ends with `ft`, because item 2 of "What changes" requires the API description to list it. No other existing test changed.

**Also changed:** `web/src/app/api/openapi.json` and `schema.ts`, regenerated with `npm run api:generate` (not edited by hand). CI fails when they don't match the API (EP-Model-Viewer/ST-01).

No shipped plan returns feet yet; using it is EP-Tote-Wall's work.

| AC | Proof (`tests/Plans.Api.Tests/FeetSummaryUnitTests.cs` unless named) |
|---|---|
| CR-09.AC1 | `CR09_AC1_SingleValueInFeetSerializesWithUnitFtAndText`, using the same mapping and JSON settings as configure (not a configure call: no plan returns feet) |
| CR-09.AC2 | `CR09_AC2_FeetTextHasAtMostOneDecimalPlace` (10.5, 10.25, 12, 8.0) |
| CR-09.AC3 | `CR09_AC3_TableNumberCellInFeetGetsTheSameText` |
| CR-09.AC4 | The whole existing suite passes, with the one exception above |

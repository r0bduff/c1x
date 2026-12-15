# CR-13: Board lengths read in feet and inches

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request → ST-02 (units formatting), ST-03 (result model), ST-08 (API display text), CR-09 (feet summary unit), CR-11 (overall extent); also EP-Tote-Wall TW-D19 (summary units) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | CR-09, CR-11 and EP-Tote-Wall ST-02 (all in 0.3.0) |
| Release | [0.4.0](../releases/REL-0.4.0.md) |
| Design refs | [decisions.md](decisions.md) PE-D5, PE-D23–PE-D27 |

## Intent
To show how long a board to buy in feet and inches (`8'`, `10' 6"`), while every other length, the build's overall size included, stays in inches (`91 1/2"`, `81 1/2"`), because that is how the finished design writes them (Robert, 2026-12-12: overall sizes in inches, as the design shows).

## What changes
- **ST-02** had one way to write a length: inches with a fraction (`91 1/2"`). Now there are two **length styles** (PE-D23), picked by what the number is for:
  - **Cut:** inches, exactly as ST-02 writes them today. For cut lengths, part sizes, thicknesses and anything you measure to cut.
  - **Size:** feet and inches (PE-D24). For lengths you buy (boards, sheets). Overall sizes stay in the Cut style (PE-D33).
- **CR-09** wrote feet as decimal feet (`10.5 ft`, `10.25` → `10.3 ft`). Now feet are written in the Size style (`10' 6"`, `10' 3"`); whole feet stay `8'` (PE-D25).
- Nothing else changes: no new summary unit, the extent's texts (CR-11) and the tote wall's overall sizes stay in inches (PE-D33).

## Definition of done
This change is complete when the engine can write any length in either style, a plan can say which style a summary value uses, feet summary values read in feet and inches, and every golden case in PE-GC-40…57 passes.

## Verified when
1. `126.25` in the Size style reads `10' 6 1/4"`; `96` reads `8'`.
2. `23 1/2` in the Size style stays `23 1/2"` (under 2 ft).
3. Configuring the default tote wall shows boards `8'`, and its overall size still reads `91 1/2"` wide, `84 1/2"` tall.
4. The tote wall's cut list still reads in inches (`91 1/2"` stringers, `81 1/2"` uprights).

## Requirements
1. **Length styles** live in `Plans.Core.Units` beside ST-02's formatter: one entry point that takes a decimal inch value and a style (`Cut` or `Size`) and returns the text. Cut gives exactly what ST-02's formatter gives today; ST-02's formatter and its golden cases (PE-GC-01…13) are unchanged.
2. **Size style** (PE-D24):
   1. Round the whole value to the nearest 1/16" first (midpoint away from zero, as ST-02), then decide and split. Never write `12"` as the inches part (`11 15/16 + 1/16` carries into the next foot).
   2. Rounded value under 24": write it in the Cut style (`23 1/2"`, `0"`).
   3. Otherwise write feet, an apostrophe, a space, then the inches in the Cut style: `7' 7 1/2"`, `10' 6 1/4"`.
   4. No inches left at all: feet only, `8'` (no `0"`).
   5. Under one inch left: no zero, just the fraction, `7' 1/2"`.
   6. ASCII apostrophe `'` for feet and ASCII `"` for inches (PE-D5). Negative values get a leading `-` and use the magnitude for the 24" rule.
3. **Summary units** (ST-03, ST-08): `Feet` (`ft`, CR-09): the value stays in feet; its text becomes the Size style of `value × 12` (`8` → `8'`, `10.5` → `10' 6"`). The decimal feet text is gone. `in` is unchanged (Cut style). No new unit is added. The OpenAPI description says how each length unit is written.
4. **Extent** (CR-11) and the tote wall's `overallWidth`, `overallHeight`, `overallDepth` (TW-D19) are unchanged: inches, Cut style (PE-D33).
5. (Removed 2026-12-12: overall sizes stay in inches.)
6. Not in this change: how the web app draws fractions (PE-D26, a front-end change request), material and stock names (PE-D27), metric, the cut list's own format.

## Assumptions
- CR-09, CR-11, CR-12 and EP-Tote-Wall ST-02 are merged (0.3.0).
- No golden case in EP-Tote-Wall holds a display string, so none of its expected values change (checked 2026-12-08).
- No page built in 0.3.0 depends on the old `10.5 ft` form (only whole board lengths reached it).

## Acceptance criteria
1. **CR-13.AC1** Each `formatSize` case PE-GC-40…53 in [golden-cases.json](golden-cases.json) produces exactly its `expected` string in the Size style.
2. **CR-13.AC2** Each `format` case PE-GC-01…13 still produces its `expected` string in the Cut style, unchanged.
3. **CR-13.AC3** Each `feetText` case PE-GC-54…57: a summary value in `ft` with that value gets exactly that text.
4. **CR-13.AC4** The OpenAPI description says how `in` and `ft` are written; there is no `ftin` unit.
5. **CR-13.AC5** Given TW-GC-01, when `tote-wall` is configured, then `boardLength` reads `8'`; `overallWidth`, `overallHeight`, `overallDepth` and the extent's texts are unchanged (`91 1/2"`, `84 1/2"`, `31 1/2"`), and every `railHeights` cell and every part length is still in inches.
6. **CR-13.AC6** Golden cases are loaded from the JSON file (ST-02.AC3), and `Plans.Core.csproj` still has no references (ST-02.AC4).
7. **CR-13.AC7** Every other existing test passes unchanged, except tests whose expected text CR-09.AC2 set (decimal feet). Each changed test is listed in the implementation notes with old and new expected values.

## Questions
(none — build agents add questions here and set the change request to Blocked)

## Implementation notes
**Built**
- `Plans.Core.Units`: `LengthStyle { Cut, Size }` and one entry point `InchFormatter.Format(decimal inches, LengthStyle style)`. Cut calls ST-02's `Format(decimal)` unchanged. Size rounds the magnitude to 1/16" the same way (fraction only, so it can't overflow), stays in Cut style under 24", otherwise writes `<feet>'` plus the remainder in Cut style when there is one (Req 2.1–2.6).
- `Plans.Api` `DisplayText.For(value, Feet)` is now `Format(value × 12, Size)`; the value stays in feet. `in`, `count`, `sqft` unchanged. Extent and part texts still go through the Cut formatter (Req 4).
- OpenAPI: the `text` property of a single summary value and of a number cell carries a description of how each unit is written (`DisplayText.SummaryTextDescription`). The `SummaryUnit` enum is unchanged (`in`, `count`, `sqft`, `ft`).

**Decisions the CR left open**
- The OpenAPI description sits on the `text` properties (Api layer), not on the Core enum, because it describes the display text, which the Api writes.
- `GoldenCases` in `Plans.Core.Tests` is now public so the Api tests load PE-GC-54…57 from the same file instead of copying it.
- Re-recorded the tote wall fixtures (`web/src/testing/fixtures/`, the endpoint's own answers, per `ToteWallFixtureTests`) and regenerated the API client (`web/src/app/api/`). The 0.3.0 page test `web/e2e/plan.spec.ts` (EP-Plan-Page/ST-01.AC1) expected the summary line to end `8 ft Boards`, CR-09's feet text, so it now expects `8' Boards`. No other web code changed.

**Not done**
- The tote wall's check message for treated boards still writes a board as `16 ft` (`ToteWallV1.FormatBoard`). It's a check message, not a summary value, and changing it would change `ToteWallValidationTests` (AC7); left for follow-up card #241.

**Tests per AC**
- AC1: `UnitsGoldenCaseTests.CR13_AC1_SizeStyleFormatsGoldenCase` (PE-GC-40…53).
- AC2: `UnitsGoldenCaseTests.CR13_AC2_CutStyleFormatsGoldenCaseExactlyAsBefore` (PE-GC-01…13 through the new entry point, equal to ST-02's formatter); `ST02_AC1_FormatsGoldenCase` unchanged.
- AC3: `FeetSummaryUnitTests.CR13_AC3_FeetSummaryValueGetsGoldenCaseText` (PE-GC-54…57, value stays in feet).
- AC4: `OpenApiTests.CR13_AC4_SummaryTextSaysHowInchesAndFeetAreWritten_AndThereIsNoFtinUnit`.
- AC5: `ToteWallApiTests.CR13_AC5_TheDefaultToteWallsBoardsReadInFeet_EveryOtherLengthStaysInInches` (TW-GC-01 through the real endpoint).
- AC6: `UnitsGoldenCaseTests.CR13_AC6_SizeAndFeetGoldenCasesAreLoadedFromTheRequirementsFile`; `ArchitectureTests.ST02_AC4_*` unchanged.
- AC7: the full suite passes. Changed tests (old → new expected):
  - `FeetSummaryUnitTests.CR09_AC1_…`: `8 ft` → `8'`.
  - `FeetSummaryUnitTests.CR09_AC2_FeetTextHasAtMostOneDecimalPlace`, renamed `CR09_AC2_FeetTextIsFeetAndInches`: `10.5` `10.5 ft` → `10' 6"`; `10.25` `10.3 ft` → `10' 3"`; `12` `12 ft` → `12'`; `8.0` `8 ft` → `8'`.
  - `FeetSummaryUnitTests.CR09_AC3_…`: `10.3 ft` → `10' 3"`.
  - `web/e2e/plan.spec.ts` ST01_AC1: `… 8 ft Boards` → `… 8' Boards`.

# CR-13: Big sizes and board lengths read in feet and inches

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
To show how big a build is and how long a board to buy in feet and inches (`7' 7 1/2"`, `8'`), while cut lengths stay in inches (`81 1/2"`), so each number reads the way a woodworker uses it: you cut from a cut list in inches, and you buy lumber and check a room in feet.

## What changes
- **ST-02** had one way to write a length: inches with a fraction (`91 1/2"`). Now there are two **length styles** (PE-D23), picked by what the number is for:
  - **Cut:** inches, exactly as ST-02 writes them today. For cut lengths, part sizes, thicknesses and anything you measure to cut.
  - **Size:** feet and inches (PE-D24). For the overall size of a build (width, height, depth, room fit) and for lengths you buy (boards, sheets).
- **CR-09** wrote feet as decimal feet (`10.5 ft`, `10.25` → `10.3 ft`). Now feet are written in the Size style (`10' 6"`, `10' 3"`); whole feet stay `8'` (PE-D25).
- **ST-03 / ST-08** had summary units `in`, `count`, `sqft`, `ft`. Now there is also `ftin`: a length in inches shown in the Size style.
- **CR-11** formatted the extent's texts in inches. Now they use the Size style (`7' 7 1/2"`).
- **EP-Tote-Wall (TW-D19)**: `overallWidth`, `overallHeight` and `overallDepth` move from unit `in` to `ftin`, so they still equal the extent's texts (CR-12.AC2). `railHeights` stays in inches: rail tops are measured and marked when cutting.

## Definition of done
This change is complete when the engine can write any length in either style, a plan can say which style a summary value uses, the extent and the tote wall's overall size come back in feet and inches, and every golden case in PE-GC-40…57 passes.

## Verified when
1. `126.25` in the Size style reads `10' 6 1/4"`; `96` reads `8'`.
2. `23 1/2` in the Size style stays `23 1/2"` (under 2 ft).
3. Configuring the default tote wall shows `7' 7 1/2"` wide, `7' 0 1/2"` tall, `2' 7 1/2"` deep, and boards `8'`.
4. The tote wall's cut list still reads in inches (`91 1/2"` stringers, `81 1/2"` uprights).

## Requirements
1. **Length styles** live in `Plans.Core.Units` beside ST-02's formatter: one entry point that takes a decimal inch value and a style (`Cut` or `Size`) and returns the text. Cut gives exactly what ST-02's formatter gives today; ST-02's formatter and its golden cases (PE-GC-01…13) are unchanged.
2. **Size style** (PE-D24):
   1. Round the whole value to the nearest 1/16" first (midpoint away from zero, as ST-02), then decide and split. Never write `12"` as the inches part (`11 15/16 + 1/16` carries into the next foot).
   2. Rounded value under 24": write it in the Cut style (`23 1/2"`, `0"`).
   3. Otherwise write feet, an apostrophe, a space, then the inches in the Cut style: `7' 7 1/2"`, `10' 6 1/4"`.
   4. No inches left at all: feet only, `8'` (no `0"`).
   5. Under one inch left: keep the zero, `7' 0 1/2"`, so it can't be misread as 7½ ft.
   6. ASCII apostrophe `'` for feet and ASCII `"` for inches (PE-D5). Negative values get a leading `-` and use the magnitude for the 24" rule.
3. **Summary units** (ST-03, ST-08):
   1. Add `FeetAndInches`, wire name `ftin`, allowed wherever `in` is. Its value is decimal inches; its text is the Size style.
   2. `Feet` (`ft`, CR-09): the value stays in feet; its text becomes the Size style of `value × 12` (`8` → `8'`, `10.5` → `10' 6"`). The decimal feet text is gone.
   3. `in` is unchanged (Cut style). The OpenAPI description lists `ftin` and says how each length unit is written.
4. **Extent** (CR-11): `widthText`, `heightText` and `depthText` use the Size style. `min` and `size` are unchanged.
5. **Tote wall** (TW-D19): `overallWidth`, `overallHeight` and `overallDepth` use `ftin`. Their values (decimal inches) don't change. Nothing else in the tote wall changes.
6. Not in this change: how the web app draws fractions (PE-D26, a front-end change request), material and stock names (PE-D27), metric, the cut list's own format.

## Assumptions
- CR-09, CR-11, CR-12 and EP-Tote-Wall ST-02 are merged (0.3.0).
- No golden case in EP-Tote-Wall holds a display string, so none of its expected values change (checked 2026-12-08).
- No page built in 0.3.0 depends on the old `10.5 ft` form (only whole board lengths reached it).

## Acceptance criteria
1. **CR-13.AC1** Each `formatSize` case PE-GC-40…53 in [golden-cases.json](golden-cases.json) produces exactly its `expected` string in the Size style.
2. **CR-13.AC2** Each `format` case PE-GC-01…13 still produces its `expected` string in the Cut style, unchanged.
3. **CR-13.AC3** Each `feetText` case PE-GC-54…57: a summary value in `ft` with that value gets exactly that text.
4. **CR-13.AC4** A single summary value and a table number cell in `ftin` serialize with unit `ftin` and the Size-style text (e.g. `91.5` → `7' 7 1/2"`); the OpenAPI description lists `ftin`.
5. **CR-13.AC5** Given TW-GC-01, when `tote-wall` is configured, then `overallWidth`, `overallHeight`, `overallDepth` have unit `ftin` and texts `7' 7 1/2"`, `7' 0 1/2"`, `2' 7 1/2"`; `boardLength` reads `8'`; `extent`'s three texts equal those (CR-12.AC2 still holds); and every `railHeights` cell and every part length is still in inches.
6. **CR-13.AC6** Golden cases are loaded from the JSON file (ST-02.AC3), and `Plans.Core.csproj` still has no references (ST-02.AC4).
7. **CR-13.AC7** Every other existing test passes unchanged, except tests whose expected text CR-09.AC2 and CR-11 set (decimal feet; inch extent texts). Each changed test is listed in the implementation notes with old and new expected values.

## Questions
(none — build agents add questions here and set the change request to Blocked)

## Implementation notes
(filled in by the build agent)

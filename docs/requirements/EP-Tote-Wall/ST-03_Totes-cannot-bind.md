# ST-03: Rail spacing that keeps every tote from binding

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-01, ST-02 |
| Design refs | [decisions.md](decisions.md) TW-D6, TW-D7, TW-D13, TW-D14, TW-D20 (amended 2026-12-08), TW-D29 |

## Intent
To work out the space between the rails from how far a tote's rim sticks out past its body, so the user can build a rack for their own tote that it slides into without binding and hangs from safely, because a custom tote with a narrow rim would jam between rails spaced for the Greenmade, and the user can't fix that by hand: they don't choose the rail spacing.

## Definition of done
This story is complete when the system asks for a custom tote's rim overhang, spaces the rails so the tote body clears them and the rim clears the uprights, and blocks a tote whose rim is too narrow to hang safely.

## Verified when
1. `GET /api/v1/plans/tote-wall` shows a "Rim overhang" input under the custom tote measurements, default 1¼.
2. The default rack (TW-GC-01) and every existing golden case come out exactly as before.
3. A custom tote with a 1" overhang gives a 93½" wide 4 × 5 rack (TW-GC-19); one with a ¾" overhang is blocked (TW-GC-18).

## Requirements
1. **New input** (TW-D13): `customRimOverhang`, group Tote, label "Rim overhang", help "How far the lip sticks out past the side of the tote, measured just below the lip.", number ½–2, step 1/16, default 1¼, `visibleWhen tote=custom`, after `customLipHeight`.
2. **Tote resolution:** the overhang `ov` is `customRimOverhang` for a custom tote and the catalog tote's rim thickness (`ToteSpec`, 1¼ for `greenmade-27`) otherwise. It replaces the fixed 1¼ custom rim thickness, including the tote's container hint (TW-D20).
3. **Bay opening** (TW-D6, amended): body width `bw = r − 2·ov`; `o = max(r + ¾, bw + ¼ + 2T)`. The rim always has at least ⅜" to each upright and the body at least ⅛" to each rail; rails stay against the uprights. Every formula that uses `o` (pitch, width, rail and tote positions, braces) uses this one, through the shared tote wall geometry helper, so validation and generation agree.
4. **New error** (TW-D14 rule 1b, TW-D29): for a custom tote, lip overlap on each rail `(r − (o − 2T)) / 2` below ¾" → error `TOTE_RIM_TOO_NARROW`, key `customRimOverhang`, message "This tote's rim is too narrow to hang safely on the rails." Runs right after `TOTE_LIP_INVALID`; when either fires, skip the remaining checks.
5. Not in this story: a body-width input, tapered-body checks, catalog totes other than `greenmade-27`, any `web/` change.

## Assumptions
- ST-01 and ST-02 are done: the plan validates and generates, and the geometry helper exists.
- Robert confirmed TW-D29 and golden cases TW-GC-18 and TW-GC-19 (2026-12-08).
- Catalog totes store their rim overhang as rim thickness (Greenmade 1¼, already seeded); no data change.

## Acceptance criteria
1. **ST-03.AC1** Given the plan schema, when it is read, then `customRimOverhang` appears with the label, help, range, step, default and `visibleWhen` in Req 1, and the schema passes the EP-Plan-Engine ST-04 self-check.
2. **ST-03.AC2** Given TW-GC-01 to TW-GC-17, when each is configured, then every expected value still matches exactly (no golden-case change).
3. **ST-03.AC3** Given TW-GC-18, when it is configured, then the outcome is `invalid` with exactly `TOTE_RIM_TOO_NARROW` on `customRimOverhang`.
4. **ST-03.AC4** Given TW-GC-19, when it is configured, then every expected value (summary, cut list, hardware, steps, braces, validation) matches exactly.
5. **ST-03.AC5** Given TW-GC-19, when the result is generated, then each tote's body (rim width − 2 × overhang) has ⅛" or more to each rail and its rim has ⅜" or more to each upright, and the lip overlaps each rail by ⅞".
6. **ST-03.AC6** Given `tote=greenmade-27` and a `customRimOverhang` in the request, when configured, then it is absent from the normalized inputs and the output equals TW-GC-01's.
7. **ST-03.AC7** Given TW-GC-19, when the result is generated, then the totes' container hint carries rim 1 (the overhang), not 1¼.

## Questions
(none)

## Implementation notes

**What was built** (all in `Plans.Core` and its tests; nothing in `web/`):
- `ToteWallInputs`: new `customRimOverhang` input exactly as Req 1 words it, order 45 (after `customLipHeight`, before `ripRails`).
- `ToteWallGeometry`: one shared `BayOpeningFor(tote, T)` (Req 3) used by the geometry's `BayOpening`, so pitch, width, rails, totes and braces all follow it; `LipOverlapFor(tote, T)` for the lip overlap; constants `BodyClearance` (⅛) and `MinLipOverlap` (¾). `ResolveTote` now gives a custom tote's `RimThickness` the overhang, which replaces the fixed 1¼ and flows into the container hint (Req 2).
- `ToteWallV1.Validate`: for a custom tote, `TOTE_LIP_INVALID` then `TOTE_RIM_TOO_NARROW` (key `customRimOverhang`, the message from Req 4, with the overhang and overlap in `Values`); if either fires the other checks are skipped.

**Decisions the story left open:**
- If a custom tote has both a bad lip and a narrow rim, both errors are returned (lip first), because Req 4 says the check "runs right after" the lip check and skips only the *remaining* checks. No golden case covers both together.
- The lip overlap works out to `min(1⅛, overhang − ⅛)` for any rim width, so the error fires exactly when the overhang is under ⅞" (⅞" is allowed, 13/16" is not).
- `ToteWallTestKit.Cases()` no longer filters out `customRimOverhang` cases: the existing ST-01/ST-02 theories now cover TW-GC-18 and TW-GC-19 too, and their expected counts were updated (19 cases, 14 buildable). The API test's exact input list gained the new input.

**Not done:** nothing from the story is left out. No golden-case values, decisions or requirement text were changed.

**Tests** (`ToteWallRimOverhangTests.cs` unless noted):
- AC1: `ST03_AC1_TheSchemaAsksForTheRimOverhang…` (schema, self-check, catalog registration), and the API's `ST01_AC2_TheDescriptionHasEveryInput…` (`ToteWallApiTests.cs`) for `GET /api/v1/plans/tote-wall`.
- AC2: `ST03_AC2_TheExistingGoldenCasesStillComeOutExactlyAsBefore` (TW-GC-01 to 17), `ST03_AC2_TheGreenmadeOpeningIsStill21Inches`, plus the existing golden-case theories in `ToteWallValidationTests`, `ToteWallGeneratorTests`, `ToteWallGeometryTests`.
- AC3: `ST03_AC3_ATotesWithAThreeQuarterInchOverhang…` (TW-GC-18), the boundary theory (⅞", 13/16", ½", 2) and `ST03_AC3_TheErrorStopsTheOtherChecks…`.
- AC4: `ST03_AC4_TheOverhangOfOneInchGivesTheGoldenRack` (TW-GC-19: summary, cut list, hardware, steps, validation, braces from the JSON), plus the same case in the existing theories.
- AC5: `ST03_AC5_EveryToteBodyClearsItsRails…` (TW-GC-19, all 20 totes, ⅞" overlap) and a theory over overhangs ⅞" to 2" for the clearances.
- AC6: `ST03_AC6_ACatalogToteIgnoresAnOverhangInTheRequest`.
- AC7: `ST03_AC7_TheTotesContainerHintCarriesTheOverhang…` (rim 1) and the default-custom case (rim 1¼).

# ST-01: Tote wall inputs and validation

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | EP-Plan-Engine (all stories), Gate TW-G1 |
| Design refs | [decisions.md](decisions.md) TW-D2–TW-D4, TW-D6, TW-D9, TW-D10, TW-D12–TW-D14, TW-D17, TW-D22, TW-D24–TW-D26; platform design doc §5.1–5.2 |

## Intent
To put the first real plan on the engine with its inputs and safety checks, so the user can size a free-standing tote rack to their totes, room and tools and be stopped before an unbuildable or unsafe design, because the generator (ST-02) must only ever see inputs that make a buildable rack.

## Definition of done
This story is complete when the system lists `tote-wall` v1, describes its inputs and tote options, and returns the right errors, warnings and notices for every golden case through the configure endpoint.

## Verified when
1. `GET /api/v1/plans/tote-wall` shows bays, rows, gap, tote (Greenmade 27 gal or custom), the two build choices (rip rails, treated bottom), mounting (free-standing or wall) and an optional ceiling height.
2. Configuring the default 4 × 5 under a 72" ceiling returns `invalid` with the ceiling error.
3. Configuring 5 × 6 free-standing returns the reach and tip-over warnings; wall-mounted, only the reach warning.

## Requirements
1. Create the plan in its own folder in `Plans.Core` (e.g. `Plans.Core/Plans/ToteWall/`). No tote-wall code anywhere else except its registration line and tests.
2. **Identity:** id `tote-wall`, version 1, name "Tote Wall", status `Live`, access `Free`, category "Storage".
3. **Stock ids:** `2x4`, `2x4-treated`. Read 2x4 thickness, width and longest available length from the stock spec, never hard-coded.
4. **Schema** exactly as TW-D12 and TW-D13 (`mounting` options: `freestanding` "Free-standing, braced", `wall` "Screwed to the wall") (keys, groups, types, labels, ranges, steps, defaults, optional, `visibleWhen tote=custom` on the four custom inputs). Labels and help text:

   | Key | Label | Help |
   |---|---|---|
   | `bays` | Bays | |
   | `rows` | Rows | |
   | `gap` | Gap | Clear space above the bottom stringer, between totes and under the top stringer. |
   | `tote` | Tote | |
   | `ripRails` | Rip rails on a table saw | Turn off if you don't have a table saw: each rail is a whole 2x4 on edge instead. Uses twice the rail lumber. |
   | `treatedBottom` | Pressure-treated bottom stringers | Recommended for garage and basement floors, where concrete holds moisture. |
   | `mounting` | Mounting | Free-standing racks get a diagonal brace across the back. Screw the rack to the wall instead if it's tall, or you'd rather not brace it. |
   | `ceilingHeight` | Ceiling height | |
   | `customRimWidth`, `customDepth`, `customHeight`, `customLipHeight` | Rim width, Depth, Height with lid, Bottom to underside of lip | Measure your own tote. |
5. **Tote resolution:** when `tote` is a catalog id, use the `ToteSpec` from `ReferenceValues`; when `custom`, build the equivalent values from the four custom inputs (rim thickness 1.25 for display only, TW-D13).
6. **Validate** returns, in this order, every message that applies (TW-D14), computing sizes with the formulas in TW-D2, TW-D6, TW-D9 and TW-D10:
   1. `TOTE_LIP_INVALID` error when custom and `customLipHeight ≥ customHeight`. If this fires, skip the remaining checks (sizes would be meaningless).
   2. `STRINGER_TOO_LONG` error when overall width > the longest length available for **every** stock the stringers use: `2x4`, plus `2x4-treated` when `treatedBottom` is on (today both are 192; if their lengths ever differ, the shorter one limits). Message: the rack is wider than the longest board (16 ft), so build two racks side by side (TW-D14, TW-D28).
   3. Shared `CEILING_EXCEEDED` (EP-Plan-Engine ST-06 `CheckCeiling`): overall height vs `ceilingHeight`.
   4. Shared `REACH_HIGH` (`CheckReach`): top row's rail top vs 72, label "Top row rail", key `rows`.
   5. Shared `TIP_RISK` (`CheckTipOver`): overall height, base depth `d`, max ratio 3, **anchored when `mounting` is `wall`** (so it fires only free-standing), key `rows`. Its message recommends screwing the rack to the wall (TW-D4).
7. Keep the formulas in one internal helper (e.g. `ToteWallGeometry`) that ST-02 reuses, so validation and generation can never disagree. It includes the brace sections and brace length (TW-D24, TW-D26), using EP-Plan-Engine's decimal square root, with the longest `2x4` length read from the stock spec. Braces never fail validation; they split into more sections instead. If even 1-bay sections can't fit (impossible within the input ranges), throw: it is a programming error, not a user message.
8. Register the plan in `AddPlans()`. `Generate` may throw `NotImplementedException` until ST-02.
9. Not in this story: parts, hardware, steps, summary (ST-02); any `web/` change.

## Assumptions
- Every EP-Plan-Engine story is done and released (contract, normalizer, rules library, reference data with `greenmade-27`, `2x4` and `2x4-treated`, endpoints).
- Gate TW-G1 passed (2026-12-06) and, after the brace reopening, again: every decision and golden case is confirmed.
- The free-standing design in `prototypes/tote-wall-model/` is the design to build.

## Acceptance criteria
1. **ST-01.AC1** `GET /api/v1/plans` lists `tote-wall` v1, Live, Free, "Storage".
2. **ST-01.AC2** `GET /api/v1/plans/tote-wall` returns the schema per TW-D12/TW-D13 and the `totes` catalog containing `greenmade-27` (verified).
3. **ST-01.AC3** For every golden case, the validation messages from configure match `expected.validation` (severity, code, inputKey), and `outcome` matches for the invalid cases TW-GC-04, TW-GC-08 and TW-GC-10.
4. **ST-01.AC4** TW-GC-07 produces the expected `snapped` notice on `gap`.
5. **ST-01.AC5** With `tote=greenmade-27`, custom inputs sent in the request do not appear in the normalized inputs.
6. **ST-01.AC6** The schema passes the EP-Plan-Engine ST-04 self-check (registration succeeds at startup).
7. **ST-01.AC7** With no `ripRails`, `treatedBottom` or `mounting` sent, they normalize to `true`, `true` and `freestanding`.
8. **ST-01.AC8** TW-GC-14 (5 × 6 wall-mounted) returns no `TIP_RISK`; TW-GC-09 (the same rack free-standing) does.

## Questions
(none)

## Implementation notes

**Built** (all in `src/Plans.Core/Plans/ToteWall/`, plus one registration line in `AddPlans()`):
- `ToteWallV1`: the plan. Identity, `StockIds` (`2x4`, `2x4-treated`), `Validate` (the five checks in TW-D14 order; a bad custom lip returns alone) and a `Generate` that throws `NotImplementedException` until ST-02.
- `ToteWallInputs`: the schema (TW-D12/TW-D13) with the labels and help text from Req 4, plus the input keys.
- `ToteWallGeometry`: the one helper both validation and ST-02 use (Req 7): tote resolution (catalog, or built from the four custom inputs), bay opening `o = r + ¾`, pitch, widths, rail tops, heights, depths, the longest board the stringers share, and the brace sections and lengths (TW-D24, TW-D26). Braces are worked out on first use, so validation can measure a rack too wide to build without trying to brace it.

**Decisions the story left open**
- **`TOTE_RIM_TOO_NARROW`, `customRimOverhang` and the amended bay formula are not here.** TW-D6, TW-D13 and TW-D14 were amended on 2026-12-08 for ST-03, which owns them (ST-03 Req 1–4). This story uses `o = r + ¾` and four custom inputs, as its own text says. TW-GC-18 and TW-GC-19 send `customRimOverhang`, so the tests skip them (ST-03.AC3/AC4 cover them). TW-GC-06, 08 and 15 come out the same under either formula.
- **Why validation tests don't call `Generate`.** For a buildable rack `Configure` would reach `Generate`, which throws until ST-02. The tests run the real plan through the real engine with a stand-in `Generate` that returns an empty result (`ToteWallTestKit`), so outcome, messages, notices and normalized inputs are all checked end to end.
- **Until ST-02, configuring a buildable rack over HTTP returns a 500 error** (Req 8 allows the `NotImplementedException`). Invalid racks (TW-GC-04, 08, 10) return normally. So Verified-when 3 (5 × 6 warnings) is proven through the engine (ST01_AC8), not over HTTP.
- `ApiFactory` (tests) now removes the plans `AddPlans()` registers unless a test sets `KeepRegisteredPlans`, because the real `tote-wall` registration would otherwise appear in every existing API test's plan list. The new API tests set it, which also proves the registration line.
- Limit text: the longest board is shown as "16 ft" when it is a whole number of feet.

**Not done:** parts, hardware, steps, summary (ST-02); any `web/` change; the brace cut angles and end cuts (ST-02).

**Tests that prove each AC** (`tests/Plans.Core.Tests/ToteWall/`, `tests/Plans.Api.Tests/ToteWallApiTests.cs`):
- AC1: `ST01_AC1_ThePlanListShowsToteWallAsALiveFreeStoragePlan` (API, with the real registration).
- AC2: `ST01_AC2_TheDescriptionHasEveryInputAndTheVerifiedGreenmade` (API); `ST01_Req4_*` check the schema and help text.
- AC3: `ST01_AC3_ConfigureReturnsTheExpectedOutcomeAndMessages` and `…ExpectedNotices`, one run per golden case TW-GC-01–17, loaded from `golden-cases.json`; `ST01_AC3_TheThreeInvalidCasesAreBlocked`; and an API test for TW-GC-04.
- AC4: `ST01_AC4_AGapOfOnePointSixSnapsToOneAndAHalfWithANotice`.
- AC5: `ST01_AC5_ACatalogToteIgnoresCustomMeasurementsInTheRequest`.
- AC6: `ST01_AC6_TheSchemaPassesTheSelfCheckAndTheCatalogAcceptsThePlan`.
- AC7: `ST01_AC7_BuildChoicesDefaultToRippedTreatedAndFreeStanding`.
- AC8: `ST01_AC8_TheSameTallRackIsOnlyATipRiskWhenFreeStanding`.
- Req 7 (geometry): `ToteWallGeometryTests` compare rail tops, widths, heights, depths, upright lengths and brace bays and lengths with the golden cases.

**Check receipt:** all seven configured checks passed on the final commit. One flaky result: `RateLimitTests.ST08_Req4_ANonPositiveSettingStopsStartUp` failed once in the first full test run and passed on every rerun; it doesn't touch this story's code, and its cause is unknown.

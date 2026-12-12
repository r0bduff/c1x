# CR-07: The tote wall reports its checks

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Change request (→ ST-01) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only. Release [0.4.0](../releases/REL-0.4.0.md). |
| Depends on | EP-Plan-Engine/CR-16 (it returns the check list and calls the shared passing checks CR-16 adds) |
| Design refs | EP-Tote-Wall TW-D6, TW-D14, TW-D29; design artifact, Plan page "Checks" |

## Intent
To have the tote wall report its five checks every time, so the plan page can tell a person their rack's totes slide out, the lids lift, the top row is in reach, it won't tip and it fits their ceiling, because today they only hear about it when something is wrong.

## What changes
- **ST-01 / TW-D14** listed five rules that produced errors and warnings only. The plan now also reports each as a passed check, in a fixed order. Errors, warnings and codes don't change, **except the ceiling rule**: it is now a warning, not a blocking error, and flags a rack that reaches the max height as well as one over it (Robert, 2026-12-12). TW-GC-04 (ceiling 72) therefore changes from `invalid` to `ok` with the `CEILING_EXCEEDED` warning (confirmed by Robert, 2026-12-12).

## Definition of done
This story is complete when configuring the tote wall returns its checks, in a fixed order, with the right pass or fail for each golden case, and every existing error and warning is unchanged except the ceiling rule.

## Verified when
1. The default build (TW-GC-01) lists five checks, with "Top row needs a step stool" as a watch-out and the rest passed.
2. The same build wall-mounted (TW-GC-13) shows the tip-over check passed because the rack is anchored.
3. Setting a ceiling lower than the build turns "Fits under your ceiling" to a red × as a warning; the build still shows.

## Requirements
Checks, in this order (the order of the design's panel):
1. **Totes slide out** (`TOTES_SLIDE_OUT`). Always `ok` for a buildable rack, because the rails are spaced from the tote (TW-D6, TW-D29). Detail states the rim-to-upright space each side, taken from the real numbers. Points at `tote`.
2. **Room to lift lids** (`LID_ROOM`). Always `ok` today: the gap can't go below ½ in. Detail states the gap. No warning branch until the gap range allows one. Points at `gap`.
3. **Top row in easy reach** (`REACH_HIGH`). `ok` or `warn` from the shared reach rule at 72 in (TW-D14 rule 4). Detail states the top rail height. Points at `rows`.
4. **Won't tip** (`TIP_RISK`). From the shared tip-over rule (TW-D14 rule 5); `ok` with a note when wall-mounted. Points at `rows`.
5. **Fits under your ceiling** (`CEILING_EXCEEDED`). Status `fail` (red ×, as drawn in the design) with severity `Warning`, so it never blocks. Raised when the build's height is **equal to or more than** the max height (Robert, 2026-12-12). `ok` with the spare room in the detail otherwise, and `ok` with "No max height set" when the optional input is empty. Points at the ceiling input.
6. **Wording.** Titles and detail follow the design's panel text: "Totes slide out", "Room to lift lids" / "Tight to lift lids", "Top row in easy reach" / "Top row needs a step stool", "Fits under your ceiling" / "Too tall for your ceiling". The width check is added in CR-08.
7. **Custom totes that fail their own checks** (`TOTE_LIP_INVALID`, `TOTE_RIM_TOO_NARROW`) return their `fail` check and stop the rest, as today.
8. `view` stays empty for every check in 0.4.0; no 0.4.0 story links a check to a figure.
9. The plan stays `tote-wall@1`: checks and the width limit (CR-08) add no parts and change no part, so saved builds regenerate identically (record in decisions).
10. Existing errors and warnings are unchanged, except the ceiling rule above; TW-GC-04 is the only golden case that changes.

## Assumptions
- EP-Plan-Engine/CR-16 is merged. EP-Tote-Wall ST-01 to ST-05 are released.
- TW-GC-01 (reach warning, no tip warning, no ceiling), TW-GC-13 (wall-mounted) and the ceiling error cases already in `golden-cases.json` are the inputs; the new column of expected checks is added to them, which Robert reviews before this story is Ready.

## Acceptance criteria
1. **CR-07.AC1** Given TW-GC-01, then `checks` is exactly five items in the order above, with `REACH_HIGH` as `warn` (top rail 79 7/8) and the other four `ok`; "No max height set" appears on the ceiling check.
2. **CR-07.AC2** Given TW-GC-13 (wall-mounted), then `TIP_RISK` is `ok` with the anchored note.
3. **CR-07.AC3** Given the 5 × 6 free-standing build the TW-D14 note describes (ratio 3.35), then `TIP_RISK` is `warn` and `validation` holds the same warning as today.
4. **CR-07.AC4** Given the default build (height 84 1/2) with max height 84.5, then the ceiling check is `fail` (severity `Warning`), `validation` holds a `CEILING_EXCEEDED` warning, and the outcome is `ok` with parts. With max height 85 it is `ok` ("1/2\" to spare"). Given max height 72 (TW-GC-04's input), then the warning, and TW-GC-04's expected outcome is updated from `invalid` to `ok` with that warning.
5. **CR-07.AC5** Given a custom tote that fails `TOTE_RIM_TOO_NARROW`, then `checks` holds that one `fail` and nothing after it.
6. **CR-07.AC6** Every existing tote wall golden case except TW-GC-04 (AC7) still produces its confirmed expected values, and the Plan API tests for the tote wall pass.
7. **CR-07.AC7** `golden-cases.json` TW-GC-04 is updated in the same PR as the code: outcome `ok` with the default build's parts (as TW-GC-01) and validation `REACH_HIGH` (warning) then `CEILING_EXCEEDED` (warning), because `validation` follows the checks order (CR-16); its description says it builds with a warning. Until then the current file stays, so the existing golden test keeps passing.

## Questions
- (none) Titles are locked to the design's panel text; the build agent adds the new golden cases (TW-GC-20 and up) to `golden-cases.json` from the numbers in these acceptance criteria, in the same PR, and the review checks them against the criteria. Reach stays at 72 in (Robert, 2026-12-12); the tip-over row is kept.

## Implementation notes
**Built.** `ToteWallV1.Validate` now returns the five checks in the design's order: `TOTES_SLIDE_OUT`, `LID_ROOM`, `REACH_HIGH`, `TIP_RISK`, `CEILING_EXCEEDED`. Any `STRINGER_TOO_LONG` error comes first. The first two are new passing checks (`ToteWallCodes`). The other three use the shared rules from CR-16; the ceiling uses `CheckSizeLimit` with label "Max height", so it is a warning shown as a fail, at or over the limit, and never blocks. The custom-tote failures (`TOTE_LIP_INVALID`, `TOTE_RIM_TOO_NARROW`) still return alone.

**Decisions the story left open.**
- Reach title uses the label "Top row" (the design's panel text), so its message now reads "Top row is at …" instead of "Top row rail is at …". Codes and severities are unchanged.
- Details: slide-out "3/8" from rim to upright each side" (from the real bay opening); lid room "1 1/2" gap between rows". Tip-over is measured on the frame depth (30), as TW-D14 says the brace adds no footprint.
- `STRINGER_TOO_LONG` stays first; validation order is now stringer, reach, tip, ceiling (was stringer, ceiling, reach, tip).
- `golden-cases.json`: TW-GC-04 is now `ok` with TW-GC-01's parts and two warnings (AC7); TW-GC-20 (max height 84.5, warns) and TW-GC-21 (max height 85, 1/2" to spare) are new; an additive `checks` column was added to TW-GC-01, 04, 13, 20 and 21. No other expected value changed.
- The recorded web fixtures (`web/src/testing/fixtures/`) were re-recorded with the fixture test, as its notes say, because the responses now carry two more checks.
- Plan version stays `tote-wall@1`: no part changed (AC6 tests pass).

**Not done.** Decisions log entry for "plan stays `tote-wall@1`" (requirement 9): agents don't edit `decisions.md`; Robert or the review step can add it. The UAT smoke test for TW-GC-04 compares against the deployed build, so it passes only after this deploys.

**Tests.** AC1/AC2/AC4/AC7: `CR07_AC1_AC2_AC4_TheChecksMatchTheGoldenCase` (TW-GC-01, 04, 13, 20, 21, read from the file), `CR07_AC1_…FiveChecksInOrder…`, `CR07_AC2_…Anchored…`. AC3: `CR07_AC3_…TipOver…` (TW-GC-09). AC4: `CR07_AC4_AnOverTheCeilingRack…` and the API test `CR07_AC4_…72InchCeilingBuilds…`. AC5: `CR07_AC5_…TooNarrowRim…`. AC6: the existing golden-case tests, all green (Core 748, Api 105, Data 32).

# CR-42: A check that a released plan never changes

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-05, CR-38 AC8) |
| Agent | Back end |
| Size | S |
| Release | 0.7.0 |
| Depends on | none |
| Design refs | Readiness review for 0.7.0 (Robert's go-ahead, 2026-12-23); design doc §5.7; foundational decision 2; PE-D38 |

## Intent
To fail the build when a change alters what a released plan tells someone to cut, buy or do, so a buyer's saved plan stays right halfway through a build, because today only the tote wall has a test of its whole result and the three paid plans don't.

## What changes
- **CR-38 AC8** compares the tote wall's whole response, words included, with a recording. One check now covers every released plan version and leaves the words out. It replaces the tote wall's own test and recording.

## Definition of done
This change is complete when changing any measurement, part, fastener or step of a released plan fails a test that names the plan version and the golden case.

## Verified when
1. The tests pass with no change to any plan.
2. Changing one part length in the cold frame by 1/16" on a scratch branch fails the check and names `cold-frame@1` and the case.
3. Rewording a step's caption doesn't fail it.

## Requirements
1. **What is held.** For every golden case of every released plan version: the outcome; each part's id, part number, letter, role, stock, size, position, orientation, turn, cuts and step; each hardware line's code, quantity and unit; each step's number, parts, parts worked on and hardware counts; each summary value's key and number; and each validation code with its severity.
2. **What is not held.** Names, titles, captions, labels, tips, prices, store links, looks and camera views. These can be corrected in place.
3. **The recording** is made from the `v0.6.0` release, committed as test data, one entry per plan version and golden case. It may be stored as a hash, as today's tote wall recording is.
4. **A failure explains itself:** it names the plan version and golden case, and says that a change to a released plan ships as a new version.
5. **Nothing slips past.** The check also fails when a released plan version has golden cases with no recording.
6. **New versions and new cases** add recordings. An existing recording is never edited or removed. The README's Golden cases section says so; state it in the test too.
7. Not in this change: making a second version of any plan.

## Assumptions
- 0.6.0 is released and tagged before this is built.

## Acceptance criteria
1. **CR-42.AC1** Given the four released plans, then every golden case matches its recording.
2. **CR-42.AC2** Given a result with one part's length changed by 1/16", then the comparison fails and its message names the plan version and case.
3. **CR-42.AC3** Given a result with one screw count, one step's part or one summary number changed, then the comparison fails for each.
4. **CR-42.AC4** Given a result with only a caption, a label or a price changed, then the comparison passes.
5. **CR-42.AC5** Given a released plan version whose golden case has no recording, then the check fails and names it.

## Questions
(none)

## Implementation notes
Test-only; no plan or product code changed.

- `tests/Plans.Core.Tests/ReleasedPlansTests.cs` configures every golden case of the four released plan versions through `PlanEngine` (as an owner, with each plan's test reference data) and compares a SHA-256 of what Req 1 names with `Recordings/released-plans.json`.
- It replaces `ToteWallCompatibilityTests` and `Fixtures/CR38/tote-wall-configure-sha256.json`.
- **Recording:** made on this branch before any change. `src/`, `tests/` and the golden cases were identical to the `v0.6.0` tag (`git diff v0.6.0` over them was empty).
- **Missing recording:** the failure message gives the entry to add, so there is no record mode that could overwrite one.
- **Choices the story left open:**
  - Numbers are compared to 6 decimal places, so a decimal's scale (1.5 or 1.50) or the machine's trigonometry can't fail the check.
  - The order of parts, hardware, step lists and checks is not held.
  - A sheet part's blank is part of its size. A step's hardware codes are held as well as its counts, since some plans don't count them. A summary number's unit is held with it.
  - A step's cut layout drawing (`Layout`), pivots and slides are not on Req 1's list and are not held.
- **A new plan in `Plans.Core`** must be listed in the test, with recordings, once its status is `Live`.
- **A recording whose golden case is gone** also fails (`CR42_Req6_EveryRecordingStillHasItsGoldenCase`), so deleting a case can't drop its protection.
- **Verified when 2:** adding 1/16" to every cold frame board length, then reverting, failed six `cold-frame@1` cases by name.

| AC | Proven by (`ReleasedPlansTests`) |
|---|---|
| CR-42.AC1 | `CR42_AC1_EveryGoldenCaseOfAReleasedPlanMatchesItsRecording` (61 cases) |
| CR-42.AC2 | `CR42_AC2_APartASixteenthLongerFailsNamingThePlanAndCase` |
| CR-42.AC3 | `CR42_AC3_AScrewCountAStepsPartOrASummaryNumberFails` |
| CR-42.AC4 | `CR42_AC4_ACaptionALabelOrAPriceCanChange` |
| CR-42.AC5 | `CR42_AC5_AGoldenCaseWithNoRecordingFailsNamingIt`, `CR42_AC5_EveryReleasedPlanInCoreIsChecked` |

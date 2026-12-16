# CR-09: Tote wall build steps, one action each

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Change request (→ ST-02) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Depends on | EP-Plan-Engine/CR-21 (steps in phases with words); EP-Tote-Wall/CR-10 (the letters the captions name) |
| Design refs | TW-D15, TW-D16, TW-D18, TW-D21; C1X plan writing guide §3 and §4; revised design, Watch it build; concept tote wall steps (`review/lib/c1x-wall-v2.js`, 15 steps in 5 phases) |

## Intent
To describe the tote wall's build as about fifteen short steps, one action each, grouped into phases, with the words a builder reads, so the approved Home page can play the build step by step and the build guide can walk someone through it, because today the tote wall has four broad steps with a title each.

## What changes
- **TW-D16** gave four steps. The tote wall now has up to **15 steps in 5 phases** (below), and each part's step number moves to the finer step that installs it. Hardware totals (TW-D18) don't change; each step names the screws it uses.
- Every golden case that lists steps gets the new step titles (requirement 6).
- Split out in the 0.5.0 card review: the part letters are now [CR-10](CR-10_Tote-wall-part-letters.md), so the cut list and board layout can use them without waiting for the step wording. Captions name parts by those letters.

## Definition of done
This change is complete when the default tote wall returns its build as 15 steps in five phases, each with its caption and the parts it adds or works on, the step list adapts to the mounting and rail options, and every golden case passes with the new steps.

## Verified when
1. The default build (TW-GC-01) returns the 15 step titles in requirement 1, in order, and its captions carry the build's own numbers (requirement 5).
2. A wall-mounted build has "Attach the rack to the wall" in place of "Brace the back", and a build with ripping turned off has no "Rip the rail stock" step.
3. Every golden case passes, with unchanged parts, sizes and hardware totals.

## Requirements
1. **The steps** (draft wording for Robert to edit; see Questions). Phase, title, then what the step adds (installs) or works on, and its extras:

   | # | Phase | Title | Adds | Works on | Extras |
   |---|---|---|---|---|---|
   | 1 | Cut | Check your tote | | `tote-b1-r1` | check |
   | 2 | Cut | Rip the rail stock | | every rail | caution; only when `ripRails` is on |
   | 3 | Cut | Cut the uprights | | every upright | |
   | 4 | Cut | Cut stringers and rails | | every stringer and rail | |
   | 5 | Cut | Mark the rail heights | | every upright | check |
   | 6 | Frames | Lay out the back frame | both back stringers | | |
   | 7 | Frames | Screw in the uprights | every back upright | | check; 3" screws |
   | 8 | Frames | Build the front frame | both front stringers and every front upright | | 3" screws |
   | 9 | Rails | Stand the frames | | | 2 people |
   | 10 | Rails | Fit the first pair of rails | `rail-b1-r1-L`, `rail-b1-r1-R` | | 2½" screws |
   | 11 | Rails | Test-fit one tote | `tote-b1-r1` | | check |
   | 12 | Rails | Fit the rest of the rails | every other rail | | 2½" screws |
   | 13 | Brace | Brace the back | every brace | | caution; 3" screws; free-standing only |
   | 13 | Anchor | Attach the rack to the wall | | | caution; wall screws; wall-mounted only |
   | 14 | Totes | Square and level | | | |
   | 15 | Totes | Load the totes | every other tote | | caution only when the top rail is above 72" (the `REACH_HIGH` warning) |

2. **Steps that drop out.** A step with nothing to add, where it exists to add parts, is left out: "Fit the rest of the rails" and "Load the totes" on a 1 × 1 rack (TW-GC-02). "Rip the rail stock" is left out when `ripRails` is off. Steps are renumbered 1 … n with no gaps after any step drops out.
3. **Letters** are CR-10's. The captions below use them in parentheses, as the writing guide says.
4. **Captions** (draft wording, numbers from the build in the Cut style; letters in parentheses as the writing guide says):
   1. "Measure one tote: {rim width} across the lip, lip {lip height} up from the floor. Same numbers? Carry on." Check: "Different numbers: switch to Custom tote on the plan before you cut."
   2. "Rip each rail board in half lengthwise, to two strips {rail width} wide." Caution: "Table saw rip: use the fence and a push stick, and keep hands clear of the blade line."
   3. "Set a stop block at {upright length} and cut all {upright count} uprights (A) to match."
   4. "Cut {stringer count} stringers (C) at {stringer length}, then {rail count} rails (B) at {rail length} on a stop block." With treated bottoms on: "Cut {n} stringers (C) and {n} treated stringers (D) at {stringer length}, then …".
   5. "Mark each rail top on one upright (A), measured from its bottom end: {marks}. Gang the uprights and transfer the marks." Check: "Every mark is measured from the bottom end, never the top."
   6. "Lay both back stringers flat on the floor, {bottom stringer description} at the bottom, {upright length} apart."
   7. "Set each upright (A) between the stringers, {bay opening} apart, and drive two 3" screws through each stringer into it." Check: "Measure both diagonals. They should match within 1/16"."
   8. "Build the front frame the same way, on top of the back one so the uprights line up."
   9. "Stand both frames up, {tote depth} apart, back to front. This takes two people."
   10. "Screw a rail (B) to the inside face of each upright in bay 1, its top on your mark. Factory edge up: the tote lip rides on it." (Whole-board rails: "Screw a rail (B) on edge to the inside face of each upright in bay 1, its top on your mark.")
   11. "Slide one tote in on the first rails before you go further." Check: "It should slide with about {rim clearance} of play each side. Tight? Check the rail height."
   12. "Work row by row from the bottom, four 2 1/2" screws per rail."
   13. Brace: "Cut each brace (E) at {brace length}, both ends plumb, then screw it to every upright it crosses." Caution: "Brace it before you load it. An unbraced rack racks sideways under weight." Anchor: "Screw the top back stringer into each wall stud with 1/4 x 3 1/2" structural screws, {wall screw count} in all." Caution: "Find the studs first. Drywall anchors alone will not hold a loaded rack."
   14. "Check the rack is level side to side and front to back. Shim under the bottom stringers if it rocks."
   15. "Slide the totes in. Heavy ones go low." Caution when the top rail is above 72": "The top row is above easy reach. Keep light things up there and use a step stool."
5. **Numbers in captions** come from the generator's own values, written in the Cut style (PE-D23) with `"` as the inch mark (PE-D5): marks are the rail tops measured from the upright's bottom end; the rim clearance is the same value the "Totes slide out" check reports. Where a build has braces of two lengths, step 13 names each with its letter.
6. **Golden cases.** Every case that lists `steps` gets the new titles. TW-GC-01's are the 15 titles in requirement 1, in order; TW-GC-11 (no ripping) has 14; TW-GC-13 and TW-GC-14 (wall-mounted) have "Attach the rack to the wall" as step 13; TW-GC-02 (1 × 1) has 13. TW-GC-01 also gains its captions with the numbers filled in (proposed values in Questions).
7. **Phases.** The tote wall is free, so it has no sample step (0.7).
8. **Version.** The plan stays `tote-wall@1`, as TW-D35 decided for CR-07 and CR-08: parts keep their ids, sizes and positions and only their step numbers change, no build is saved anywhere yet (build records come after 1.0) and a shared link carries only the inputs. Record it as TW-D39.
9. Not in this story: camera angles, the exploded view, tools per step, step text for any other plan, and the page that shows steps (EP-Model-Viewer CR-16 plays them; the build guide is release 0.6).

## Assumptions
- EP-Plan-Engine CR-21 and EP-Tote-Wall CR-10 are merged.
- Part ids (TW-D21) don't change, so the viewer can stage and install parts by id.
- Hardware totals per build (TW-D18) don't change; only their split across steps does.

## Acceptance criteria
1. **CR-09.AC1** Given TW-GC-01, when configured, then the steps are the 15 in requirement 1, in that order, with those phases, and every step passes the shared step check.
2. **CR-09.AC2** Given TW-GC-01, then step 10 adds exactly `rail-b1-r1-L` and `rail-b1-r1-R`, step 11 adds exactly `tote-b1-r1`, step 12 adds the other 38 rails, and step 15 adds the other 19 totes.
3. **CR-09.AC3** Given TW-GC-01, then step 3's caption reads "Set a stop block at 81 1/2" and cut all 10 uprights (A) to match." and step 5's lists the marks 14 3/8", 30 3/8", 46 3/8", 62 3/8" and 78 3/8".
4. **CR-09.AC4** Given TW-GC-11 (ripping off), then there is no "Rip the rail stock" step, the steps run 1 … 14 with no gap, and step 10's caption is the whole-board wording.
5. **CR-09.AC5** Given TW-GC-13 (wall-mounted), then step 13 is "Attach the rack to the wall" in phase "Anchor", adds no parts, and its caption names the wall screw count.
6. **CR-09.AC6** Given TW-GC-02 (1 × 1), then there is no "Fit the rest of the rails" or "Load the totes" step and the steps run 1 … 13.
7. **CR-09.AC7** Given TW-GC-12 (treated bottoms off), then step 4's caption names only stringers (C), with no treated stringers.
8. **CR-09.AC8** Given every golden case, then the hardware totals are unchanged and every case passes with its updated step titles.
9. **CR-09.AC9** Given TW-GC-03 (top rail below 72"), then "Load the totes" has no caution; given TW-GC-01 (top rail at 79 7/8"), it has the caution.

## Questions
- **Step wording.** The titles and captions above are drafted from the approved concept. Edit any line you want worded differently; your wording wins.
- **TW-GC-01's captions** with numbers, proposed from the confirmed golden values: rim width 20 1/4", lip 12 7/8", rail width 1 11/16", 10 uprights at 81 1/2", 2 stringers and 2 treated stringers at 91 1/2", 40 rails at 30", marks 14 3/8" to 78 3/8", bay opening 21", frames 30" apart, rim clearance 3/8", braces at 93 3/4". Confirm and they go into the golden case.

## Implementation notes

**What was built.** The tote wall's four steps are now up to 15 steps in 5 phases, built in a new internal class, `src/Plans.Core/Plans/ToteWall/ToteWallSteps.cs`. `ToteWallGenerator.Build` hands it the parts; it returns the steps (phase, title, caption, check, caution, people, works-on, hardware) and the parts with each one's step number set to the finer step that installs it, still ordered by step then id. Each step is one `Def` row in the order of requirement 1; a step that exists to add parts drops out when it has none to add ("Fit the rest of the rails" and "Load the totes" on a 1 x 1), "Rip the rail stock" is left out when `ripRails` is off, and the rest are numbered 1 … n without gaps. Free-standing gets "Brace the back" (phase Brace), wall-mounted gets "Attach the rack to the wall" (phase Anchor, no parts, `wall-screw`). Part ids, sizes, positions and hardware totals don't change, so the plan stays `tote-wall@1` (TW-D39, already recorded). Small supports: `ToteWallGeometry.RimToUpright` (the number the "Totes slide out" check reports, now shared with the rim clearance in step 11's check), and the generator's hardware codes and `WallScrewCount` are internal so the steps use the same values.

**Numbers and letters in the captions.** Every number comes from the geometry or the built parts, written in the Cut style (`InchFormatter.Format`). Letters come from the plan's own `PartLetters` (CR-10) looked up by the part's actual part number, so a rail that shares a number with a stringer (custom tote, PE-D7) is named with that letter. Braces of two lengths are each named with their letter (requirement 5, tested on TW-GC-09). Marks are each rail top minus the bottom stringer's thickness.

**Decisions the story left open**
- **Step 11's check wording.** The draft ("... of play each side. Tight? Check the rail height.") has three sentences; a check may have two (the shared step check, CR-21). It reads "It should slide with about 3/8" of play each side. If it is tight, check the rail height." Robert may reword it within two sentences.
- **Step 6 with treated bottoms.** The draft's `{bottom stringer description}` is written as "Lay the back stringers flat on the floor, the treated one (D) at the bottom and the other (C) at the top, 81 1/2" apart." With treated bottoms off: "Lay both back stringers (C) flat on the floor, 81 1/2" apart."
- **"Apart" numbers.** Step 6 uses the upright length (the gap between the stringers' inner faces), step 7 the bay opening, step 9 the frame depth (the tote depth, TW-D2).
- **Title keys** are `check-tote`, `rip-rails`, `cut-uprights`, `cut-stringers-and-rails`, `mark-rail-heights`, `lay-out-back-frame`, `screw-in-uprights`, `build-front-frame`, `stand-frames`, `fit-first-rails`, `test-fit-tote`, `fit-rest-of-rails`, `brace-back`, `attach-to-wall`, `square-and-level`, `load-totes`.
- **Hardware per step.** Steps 7 and 8 and the brace step use `screw-3in`; steps 10 and 12 use `screw-2-5in`; the wall step `wall-screw`. Steps with no screws list none.
- **Works-on.** Step 1 the first tote; step 2 every rail; step 3 and 5 every upright; step 4 every stringer and rail (the ids of those parts).

**Golden cases.** Every case that lists `steps` has the new titles (20 cases; TW-GC-11 has 14, TW-GC-13 and 14 have the wall step, TW-GC-02 has 13). TW-GC-01 gains `stepDetails` (phase, caption, check, caution, people for each of its 15 steps) with the numbers from the story's Questions: they match the generator, which confirms the proposed values. One line added to the file's notes to describe `stepDetails`. No expected value other than the step titles changed.

**Existing tests changed.** `ST02_Req4_…` now asserts the 15 steps' part numbers and hardware; `ST02_Req2_PartsHaveTheStepsAndDisplayHintsOf…` the new step numbers; `ST02_AC8_NoTableSaw…` ignores the step number that moves down one and checks the rip step is the only one gone; `ST02_AC10_WallMounted…` looks for step 13. `CR21_AC5_TheToteWallStepsDeclareNoPhasesOrWordsYet` is removed, because this change is what declares them.

**Front-end fixtures.** The eight `web/src/testing/fixtures/tote-wall-*.json` files were re-recorded by the real endpoint (`dotnet test tests/Plans.Api.Tests -e C1X_RECORD_FIXTURES=1 --filter ToteWallFixtureTests`), as their test asks: the steps gain their phase, caption, check, caution, people and works-on. No other `web/` file changed.

**Not done / not in this story.** Camera angles, the exploded view, tools per step, step text for other plans, and the page that shows the steps (EP-Model-Viewer CR-16; the build guide is 0.6.0), as requirement 9 says.

**Tests that prove each AC** (all in `tests/Plans.Core.Tests/ToteWall/ToteWallStepsTests.cs`, goldens loaded from `golden-cases.json`)
- AC1: `CR09_AC1_TheDefaultBuildHasTheFifteenStepsInFivePhasesInOrder` (titles, phases, the shared step check, and every caption, check, caution and people count against TW-GC-01's `stepDetails`).
- AC2: `CR09_AC2_TheFirstRailsTheFirstToteTheRestOfTheRailsAndTheRestOfTheTotesAreSeparateSteps`.
- AC3: `CR09_AC3_TheCutCaptionsCarryTheBuildsOwnNumbers`.
- AC4: `CR09_AC4_WithRippingOffThereIsNoRipStepAndTheStepsRunWithoutAGap`.
- AC5: `CR09_AC5_WallMountedHasTheAnchorStepInPlaceOfTheBraceWithTheWallScrewCount`.
- AC6: `CR09_AC6_AOneByOneRackHasNoStepForTheRestOfTheRailsOrTheTotes`.
- AC7: `CR09_AC7_WithTreatedBottomsOffTheCutCaptionNamesOnlyStringers`.
- AC8: `CR09_AC8_EveryCaseHasItsStepTitlesItsHardwareAndPassesTheChecks` (each golden case that builds; the parts, sizes and hardware are also still checked by `ST02_AC1`, `ST02_AC2`, `ST02_AC3`).
- AC9: `CR09_AC9_OnlyATopRailAboveReachGetsTheStepStoolCaution`.
- Requirements 1 and 5: `CR09_Req1_OnlyStandingTheFramesNeedsTwoPeopleAndFourStepsCarryACheck`, `CR09_Req5_BracesOfTwoLengthsAreEachNamedWithTheirLetter`.

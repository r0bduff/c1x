# CR-09: Tote wall build steps, one action each, with part letters

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Change request (→ ST-02) |
| Agent | Back end |
| Status | Draft, not filed. Proposed release 0.5.0 (release plan item 11). |
| Depends on | EP-Plan-Engine/CR-21 (steps in phases with words); EP-Plan-Engine/CR-22 (part letters) |
| Design refs | TW-D15, TW-D16, TW-D18, TW-D21; C1X plan writing guide §3 and §4; revised design, Watch it build; concept tote wall steps (`review/lib/c1x-wall-v2.js`, 15 steps in 5 phases) |

## Intent
To describe the tote wall's build as about fifteen short steps, one action each, grouped into phases, with the words a builder reads and a letter on every part they cut, so the approved Home page can play the build step by step and the build guide can walk someone through it, because today the tote wall has four broad steps with a title each and shows parts by codes like U-01.

## What changes
- **TW-D16** gave four steps. The tote wall now has up to **15 steps in 5 phases** (below), and each part's step number moves to the finer step that installs it. Hardware totals (TW-D18) don't change; each step names the screws it uses.
- **TW-D15** part numbers stay for the engine and golden cases. Each cut part also gets a **letter** (requirement 3).
- Every golden case that lists steps gets the new step titles (requirement 6).

## Definition of done
This change is complete when the default tote wall returns its build as 15 steps in five phases, each with its caption and the parts it adds or works on, every cut part carries its letter, the step list adapts to the mounting and rail options, and every golden case passes with the new steps.

## Verified when
1. The default build (TW-GC-01) returns the 15 step titles in requirement 1, in order, and its captions carry the build's own numbers (requirement 5).
2. A wall-mounted build has "Attach the rack to the wall" in place of "Brace the back", and a build with ripping turned off has no "Rip the rail stock" step.
3. Every cut part has its letter, totes have none, and every golden case passes.

## Requirements
1. **The steps** (draft wording for Robert to edit; see Questions). Phase, title, then what the step adds (installs) or works on, and its extras:

   | # | Phase | Title | Adds | Works on | Extras |
   |---|---|---|---|---|---|
   | 1 | Cut | Check your tote | | `tote-b1-r1` | check |
   | 2 | Cut | Rip the rail stock | | every rail | caution; only when `ripRails` is on |
   | 3 | Cut | Cut the uprights | | every upright | |
   | 4 | Cut | Cut stringers and rails | | every stringer and rail | |
   | 5 | Cut | Mark the story stick | | every upright | check |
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
3. **Letters** (proposed; see Questions), in the order the builder first cuts the parts: **A** Upright (`U-01`) · **B** Rail (`R-01` ripped, or `R-02` whole board; never both in one build, so they share B) · **C** Stringer (`S-01`) · **D** Treated stringer (`S-02`) · **E**, **F**, … Brace (`X-01`, `X-02`, …, one letter per brace length, in part-number order). Totes have no letter. When treated bottoms are off, D is simply missing.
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
6. **Golden cases.** Every case that lists `steps` gets the new titles. TW-GC-01's are the 15 titles in requirement 1, in order; TW-GC-11 (no ripping) has 14; TW-GC-13 and TW-GC-14 (wall-mounted) have "Attach the rack to the wall" as step 13; TW-GC-02 (1 × 1) has 13. TW-GC-01 also gains its captions with the numbers filled in (proposed values in Questions) and the letter of each part in its cut list.
7. **Phases and the sample step.** The tote wall is free, so it marks no sample step.
8. Not in this story: camera angles, the exploded view, tools per step, step text for any other plan, and the page that shows steps (EP-Model-Viewer CR-16 plays them; the build guide is release 0.6).

## Assumptions
- EP-Plan-Engine CR-21 and CR-22 are merged.
- Part ids (TW-D21) don't change, so the viewer can stage and install parts by id.
- Hardware totals per build (TW-D18) don't change; only their split across steps does.

## Acceptance criteria
1. **CR-09.AC1** Given TW-GC-01, when configured, then the steps are the 15 in requirement 1, in that order, with those phases, and every step passes the shared step check.
2. **CR-09.AC2** Given TW-GC-01, then step 10 adds exactly `rail-b1-r1-L` and `rail-b1-r1-R`, step 11 adds exactly `tote-b1-r1`, step 12 adds the other 38 rails, and step 15 adds the other 19 totes.
3. **CR-09.AC3** Given TW-GC-01, then step 3's caption reads "Set a stop block at 81 1/2" and cut all 10 uprights (A) to match." and step 5's lists the marks 14 3/8", 30 3/8", 46 3/8", 62 3/8" and 78 3/8".
4. **CR-09.AC4** Given TW-GC-11 (ripping off), then there is no "Rip the rail stock" step, the steps run 1 … 14 with no gap, and rails are part `R-02` with letter B.
5. **CR-09.AC5** Given TW-GC-13 (wall-mounted), then step 13 is "Attach the rack to the wall" in phase "Anchor", adds no parts, and its caption names the wall screw count.
6. **CR-09.AC6** Given TW-GC-02 (1 × 1), then there is no "Fit the rest of the rails" or "Load the totes" step and the steps run 1 … 13.
7. **CR-09.AC7** Given TW-GC-12 (treated bottoms off), then no part has letter D and every other letter is as in requirement 3.
8. **CR-09.AC8** Given every golden case, then the hardware totals are unchanged and every case passes with its updated step titles.
9. **CR-09.AC9** Given TW-GC-03 (top rail below 72"), then "Load the totes" has no caution; given TW-GC-01 (top rail at 79 7/8"), it has the caution.

## Questions
- **Step wording.** The titles and captions above are drafted from the approved concept. Edit any line you want worded differently; your wording wins.
- **Letters.** A Upright, B Rail, C Stringer, D Treated stringer, E and on for braces, as the writing guide's example. Do you want the treated stringer to share C with the plain stringer instead (they're the same length; the shopping list already separates the lumber)?
- **TW-GC-01's captions** with numbers, proposed from the confirmed golden values: rim width 20 1/4", lip 12 7/8", rail width 1 11/16", 10 uprights at 81 1/2", 2 stringers and 2 treated stringers at 91 1/2", 40 rails at 30", marks 14 3/8" to 78 3/8", bay opening 21", frames 30" apart, rim clearance 3/8", braces at 93 3/4". Confirm and they go into the golden case.

## Implementation notes
(filled in by the build agent)

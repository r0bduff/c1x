# ST-02: Cold frame build steps and plan content

| Field | Value |
|---|---|
| Epic | EP-Cold-Frame |
| Type | Story |
| Agent | Back end |
| Release | 0.6.0 |
| Status | Tracked on the board |
| Depends on | ST-01; EP-Plan-Engine CR-21, CR-25 (0.5); EP-Plan-Engine CR-27, CR-37, EP-Builds-and-Guide ST-06 (0.6) |
| Design refs | [decisions.md](decisions.md) FR-D7 to FR-D11, FR-D14, FR-D17, FR-D22 to FR-D24; plan model draft 2 `c1x-research/cold-frame/plan-model/src/models/cold-frame-plan.js` (its step words, approved by Robert 2026-12-17); revised plan page board `ColdFrame.dc.html`; C1X plan writing guide §1, §4 and §5 |

## Intent
To describe the cold frame's build as short steps in phases, each with the words, hardware and camera a builder needs, and to give the plan its page content, so a first-time builder can cut boards to a slope, build the box square on the ground and fit roof panel lids that seal and open, because ST-01 gives the steps only a title.

## Definition of done
This story is complete when every cold frame returns its steps with phase, caption, check, caution, people, worked-on parts, hardware and view, the hardware lines add up across the steps, the plan detail carries its content, and every golden case passes the shared step check.

## Verified when
1. The default build's steps read in order from "Pick and level the spot" to "Fill the bed and prop the lids", in five phases; a one-lid build skips both rafter steps.
2. Step 3 says the wall boards stay full width with no ripping. When the back stands more than one course above the front, step 4 says the top side boards come from the offcuts of the ones below.
3. Adding up the hardware named in every step gives the hardware list.

## Requirements
1. **Steps.** Phase, title, what the step adds (installs, from ST-01) or works on, people and extras. Letters are FR-D14's. Numbers are for a build with two or more lids; with one lid, steps 5 and 12 are left out and the rest renumber.

   | # | Phase | Title | Adds | Works on | People | Extras |
   |---|---|---|---|---|---|---|
   | 1 | Prepare | Pick and level the spot | | | 1 | check |
   | 2 | Cut | Cut the posts | | A, B, C, D | 1 | |
   | 3 | Cut | Cut the front and back boards | | E, F, L | 1 | |
   | 4 | Cut | Cut the side boards | | G, H, J, K | 1 | check |
   | 5 | Cut | Cut the rafters | | M | 1 | |
   | 6 | Cut | Cut the lid frames | | N, P, Q | 1 | |
   | 7 | Cut | Cut the roof panels | | R | 1 | caution |
   | 8 | Cut | Cut the pulls and prop sticks | | S, T | 1 | |
   | 9 | Box | Build the back wall | A, C, F, back L | | 1 | check |
   | 10 | Box | Build the front wall | B, D, E, front L | | 1 | |
   | 11 | Box | Join the sides | G, H, J, K | | 2 | check |
   | 12 | Box | Fit the rafters | M | C, D | 1 | check |
   | 13 | Box | Check the slope | | shaped side boards, M | 1 | check |
   | 14 | Box | Level the box | | posts | 2 | check |
   | 15 | Box | Seal the top edges | weatherstrip | | 1 | |
   | 16 | Lids | Build the lid frames | N, P, Q | | 1 | check, caution |
   | 17 | Lids | Fit the closure strips | closure strips | N | 1 | |
   | 18 | Lids | Fasten the roof panels | R | | 1 | caution |
   | 19 | Lids | Hang the lids | every hinge, S | back rails | 2 | check |
   | 20 | Finish | Fill the bed and prop the lids | T | every lid, soil (context) | 1 | check, caution |

2. **Captions** (the model's words, approved with draft 2; plain ASCII, `x` never `×`, `"` as the inch mark, numbers from the build to 1/16 per PE-D5 and PE-D23, at most two sentences in a check or caution; `{…}` is a value from ST-01's geometry; a part in `[ ]` is left out of a build that doesn't have it; counts take the singular when 1):
   1. "Pick a spot in full sun with the long side facing south. Clear the grass from an area {W}" by {D}" and rake it level." Check: "Lay a straight board and a level across the spot both ways. The bubble should sit within its lines."
   2. "Cut 2 back corner posts (A) at {A}" and 2 front corner posts (B) at 22" from 2x2. [From 2x4, cut {joints} back joint posts (C) at {C}" and {joints} front joint posts (D) at {D}" to the long point, each with its top beveled {slope} degrees (saw blade tilted, board flat).]"
   3. 4 and 8 ft: "Cut 4 front boards (E) at {E}" and square the ends of {backCourses} back boards (F) at {W}". Every course is a whole board, with no ripping." 12 ft: "Each course is two boards, joined on the joint post at {splice}". Cut 4 front boards (E) at 94 1/2", square the ends of {backCourses} back boards (F) at 96", and cut {4 + backCourses} short boards (L) at 48". The boards stay full width, with no ripping."
   4. "Cut 8 side boards (G) at {G}". " then, with `k` > 1, "Cut the shaped boards in pairs from the cut list ({H[, J]}), then cut the top pair ({top}) from their offcuts" or, with `k` = 1, "Cut the tapered pair (H) from the cut list", then ": mark along the top edge and across the end, join the marks with a straightedge and cut on the line." Check: "Lay each pair face to face. The two boards should match exactly."
   5. "From 2x4, cut {joints} rafters (M) at {M}" long point to long point, both ends beveled {slope} degrees and parallel, so the ends stand plumb when the rafter lies flat on the slope."
   6. "For {n} lids, cut {2n} end rails (N) at {w}", {3n} stiles (P) at {P}" and {2n} middle rails (Q) at {Q}", all from 2x2."
   7. "Cut {n} roof panels, {panel} ft long, in half, square across the ribs, to make {2n} pieces (R) {Ls}" long. Clamp a straight board across, score with a utility knife or cut with a fine-tooth blade, and never cut along the ribs." Caution: "Wear eye protection. Note which face is marked UV; it faces the sky."
   8. "Cut {n} pulls (S) at 6" and {n} prop sticks (T) at 16" from 1x2. Cut three notches in each prop stick, 1" wide and 3/4" deep, at 5", 9" and 13" from one end."
   9. "Lay the back corner posts (A)[ and joint posts (C), centred at {joint centres, each with its inch mark, joined by "and"} from the left,] flat, bottoms on a line, corner posts 3/4" in from the ends. Screw on {backCourses} back boards (F[, L]) from the bottom up, edges tight, two 1 5/8" screws into every post they cross." Check: "Measure both diagonals of the wall. They should match within 1/8"."
   10. "Lay the front corner posts (B)[ and joint posts (D), with the joints at the same centres as on the back wall and the beveled tops sloping down toward the boards,] flat, bottoms on a line. Screw on 4 front boards (E[, L]) with the outer ends flush with the corner posts."
   11. "Stand the back and front walls up on the spot. Fit the side boards course by course from the ground, G first and {top} last, back ends tight to the back wall, and screw each into the posts it crosses." Check: "Measure the box's diagonals across the top of the bed. Push it square until they match within 1/8"."
   12. "Set each rafter (M) flat on its pair of joint posts (C, D), beveled ends plumb against the walls, and drive two 3" screws down through it into each post, heads flush." Check: "A straightedge laid across from side to side touches each rafter along its length."
   13. "Lay a straightedge from side to side at several points down the slope. Plane any edge that stands proud until the straightedge touches every top edge." Check: "An angle finder or phone level on a side reads {slope} degrees."
   14. "Check the box with a level along the front and both sides. Dig out under the high corners until the posts sit flat on the ground and the bubble sits within its lines." Check: "Measure the diagonals again. They should still match within 1/8"."
   15. "Stick foam weatherstrip along the top edges of the front wall and both sides[ and on each rafter, two strips], about {foam feet} ft in all, so the lids seal when closed."
   16. "For each lid, glue the end rails (N) to the ends of 3 stiles (P), outer stiles flush with the rail ends and the middle one centred, and drive one 3" screw through the rail into each stile. Fit the 2 middle rails (Q) halfway along, between the stiles, with a 3" screw through the stile into each end." Check: "Measure the diagonals. They should match within 1/8"." Caution: "Cedar splits. Drill a pilot hole for every screw."
   17. "Stick foam closure strips along the top of both end rails (N), centred on the rail, so they fill the ribs under the panels."
   18. "Lay two panels (R) on each frame, UV side up, ribs running from back to front, overlapping by two ribs and centred side to side. Drill 1/4" holes through the top of every other rib over each rail and drive a washered roofing screw in each, snug only." Caution: "Snug the screws, never tight. A crushed washer leaks and a dimpled panel cracks in the cold."
   19. "Set each lid on the box, back edge flush with the back wall[ and 1/2" from the next lid over the rafter]. Fix two 4" T-hinges per lid, 4" in from each side: the T leaf on the lid's back rail, the strap down the back wall. Screw a pull (S) to the middle of the front rail." Check: one lid, "The lid closes flat on the foam all round and opens freely." Two or more lids, "Each lid closes flat on the foam all round and opens without rubbing its neighbour."
   20. "Fill the bed with garden soil to about 1" below the top of the second course (10" deep, about {soil} cubic feet). To vent, open a lid, stand a prop stick (T) on the front wall and rest the front rail in a notch. Store the sticks on edge on the soil inside the front wall." Check: "The lid stays put in every notch." Caution: "Prop the lids open on sunny days above about 50 F, or the plants can cook."

   The `{…}` values are: the part lengths from the cut list (A, C, D, E, G, M, P, Q); `joints` = `n` − 1; `backCourses` = 4 + `k`; `top` = the top shaped letter (H, J or K); `w` lid width; `Ls` lid length; `panel` the panel input in feet; joint centres and splice per FR-D16; `foam feet` = the weatherstrip line (FR-D24); `soil` = the summary's `soilCubicFeet`. Step 18 is the free sample (FR-D23): its caption holds no build-specific measurement.
3. **Hardware lines** (FR-D24; the codes are EP-Plan-Engine CR-37's rows):

   | Code | Name | Quantity | Steps |
   |---|---|---|---|
   | `exterior-screw` | #8 x 1 5/8" exterior screws | 2 per wall board crossing a post, plus 2 per pull | 9, 10, 11, 19 |
   | `exterior-screw-3in` | #10 x 3" exterior screws | 10 per lid, 4 per rafter | 12, 16 |
   | `roofing-screw` | #10 x 1 1/2" washered roofing screws | 30 per lid | 18 |
   | `strap-hinge` | 4" galvanized T-hinges, with screws | 2 per lid | 19 |
   | `closure-strip` | Foam closure strips to match the panels, 36" | 3 per lid | 17 |
   | `foam-weatherstrip` | Closed-cell foam weatherstrip, 3/8" wide | FR-D24 length in whole feet, rounded up (unit ft) | 15 |
   | `wood-glue` | Waterproof wood glue, 8 fl oz | 1 | 16 |

   Each step names the hardware it uses with its count for this build. The counts across all steps equal the golden `hardwareLines`. Roof panels are counted by the sheet layout, not here. The shopping list's hardware section names the T-hinges as "the lid hinges" so they stand out (Robert asked for the hinges to be called out).
4. **Step views** (EP-Builds-and-Guide ST-06): the default view (0.75, 0.55, 1) except step 9, (0.35, 0.45, 1); step 13, from the side, (1, 0.15, 0.1), so the slope shows; step 19, from behind and above, (−0.3, 0.7, −1), so the hinges show; and step 20, low at the front, (0.3, 0.25, 1), so the prop shows.
5. **Version.** The plan stays `cold-frame@1`: this story adds words and content, and no part changes.
6. **Plan content** (EP-Plan-Engine CR-27), from the revised board's copy where it still fits, kept as Robert wrote it unless the build gives a reason to change it:
   - `shortName` "cold frame".
   - Glance facts per FR-D18 (Size, Height, Bed, Lids, Roof), with the note "New skills: angled cuts on a board and fitting roof panels".
   - Assembly notes: one plain sentence per letter or group of letters, in build order.
   - Tools (name, needed, use, cheaper way): circular saw or miter saw that tilts (required; square cuts and the bevels on the joint posts and rafters); jigsaw or circular saw with a straight guide (required; the sloped side boards); block plane (helpful; trims a proud edge on the slope); utility knife and straightedge, or a fine-tooth blade (required; cuts the roof panels across the ribs); drill and driver with a 1/4" bit (required; pilot holes, since cedar splits, and the panel holes); speed square and tape measure (required; square cuts and diagonals); level and shovel (required; levelling the spot); angle finder or a phone level (helpful; checks the slope).
   - Finishing: let the cedar weather to silver or oil the outside once a year; leave every face that touches soil bare; the panels' UV side always faces the sky.
   - Questions: what slope it has and why (whole boards give 9 to 21 degrees, and 10 to 15 is typical), why corrugated roof panels (sold at home centres, light, used at full width so nothing is cut along the ribs), how much soil it takes (the summary's cubic feet), what to do when it gets too hot (prop the lids above about 50 F, or fit an automatic vent opener), and "Can I take the lids off in summer?" (take out the hinge screws and lift them off).
   No family or personal story, no snow or load rating, plain words.
7. Not in this story: tools per step, right and wrong panels, the step player (EP-Builds-and-Guide), and hiding step text from an unpaid visitor (0.7).

## Assumptions
- ST-01 is merged: parts, pivots, step numbers and titles exist.
- EP-Plan-Engine CR-21, CR-25 and CR-27 are merged, CR-37 has named the hardware rows and prices, and EP-Builds-and-Guide ST-06 gives the step view.

## Acceptance criteria
1. **ST-02.AC1** Given FR-GC-01, when configured, then the steps are the 20 in requirement 1, in order, with those phases and people, and every step passes the shared step check (CR-21).
2. **ST-02.AC2** Given FR-GC-02 (one lid), then the steps are 18: "Cut the rafters" and "Fit the rafters" are absent, and no caption names C, D or M.
3. **ST-02.AC3** Given FR-GC-01, then step 2's caption reads "Cut 2 back corner posts (A) at 32 5/8" and 2 front corner posts (B) at 22" from 2x2. From 2x4, cut 1 back joint post (C) at 31 7/16" and 1 front joint post (D) at 21" to the long point, each with its top beveled 13.8 degrees (saw blade tilted, board flat)."
4. **ST-02.AC4** Given FR-GC-04 (12 ft), then step 3's caption names the splice at 96 1/16" and 11 short boards (L) at 48", and steps 9 and 10 name L; given FR-GC-01, then no caption names L.
5. **ST-02.AC5** Given every `ok` case, then for each hardware code the counts named in the steps add up to its line, and the lines equal `expected.hardwareLines`.
6. **ST-02.AC6** Given FR-GC-01, then every step has a view direction, steps 9, 13, 19 and 20 have those in requirement 4, and the rest have the default.
7. **ST-02.AC7** Given every `ok` case, then no caption, check or caution holds `[TBD]`, a non-ASCII character, a check or caution of more than two sentences, or "repeat for the rest" without a count.
8. **ST-02.AC8** Given the plan detail, then `shortName`, tools (with `use`), finishing and questions are present, and `assembly` covers every letter of FR-GC-04 exactly once.
9. **ST-02.AC9** Given step 18, then its caption holds no number taken from the build's inputs.
10. **ST-02.AC10** Given FR-GC-03 (`rise` 1), then step 4's caption says "Cut the tapered pair (H) from the cut list" and names no offcut.

## Questions
(none)

## Implementation notes
The generator now returns the five build phases, with captions, checks, cautions, people, installed and worked-on parts, hardware counts and views. One-lid builds omit the rafter steps and renumber the parts with the remaining steps. The hardware list totals the step counts, and the shopping list identifies the lid hinges. The same soil calculation feeds the summary and the fill caption. Soil remains a context part and the fill step references it as work.

Plan detail carries the short name, tools, finishing notes and questions. The configured plan carries its glance facts and the assembly notes for the letters present. The soil question directs builders to the volume for their configured size. The plan stays at `cold-frame@1`.

Robert approved the 299-character lid-frame caption in FR-D27. The 12 ft caption describes two full-width boards per course. The front wall caption follows the flush corner-post placement in FR-D16, and a one-lid build's hinge check omits the neighbour reference.

| AC | Test |
|---|---|
| ST-02.AC1 | `ST02_AC1_TheDefaultBuildsTwentyStepsHaveTheirPhasesAndPeopleAndPassTheStepCheck` |
| ST-02.AC2 | `ST02_AC2_AOneLidBuildHasEighteenStepsAndNamesNoJointPartOrRafter` |
| ST-02.AC3 | `ST02_AC3_TheDefaultBuildsPostCaption` |
| ST-02.AC4 | `ST02_AC4_OnlyTheTwelveFootBuildNamesTheSpliceAndShortBoards` |
| ST-02.AC5 | `ST02_AC5_TheStepsHardwareAddsUpToTheGoldenLines` |
| ST-02.AC6 | `ST02_AC6_EveryStepHasItsView` |
| ST-02.AC7 | `ST02_AC7_TheWordsArePlainAndComplete` |
| ST-02.AC8 | `ST02_AC8_AssemblyCoversEveryLetterOfTheTwelveFootBuildOnce` and `ST02_AC8_ThePlanDetailCarriesThePlansContent` |
| ST-02.AC9 | `ST02_AC9_TheFreeSampleStepReadsTheSameForEveryBuild` |
| ST-02.AC10 | `ST02_AC10_OneBoardAboveTheFrontCutsATaperedPairAndNoOffcut` |

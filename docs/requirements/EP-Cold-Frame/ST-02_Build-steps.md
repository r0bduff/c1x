# ST-02: Cold frame build steps and plan content

| Field | Value |
|---|---|
| Epic | EP-Cold-Frame |
| Type | Story |
| Agent | Back end |
| Release | 0.6.0 |
| Status | Tracked on the board |
| Depends on | ST-01; EP-Plan-Engine CR-21, CR-25 (0.5); EP-Plan-Engine CR-27, CR-37, EP-Builds-and-Guide ST-06 (0.6) |
| Design refs | [decisions.md](decisions.md) FR-D7 to FR-D11, FR-D14, FR-D17, FR-D22 to FR-D24; revised plan page board `ColdFrame.dc.html`; C1X plan writing guide §1, §4 and §5; EP-Fold-Down-Bench ST-02 (the same kind of story) |

## Intent
To describe the cold frame's build as short steps in phases, each with the words, hardware and camera a builder needs, and to give the plan its page content, so a first-time builder can cut tapered boards, build the box square and fit polycarbonate lids that seal and open, because ST-01 gives the steps only a title.

## Definition of done
This story is complete when every cold frame returns its steps with phase, caption, check, caution, people, worked-on parts, hardware and view, the hardware lines add up across the steps, the plan detail carries its content, and every golden case passes the shared step check.

## Verified when
1. The default build's steps read in order from "Check the bed" to "Prop and check", in five phases; a one-lid build skips both rafter steps.
2. Step 3 tells the builder to rip the top back board with the saw tilted to the slope, and step 4 points to the cut list for each side board's shape.
3. Adding up the hardware named in every step gives the hardware list.

## Requirements
1. **Steps.** Phase, title, what the step adds (installs, from ST-01) or works on, people and extras. Letters are FR-D14's. Numbers are for a build with two or more lids; with one lid, steps 5 and 12 are left out and the rest renumber.

   | # | Phase | Title | Adds | Works on | People | Extras |
   |---|---|---|---|---|---|---|
   | 1 | Prepare | Check the bed | | the bed | 1 | check |
   | 2 | Cut | Cut the posts | | A, B, C, D | 1 | |
   | 3 | Cut | Cut the front and back boards | | E, F, G, H | 1 | caution |
   | 4 | Cut | Cut the side boards | | J to R | 1 | check |
   | 5 | Cut | Cut the rafters | | S | 1 | |
   | 6 | Cut | Cut the lid frames | | T, U | 1 | |
   | 7 | Cut | Cut the glazing | | V | 1 | caution |
   | 8 | Cut | Cut the pulls and prop sticks | | W, X | 1 | |
   | 9 | Box | Build the back wall | A, C, F, G, H | | 1 | check |
   | 10 | Box | Build the front wall | B, D, E | | 1 | |
   | 11 | Box | Join the sides | J to R | | 2 | check |
   | 12 | Box | Fit the rafters | S | C, D | 1 | check |
   | 13 | Box | Check the slope | | side boards, H, S | 1 | check |
   | 14 | Box | Fix the box to the bed | | the bed | 2 | caution |
   | 15 | Box | Seal the top edges | | side boards, E, S | 1 | |
   | 16 | Lids | Build the lid frames | T, U | | 1 | check, caution |
   | 17 | Lids | Tape the glazing | | V | 1 | |
   | 18 | Lids | Fasten the glazing | V | | 1 | caution |
   | 19 | Lids | Hang the lids | every hinge, W | T | 2 | check |
   | 20 | Finish | Prop and check | X | every lid | 1 | check, caution |

2. **Captions** (draft wording for Robert to edit; plain ASCII, `x` never `×`, `"` as the inch mark, numbers from the build to 1/16 per PE-D5 and PE-D23, at most two sentences in a check or caution; `{…}` is a value from ST-01's geometry; a part in `[ ]` is left out of a build that doesn't have it):
   1. "Measure the outside of your bed. It should be {length}" long and {depth}" wide, with flat, clear top edges for the frame to sit on." Check: "Measure the bed's two diagonals. If they differ by more than 1/2", square the bed up before you build."
   2. "Cut 2 back corner posts (A) at {A}" and 2 front corner posts (B) at 11". [Cut {joints} back joint posts (C) at {C}" and {joints} front joint posts (D) at {D}" to the long point, each with its top mitered {slope} degrees.]"
   3. "Cut {E + F + G + H} 1x6 boards to {length}": 2 for the front (E) and {F} for the back (F). [Rip one to {G}" (G).] Rip the top back board (H) to {H}" on its wide face with your saw tilted {slope} degrees." Caution: "Clamp the board and run the saw along a straight guide. Never rip freehand."
   4. "Cut 4 side boards (J) at {J}". Cut the rest in pairs from the cut list (K to {last}): mark both end widths up from the bottom edge, join the marks with a straightedge and cut on the line." Check: "Lay each pair face to face. The two boards should match exactly."
   5. "Cut {joints} rafters (S) at {S}" long point to long point, both ends mitered {slope} degrees and parallel, so the ends stand plumb when the rafter lies on the slope."
   6. "Cut {2n} lid rails (T) at {w}" and {stiles} stiles (U) at {U}"."
   7. "Cut {n} glazing panels (V) {w}" wide and {Ls}" long, flutes running the long way. Score along the flutes with a utility knife and snap; cut across them with a fine-tooth blade." Caution: "Leave the protective film on until the panel is fastened. Note which side is marked UV; it faces the sky."
   8. "Cut {n} pulls (W) at 6" and {n} prop sticks (X) at 16" from 1x2. Cut three notches in each prop stick, 1" wide and 3/4" deep, at 5", 9" and 13" from one end."
   9. "Lay the back corner posts (A) [and joint posts (C) at {joint centres}" from the left] flat, bottoms on a line, corner posts 3/4" in from the ends. Screw on {F} full boards (F)[, the ripped board (G)] and the top board (H), bevel up and high at the back, two 1 5/8" screws per post." Check: "Measure both diagonals of the wall. They should match within 1/8"."
   10. "Lay the front corner posts (B) [and joint posts (D), at the same centres as the back, mitered tops sloping down away from the boards] the same way and screw on the 2 front boards (E), two 1 5/8" screws into every post."
   11. "Stand the back and front walls up on a flat spot. Fit the side boards between them course by course from the bottom, J first, and screw each into the posts it crosses with two 1 5/8" screws." Check: "Measure the box's diagonals across the bottom. Push it square until they match within 1/8"."
   12. "Set each rafter (S) on its pair of joint posts (C, D), plumb ends against the walls, and drive a 3" screw down through it into each post, heads flush." Check: "A straightedge laid across from side to side touches each rafter along its length."
   13. "Lay a straightedge from side to side at several points down the slope. Plane any board edge that stands proud until the straightedge touches every top edge." Check: "An angle finder or phone level on a side reads {slope} degrees."
   14. "Lift the box onto the bed, outside faces flush with the bed's. Screw {plates} galvanized tie plates across the joint on the outside, two on each wall 6" from the ends [and one at the middle of the front and back], four 3/4" pan-head screws in each, so no point comes through the frame." Caution: "Lift by the corners with a helper. The tall back racks if you lift it alone."
   15. "Stick foam weatherstrip along the top edges of the front wall and both sides [and on each rafter], about {foam feet} ft in all, so the lids seal when closed."
   16. "For each lid, glue the rails (T) to the ends of {stiles per lid} stiles (U), outer stiles flush with the rail ends [and the middle one centred], and drive one 3" screw through the rail into each stile end." Check: "Measure the diagonals. They should match within 1/8"." Caution: "Cedar splits. Drill a pilot hole for every screw."
   17. "Peel the film back 2" at each end of every panel (V). Seal the top end with solid polycarbonate tape and the bottom end with vented tape, folded over both faces."
   18. "Lay each panel on its frame, UV side up, flutes running from back to front and flush on every edge. Drill 5/16" holes on the centre of the frame, 2" in from each corner and no more than 12" apart, and drive a washer-head screw in each." Caution: "Snug the screws, never tight. A dimpled sheet cracks in the cold."
   19. "Set each lid on the box, back edge flush with the back wall [and 1/4" from the next lid]. Fix two T-strap hinges per lid, T leaf on the back rail and strap down the back wall, centred 4" in from each side, then screw a pull (W) to the middle of the front rail." Check: "Each lid closes flat on the foam all round and opens without rubbing its neighbour."
   20. "Open a lid, stand a prop stick (X) on the front wall and rest the lid's front rail in a notch. Store each stick on edge inside the front wall." Check: "The lid stays put in every notch." Caution: "Prop the lids open on sunny days above about 50 F, or the plants can cook."

   The `{…}` values are: the part lengths from the cut list (A, C, D, G, H, J, S, U and the side boards); `joints` = `n` − 1; `stiles` = stiles per lid x `n`; `w` lid width; `Ls` lid slope length; joint centres per FR-D16; `plates` per FR-D11; `foam feet` = the foam length (FR-D24) in feet, rounded up to a whole foot. Step 18 is the free sample (FR-D23): its caption holds no build-specific measurement.
3. **Hardware lines** (FR-D24; the codes are EP-Plan-Engine CR-37's rows):

   | Code | Name | Quantity | Steps |
   |---|---|---|---|
   | `exterior-screw` | #8 x 1 5/8" exterior screws | 2 per board crossing a post, plus 2 per pull | 9, 10, 11, 19 |
   | `exterior-screw-3in` | #10 x 3" exterior screws | 2 per rafter, 2 per stile | 12, 16 |
   | `glazing-screw` | #10 x 1 1/4" washer-head screws with EPDM washers, for polycarbonate | per lid: `ceil((w − 4)/12) + 1` on each rail, `ceil((Ls − 4)/12) − 1` on each stile | 18 |
   | `strap-hinge` | 4" galvanized T-strap hinges, with screws | 2 per lid | 19 |
   | `tie-plate` | Galvanized tie plates, about 3 x 5" | 8, or 10 when `length` is over 60 | 14 |
   | `exterior-screw-3-4in` | #8 x 3/4" exterior pan-head screws | 4 per tie plate | 14 |
   | `glazing-tape-solid` | Solid polycarbonate end tape | `n·w` in whole feet, rounded up (unit ft) | 17 |
   | `glazing-tape-vented` | Vented polycarbonate end tape | `n·w` in whole feet, rounded up (unit ft) | 17 |
   | `foam-weatherstrip` | Closed-cell foam weatherstrip, 3/8" wide | FR-D24 length in whole feet, rounded up (unit ft) | 15 |
   | `wood-glue` | Waterproof wood glue, 8 fl oz | 1 | 16 |

   Each step names the hardware it uses with its count for this build. The counts across all steps equal the golden `hardwareLines`. Polycarbonate sheets are counted by the sheet layout, not here.
4. **Step views** (EP-Builds-and-Guide ST-06): the default view (0.75, 0.55, 1) except step 13, from the side, (1, 0.15, 0.1), so the slope shows; step 19, from behind and above, (−0.3, 0.7, −1), so the hinges show; and step 20, low at the front, (0.3, 0.25, 1), so the prop shows. Draft directions.
5. **Version.** The plan stays `cold-frame@1`: this story adds words and content, and no part changes.
6. **Plan content** (EP-Plan-Engine CR-27), from the revised board's copy, kept as Robert wrote it unless the build gives a reason to change it:
   - `shortName` "cold frame".
   - Glance facts per FR-D18 (Fits, Height, Lids, Glazing), with the note "New skill: cutting a board to a taper".
   - Assembly notes: one plain sentence per letter or group of letters, in build order.
   - Tools (name, needed, use, cheaper way): circular saw with a straight guide (required; rips, bevels and tapers; a jigsaw cuts the tapers if you go slowly); block plane (helpful; trims a proud edge on the slope); utility knife and straightedge (required; scores the polycarbonate along the flutes); fine-tooth blade, 10 teeth per inch or more (required; cuts the polycarbonate across the flutes); drill and driver (required; pilot holes, since cedar splits); speed square and tape measure (required; square cuts and diagonals); angle finder or a phone level (helpful; checks the slope).
   - Finishing: let the cedar weather to silver or oil it once a year; leave every face that touches soil bare; the polycarbonate's UV side always faces the sky.
   - Questions (from the board): which beds it fits, what slope to pick, why 8 mm twin-wall polycarbonate, what to do when it gets too hot (prop the lids above about 50 F, or fit an automatic vent opener), plus "Can I take it off in summer?" (take out the tie plate screws and lift it off).
   No family or personal story, no snow or load rating, plain words.
7. Not in this story: tools per step, right and wrong panels, the step player (EP-Builds-and-Guide), and hiding step text from an unpaid visitor (0.7).

## Assumptions
- ST-01 is merged: parts, pivots, step numbers and titles exist.
- EP-Plan-Engine CR-21, CR-25 and CR-27 are merged, CR-37 has named the hardware rows and prices, and EP-Builds-and-Guide ST-06 gives the step view.

## Acceptance criteria
1. **ST-02.AC1** Given FR-GC-01, when configured, then the steps are the 20 in requirement 1, in order, with those phases and people, and every step passes the shared step check (CR-21).
2. **ST-02.AC2** Given FR-GC-02 (one lid), then the steps are 18: "Cut the rafters" and "Fit the rafters" are absent, and no caption names C, D or S.
3. **ST-02.AC3** Given FR-GC-01, then step 2's caption reads "Cut 2 back corner posts (A) at 27 5/8" and 2 front corner posts (B) at 11". Cut 1 back joint post (C) at 26 5/8" and 1 front joint post (D) at 10 1/4" to the long point, each with its top mitered 20 degrees." (singular where the count is 1).
4. **ST-02.AC4** Given FR-GC-06 (top course not shared), then step 3's caption has no ripped board (G) and step 9's names no G.
5. **ST-02.AC5** Given every `ok` case, then for each hardware code the counts named in the steps add up to its line, and the lines equal `expected.hardwareLines` (counts, and lengths within 0.01).
6. **ST-02.AC6** Given FR-GC-01, then every step has a view direction, steps 13, 19 and 20 have those in requirement 4, and the rest have the default.
7. **ST-02.AC7** Given every `ok` case, then no caption, check or caution holds `[TBD]`, a non-ASCII character, a check or caution of more than two sentences, or "repeat for the rest" without a count.
8. **ST-02.AC8** Given the plan detail, then `shortName`, tools (with `use`), finishing and questions are present, and `assembly` covers every letter of FR-GC-01 exactly once.
9. **ST-02.AC9** Given step 18, then its caption holds no number taken from the build's inputs.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

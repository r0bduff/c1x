# ST-02: File cabinet workbench build steps

| Field | Value |
|---|---|
| Epic | EP-File-Cabinet-Workbench |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Size | M |
| Depends on | ST-01; EP-Plan-Engine CR-21, CR-27, EP-Builds-and-Guide ST-06; EP-Plan-Engine CR-37 (a price row for every hardware code below); FC-D25 |
| Design refs | [decisions.md](decisions.md) FC-D15, FC-D20 to FC-D24, FC-D27 to FC-D31, FC-D35, FC-D37 to FC-D52; [golden-cases.json](golden-cases.json); C1X plan writing guide §3 to §5; the revised design's Workbench page (hardware, tools, finishing and FAQ lists); EP-Tote-Wall CR-09 (the same kind of change for the tote wall) |

## Intent
To describe the workbench build as short, one action steps in phases, each with the words, fasteners and camera view a builder needs, so the step player can walk someone through it in the garage, because ST-01 leaves the plan with the concept's seven broad steps and no hardware.

## Definition of done
This story is complete when the default build returns its 30 steps in eight phases with captions built from its own numbers, the list adapts to the layout and the cabinet count, every fastener a step uses is in the hardware list with its count, every step passes the shared step check, and the plan carries its CR-27 content.

## Verified when
1. The default build (FC-GC-01) returns the 30 titles in requirement 1, in order, and every caption, check, caution, people count and step hardware equals FC-GC-01's `stepDetails`.
2. A one box build has 21 steps (FC-GC-02): no saw, no second unit. One box of one cabinet has 19 (FC-GC-08): no strip lines, no strips. One box on a 3 1/2 in base has 19 (FC-GC-09): no feet.
3. Every golden case's hardware totals equal its `expected.hardware`.

## Requirements
1. **The steps** (titles and captions are drafts Robert may edit; FC-D25). Each step names its phase, title, the parts it adds or works on, people and extras. Letters are FC-D15's. "Unit 1" parts are the `u1-` parts. The box is built on its back, then set on the base (FC-D28); its top is finished before the cabinets go in (FC-D41). The box is joined with pocket screws (FC-D50). Step 26 shows the saw shelf (E) in place, though the band goes on with the shelf on sawhorses.

   | # (default) | Phase | Title | Adds | Works on | People | Extras | Only when |
   |---|---|---|---|---|---|---|---|
   | 1 | Prepare | Measure your cabinets |  | `u1-cabinet-1` | 1 | check |  |
   | 2 | Prepare | Measure your saw |  | every saw part | 1 | check | `two-units-saw` |
   | 3 | Cut | Rip the plywood |  | every A to D | 1 | caution |  |
   | 4 | Cut | Crosscut the box parts |  | every A to D | 1 |  |  |
   | 5 | Cut | Cut the MDF tops |  | every Q, E | 1 |  |  |
   | 6 | Cut | Cut the laminate |  | every F, G | 1 | caution |  |
   | 7 | Cut | Cut the 2x4 base parts |  | every H, J, K | 1 |  |  |
   | 8 | Cut | Cut the feet |  | every L | 1 | caution | `baseHeight` > 3 1/2 |
   | 9 | Cut | Cut the trim |  | every M, T, N | 1 |  |  |
   | 10 | Base | Build the base frame | unit 1 H, J |  | 1 | check |  |
   | 11 | Base | Screw in the feet | unit 1 L |  | 1 | check | `baseHeight` > 3 1/2 |
   | 12 | Box | Drill the pocket holes |  | every A, B, D | 1 | check |  |
   | 13 | Box | Mark the strip lines |  | `u1-bottom`, `u1-top` | 1 |  | `cabinetsPerUnit` > 1 |
   | 14 | Box | Join the sides to the bottom | `u1-bottom`, unit 1 A |  | 1 | check |  |
   | 15 | Box | Set in the strips | unit 1 D |  | 1 | check | `cabinetsPerUnit` > 1 |
   | 16 | Box | Screw on the top | `u1-top` |  | 1 | check |  |
   | 17 | Box | Fix the box to the base |  | every unit 1 A to D | 2 |  |  |
   | 18 | Top | Glue down the MDF top | `u1-mdf` |  | 1 | check |  |
   | 19 | Top | Nail on the trim | `u1-trim-front` (or its two halves), `u1-trim-left`, `u1-trim-right` |  | 1 | check |  |
   | 20 | Top | Glue down the laminate | `u1-laminate` (or its two halves) |  | 1 | check, caution |  |
   | 21 | Top | Trim the laminate flush |  | `u1-laminate` | 1 | caution |  |
   | 22 | Cabinets | Slide in the cabinets | unit 1 cabinets |  | 2 | check |  |
   | 23 | Second unit | Build the second unit | every `u2-` part and cabinet |  | 2 |  | `two-units-saw` |
   | 24 | Miter saw station | Set the units apart |  | every unit 2 part, `station-shelf` | 2 | check | `two-units-saw` |
   | 25 | Miter saw station | Screw on the shelf cleats | K |  | 1 | caution | `two-units-saw` |
   | 26 | Miter saw station | Nail on the shelf band | E, N |  | 1 |  | `two-units-saw` |
   | 27 | Miter saw station | Laminate the saw shelf | G |  | 1 |  | `two-units-saw` |
   | 28 | Miter saw station | Fit the saw shelf |  | E, N, G | 1 | check | `two-units-saw` |
   | 29 | Miter saw station | Bolt down the saw |  | the saw | 1 | check, caution | `two-units-saw` |
   | 30 | Miter saw station | Park the shop vac |  | the vac | 1 |  | `two-units-saw` |

2. **Steps that drop out.** Steps marked "Only when" are left out otherwise; steps are renumbered 1 … n with no gaps. Totals: `two-units-saw` 30, `one-unit` 21; with one cabinet per unit, two fewer (steps 13 and 15): 28 and 19; on a 3 1/2 in base, two fewer again (steps 8 and 11).
3. **Captions** (drafts; the build's own values in the Cut style, PE-D23, `"` as the inch mark, PE-D5; counts as digits; a kind with no parts in the build is left out of its sentence, and a kind with one part is written "the …" with no count). Listed as they read at the default build; FC-GC-01's `stepDetails` holds them, and where this list and the case differ, the case wins. What changes with the build:
   - Step 3: with one cabinet per unit there are no strips, so "strips {D} wide" only. Sizes in steps 4 and 5 are the ones across the rip, never the depth.
   - Step 5: without the miter saw station there is no saw shelf: "Rip the MDF in half, … and cut the MDF top (Q) … by …." Step 6 likewise drops the shelf laminate (G). Each laminate is 1/2 in over its top both ways.
   - Steps 6, 9, 19 and 20: when the counter runs past 8 ft (`split`, FC-D49), the laminate and the front trim come in halves: step 6 "Cut 2 laminate halves (F) {half + 1/4} by {D + bt + 1/2}, square and clean on the end where they meet", "at its outside edges" after "both ways"; step 9 "cut 2 front trim halves (M) at {half}, square where they meet in the middle,"; step 19 "Glue and nail the front trim halves (M) across the front, butted tight at the middle, and an end trim …"; step 20 "Brush contact cement on the MDF and trim and on the back of both laminate halves (F), and let it dry. Over dowels, lay the first half with its clean end on the middle, then the second butted tight to it, pulling the dowels out as you go. Roll both down hard with a J-roller, middle out." The brads in step 19 count each half: `2·S(half, 8) + 2·S(D + bt, 8)`. FC-GC-10 is the case.
   - Step 10: the marks are each strip's center from the unit's left end; "and one centered at … from the left end" is left out with one cabinet. The frame's depth is `Bd`.
   - Step 11: on a box over 6 ft wide (`W > 72`, FC-D52) the feet sentence reads "Stand a foot (L) in each inside corner and two more against the right side of the {ordinal of n div 2 + 1} cross piece (J) from the left, one at each rail, all flat on the floor." ("fourth" at six cabinets).
   - Step 12: `S(D, 6)` holes along each end of the bottom and along the top edge of each side; "two at each end of every strip (D) on one face" is left out with one cabinet.
   - Step 13: bottom mark k is `k·sw + (k − 1)·P`; top mark k is the bottom mark plus `P`.
   - Steps 16 and 22 with one cabinet: "sides" for "sides and strips", "touching the sides or the trim" for "touching the strips or the trim". Step 16 carries no digit (FC-D21).
   - Step 22: when the cabinets are shallower than the box, "Each leaves {D − cd} free at the back." is added.
   - Step 23: "steps {first} to {last}" run from "Build the base frame" to "Slide in the cabinets"; "cabinet" when `cabinetsPerUnit` is 1.
   - Step 25: the line is `cline` (FC-D10).

   1. Measure your cabinets: "Measure every cabinet and use the largest: 15" wide, 19" deep and 27 1/2" tall. Same numbers? Carry on." Check: "Different numbers: change the cabinet sizes on the plan before you cut."
   2. Measure your saw: "Measure your miter saw from the bottom of its base to the top of its table: 3 3/4". Same number? Carry on." Check: "Different number: change the saw drop on the plan before you cut."
   3. Rip the plywood: "Rip the plywood into strips 23 15/16" and 4" wide, as the sheet layout shows." Caution: "Long rips: support both sides of the cut and run the saw against a straight guide."
   4. Crosscut the box parts: "Crosscut 4 sides (A) at 28 1/2", 2 bottoms (B) at 46 13/16", 2 tops (C) at 48 1/4" and 8 strips (D) at 27 3/4"."
   5. Cut the MDF tops: "Rip the MDF in half, 23 15/16" wide, and cut 2 MDF tops (Q) 48 1/4" by 23 15/16", and the saw shelf (E) at 30" from what's left."
   6. Cut the laminate: "Cut 2 laminate tops (F) 50 1/4" by 25 3/16", and the shelf laminate (G) 30 1/2" by 25 3/16". Each is 1/2" bigger than its top both ways, so you can trim it flush later." Caution: "Laminate chips and splinters: cut it with a fine-tooth blade, face down under a circular saw, and wear eye protection."
   7. Cut the 2x4 base parts: "From 2x4, cut 4 base rails (H) at 48 1/4" and 8 cross pieces (J) at 17 15/16", and 2 shelf cleats (K) at 23 15/16"."
   8. Cut the feet: "From 4x4, cut 8 feet (L), each 7" long." Caution: "Short blocks: clamp the 4x4 to the saw's fence and keep your hands clear of the blade."
   9. Cut the trim: "From 1x2, cut 2 front trims (M) at 49 3/4" and 4 end trims (T) at 24 11/16", mitered 45 degrees where they meet at the front corners, lengths to the long point. Cut the shelf band (N) square at 30"."
   10. Build the base frame: "Set two base rails (H) on edge and fit a cross piece (J) between them at each end and one centered at 16 3/16" and 32 1/16" from the left end, so the frame is 20 15/16" deep. Drive two 3 1/2" screws through the rail into each end of each cross piece." Check: "Measure both diagonals. They should match within 1/16"."
   11. Screw in the feet: "Turn the frame upside down on a flat floor. Stand a foot (L) in each inside corner, flat on the floor. Drive two 3 1/2" screws through the rail and two through the cross piece into each foot." Check: "Turn it over where the bench will go. It should sit flat without rocking."
   12. Drill the pocket holes: "Set the pocket hole jig for 3/4" stock and drill 5 along each end of the bottom (B) on its underside, 5 along the top edge of each side (A) on its inside face and two at each end of every strip (D) on one face." Check: "Lay the parts out. Every hole should be on a face the base, the top or a cabinet will hide."
   13. Mark the strip lines: "Square a line across the inside face of the bottom (B) at 15 1/8" and 31" from its left end, and of the top (C) at 15 7/8" and 31 11/16". Each line is a strip's left face."
   14. Join the sides to the bottom: "Work with the box lying on its back. Glue each end of the bottom (B) to the inside face of a side (A), flush at the bottom, front and back, and drive 5 pocket screws 1 1/4" long into each side." Check: "Hold a framing square in each corner. Each side should be square to the bottom."
   15. Set in the strips: "Glue a strip (D) on edge at each line, one flush with the front and one flush with the back, its pocket holes facing the same way. Drive two pocket screws 1 1/4" long through each strip into the bottom." Check: "Hold a square against each strip. It should stand square to the bottom."
   16. Screw on the top: "Glue the top edges of the sides and strips and set the top (C) on them, flush all round. Drive pocket screws through every hole in the sides and strips into the top." Check: "Measure both diagonals of the front. They should match within 1/16"."
   17. Fix the box to the base: "With a helper, stand the box up and set it on the base, flush at the back and both ends. The base stops 3" short of the box's front, leaving room for your toes. Drive two 2" screws down through the bottom into each rail in every bay."
   18. Glue down the MDF top: "Spread glue on the top (C) and set the MDF top (Q) on it, flush all round. Screw it down with 18 screws 1 1/4" long, 1" in from the edges and no more than 8" apart, heads countersunk flush." Check: "Run a hand over every screw head. None should stand proud, or it will show through the laminate."
   19. Nail on the trim: "Glue and nail the front trim (M) across the front and an end trim (T) on each end, miters closed and tops flush with the MDF (Q), with 15 brad nails 1 1/4" long. Leave the back bare." Check: "Slide a straightedge across each joint. The trim should sit flush with the MDF; sand down any high spot."
   20. Glue down the laminate: "Brush contact cement on the MDF and trim and on the back of the laminate (F), and let both dry until they don't stick to a knuckle. Lay dowels across the top, set the laminate on them overhanging all round, and pull them out from the middle. Roll it down hard with a J-roller, middle out." Check: "Tap the top all over. A hollow sound is a loose spot: roll it again, pressing harder." Caution: "Contact cement fumes: open the door and keep flames away. The laminate grabs on first touch, so place it once."
   21. Trim the laminate flush: "Run a router with a flush-trim bit round the edge, its bearing on the trim and the back of the MDF, until the laminate is flush all round. Ease the sharp edge with a file." Caution: "Wear eye protection, and feed the router counterclockwise round the top so it doesn't pull away from you."
   22. Slide in the cabinets: "With a helper, slide a cabinet into each bay, its front flush with the front of the box. Each leaves 4 15/16" free at the back." Check: "Each drawer should open without touching the strips or the trim."
   23. Build the second unit: "Build the second unit the same way, steps 10 to 22, with another 3 cabinets."
   24. Set the units apart: "With a helper, stand the second unit's box 30" from the first's, fronts in line. Lay the saw shelf (E) flat on the floor between them as a spacer, then lift it out." Check: "Lay a level across both counters. Shim under the base until it reads level."
   25. Screw on the shelf cleats: "Mark a line 25 7/16" up from the bottom edge of each side (A) facing the station. Glue and screw a cleat (K) on edge with its top on the line, flush front and back, with 5 screws 2" long." Caution: "Use 2" screws here. Longer ones come through the side into the cabinet bay."
   26. Nail on the shelf band: "Lift the saw shelf (E) onto sawhorses. Glue its front edge and nail the shelf band (N) across it with 5 brad nails 1 1/4" long, its top flush with the shelf."
   27. Laminate the saw shelf: "Glue the shelf laminate (G) to the shelf and its band with contact cement and roll it down hard, as on the top. Trim it flush all round with the router."
   28. Fit the saw shelf: "Set the saw shelf (E) on the cleats (K), flush front and back, and drive 5 screws 1 5/8" long down into each cleat." Check: "Lay a level on the shelf. It should read level both ways."
   29. Bolt down the saw: "Center the saw on the shelf and mark through the 4 holes in its base. Drill a 3/8" hole at each mark and bolt the saw down with 5/16" by 3" bolts, a washer each side and a lock nut under the shelf." Check: "Lay a straightedge from one counter across the saw table to the other. It should touch all three." Caution: "Unplug the saw before you drill or bolt it down."
   30. Park the shop vac: "Park the shop vac in the open bay under the saw shelf."
4. **Fasteners** (FC-D29, counts by FC-D30's rule `S(L, p) = max(2, ceil((L − 4) / p) + 1)`). Each step that fastens names its hardware with code and count; the build's totals are the sum over its steps. Hardware codes and names, each with a price row in EP-Plan-Engine CR-37 (`wall-screw`, `wood-glue`, `wood-screw-1-5-8in`, `saw-bolt` already there; the rest, `pocket-screw-1-1-4in` among them, added there for this plan):

   | Code | Name | Steps (default numbering) | Count in the step |
   |---|---|---|---|
   | `wall-screw` | 1/4 x 3 1/2 in flat-head structural screws (FC-D40) | 10, 11, and in 23 | 10: `4·(n + 1)`; 11: 4 per foot |
   | `pocket-screw-1-1-4in` | #8 x 1 1/4 in coarse-thread pocket screws (FC-D50) | 14, 15, 16, and in 23 | 14: `2·S(D, 6)`; 15: 2 per strip; 16: `2·S(D, 6)` + 2 per strip |
   | `wood-screw-1-5-8in` | #8 x 1 5/8 in flat-head wood screws | 28 | `2·S(D, 6)` |
   | `wood-screw-2in` | #8 x 2 in flat-head wood screws | 17, 25, and in 23 | 17: `4·n`; 25: `2·S(D, 6)` |
   | `wood-screw-1-1-4in` | #8 x 1 1/4 in flat-head wood screws | 18, and in 23 | `2·S(W, 8) + 2·(S(D, 8) − 2)` |
   | `brad-1-1-4in` | 1 1/4 in brad nails (18 gauge) | 19, 26, and in 23 | 19: `S(W + 2·bt, 8) + 2·S(D + bt, 8)`, or `2·S(half, 8) + 2·S(D + bt, 8)` when split; 26: `S(G, 8)` |
   | `contact-cement` | Contact cement (one can for the whole build; CR-37 sets the size) | 20 only | 1 |
   | `wood-glue` | Wood glue | 14 only (FC-D37) | 1 |
   | `saw-bolt` | 5/16 x 3 in hex bolt with two flat washers and a nylon lock nut | 29 | 4 |

   "Build the second unit" carries the sum of steps 10 to 19's hardware for unit 2, without glue or contact cement. Default totals (FC-GC-01): 64 `wall-screw`, 72 `pocket-screw-1-1-4in`, 10 `wood-screw-1-5-8in`, 34 `wood-screw-2in`, 36 `wood-screw-1-1-4in`, 35 `brad-1-1-4in`, 4 `saw-bolt`, 1 contact cement, 1 glue.
5. **Step views.** Every step carries the camera view `(0.7, 0.45, 1)`, which is also the plan's default view (FC-D24; EP-Builds-and-Guide ST-06).
6. **Part steps.** Each part's step number moves to the step that adds it in requirement 1. Parts, sizes, positions, letters and explode offsets don't change from ST-01. Step 17 adds no part: the box parts already stand where the model draws them.
7. **Sample step (note only).** The expected sample is "Screw on the top" (FC-D21): it shows an assembly action with no measurement in its words. The 0.7 money epic adds the flag; this story adds nothing for it.
8. **Golden cases.** Every case's `steps` and `hardware` are checked; FC-GC-01's `stepDetails` (phase, caption, check, caution, people and the step's hardware) are checked line for line.
9. **Version.** The plan stays `file-cabinet-workbench@1`: it has never been released, and no build of it is saved anywhere.
10. **Plan content** (EP-Plan-Engine CR-27), drafts Robert may edit, from the design page's lists and this epic's decisions:
    - `shortName`: "workbench".
    - `glance`: `people` "2 for lifting" with note "One person for most steps; a helper to stand the box and slide cabinets in"; `time` "One to two weekends"; `skill` "Beginner plus" with note "New skill: ripping plywood against a straight guide". No `holds` fact: no C1X plan states a load (PRODUCT-RULES 21).
    - `assembly`, in build order; a letter not in the build is dropped from its entry, and an entry left with none is dropped:
      - H, J: "The base frame lifts the box off the floor, with a cross piece under each strip to carry it, and stops 3 in short of the front so your toes fit under the counter."
      - L: "The 4x4 feet stand in the frame's inside corners, so the frame and the box both bear on them, and you can shim under them on an uneven floor. A bench over 6 ft long gets a pair in the middle too."
      - A, B: "The sides sit outside the bottom, so the bottom carries the cabinets and the sides carry the top. Pocket screws from hidden faces join them."
      - D: "A strip stands at the front and the back of every gap, so the top is held at the corners of every bay."
      - C: "The top covers the sides and strips, and sits clear of the cabinets."
      - Q: "The MDF top is glued and screwed to the plywood top, for a thick, flat counter."
      - M, T: "The 1x2 trim wraps the front and both ends of the top and covers the plywood and MDF edges."
      - F, G: "Plastic laminate, stuck down with contact cement and trimmed flush, gives a hard, smooth face that glue and paint wipe off."
      - E, K: "The saw shelf sits on two cleats, set so the saw's table lands level with the counter."
      - N: "The pine band covers the saw shelf's front edge."
    - `tools` (and the use line the dev review asks CR-27 to add, where CR-27 has it):
      - Circular saw and a straight guide: required; use "Ripping and crosscutting the plywood, MDF and laminate"; cheaper "Most home centers will rip the sheets to width for you if you bring the sheet layout."
      - Miter saw: helpful; use "Cutting the 2x4s, the 4x4 feet and the trim's miters"; cheaper "A circular saw and a speed square do it too; cut a 4x4 from two sides."
      - Drill and driver: required; use "Pilot holes, countersinks and every screw"; cheaper "One drill works if you swap between the drill bit and the driver bit."
      - Pocket hole jig: required; use "Drilling the pocket holes that join the box"; cheaper "A single-hole jig does the job, one hole at a time."
      - Countersink bit: required; use "Setting screw heads flush in the plywood and MDF".
      - Router and a flush-trim bit: required; use "Trimming the laminate flush with the trim"; cheaper "A small laminate trimmer does the same job."
      - J-roller: required; use "Rolling the laminate down"; cheaper "A rolling pin, pressed hard, works too."
      - Paint roller or brush: required; use "Spreading the contact cement"; cheaper "A cheap foam roller you throw away after."
      - Level and square: required; use "Checking the box, the base and the saw shelf"; cheaper "A long straight board checks flat in place of a long level."
      - Hammer and a nail set: required; use "Nailing on the trim and the shelf band"; cheaper "A brad nailer is faster if you have one."
      - Wrench or socket set: required for the miter saw station; use "Bolting down the saw".
      - Clamps: helpful; use "Holding the feet for cutting and the strips while the screws go in".
    - `finishing`:
      - "Ease the trim": "Ease the sharp edges of the trim and the laminate with sandpaper or a file."
      - "Seal the plywood": "Seal the plywood's back edges with a coat of clear finish so shop spills don't soak in."
      - "Seal the bottom": "On a concrete floor, seal the bottom of each foot, or of the frame if it sits on the floor, so it doesn't soak up damp."
    - `questions`:
      - "What cabinets work?": "Any desk pedestal or small file cabinet that stands on its own, 12 to 18 in wide, 18 to 30 in deep and 24 to 30 in tall. Used ones are often cheap secondhand. Measure the largest one and enter its size; every bay is cut to fit it."
      - "Do I build any drawers?": "No. The cabinets come with their drawers, are made to last, and slide in and out of their bays."
      - "How tall should a workbench be?": "Many people like the top near their wrist with their arms hanging, often 34 to 38 in. This plan's height comes from your cabinets and the base height, so check it on the plan before you build."
      - "How high is the counter?": "Your cabinet height plus the base and about 2 1/2 in for the box and the top: 37 1/16 in with 27 1/2 in cabinets on the 7 in base."
      - "Do the drawers still open?": "Yes. Each cabinet slides into its own bay with room each side and above, and the top and its trim sit clear of the top drawer."
      - "What is the miter saw station?": "A lower shelf between two units that holds a miter saw with its table level with the counter, so long boards rest on both sides. The shop vac parks underneath."
      - "Why laminate on top?": "It's hard, smooth and easy to wipe clean, and glue and paint pop off it. The MDF under it keeps it flat."
      - "Can I take a cabinet out later?": "Yes. Nothing holds a cabinet in: slide it out of its bay the way it went in."
11. Not in this story: tools per step, right and wrong panels, dimension labels drawn in a step, pointing the cut steps at the sheet and board layouts by letter (a later change, once the build page draws them), and a load limit (none on any plan, PRODUCT-RULES 21).

## Assumptions
- ST-01 is merged: every part, letter and id exists.
- EP-Plan-Engine CR-21 and CR-27 are released, and EP-Builds-and-Guide ST-06 is merged into `release/0.6.0`.
- EP-Plan-Engine CR-37 is merged, with the rows this story adds to it (FC-D29), so every hardware code above has a price row (EP-Plan-Engine CR-25 fails the shopping list otherwise).

## Acceptance criteria
1. **ST-02.AC1** Given FC-GC-01, when configured, then the steps are the 30 in requirement 1, in order, with those phases, and every step passes the CR-21 shared step check.
2. **ST-02.AC2** Given FC-GC-01, then step 10 adds exactly `u1-rail-back`, `u1-rail-front` and the four `u1-cross-` parts; step 15 adds exactly the four `u1-strip-` parts; step 22 adds exactly the three `u1-cabinet-` groups; step 23 adds every `u2-` part and no other part.
3. **ST-02.AC3** Given FC-GC-01, then every step's caption, check, caution, people count and hardware equal `expected.stepDetails`, step 4's caption names 4 sides (A), 2 bottoms (B), 2 tops (C) and 8 strips (D), and step 5's 2 MDF tops (Q) and the saw shelf (E), with the lengths in `expected.cutList`.
4. **ST-02.AC4** Given FC-GC-02 (one unit), then there is no "Measure your saw", "Build the second unit" or miter saw station step, and the steps run 1 … 21 with no gap.
5. **ST-02.AC5** Given FC-GC-10 (six cabinets in one box), then there are 21 steps and no "Build the second unit"; "Cut the laminate", "Cut the trim", "Nail on the trim" and "Glue down the laminate" name the halves (requirement 3); "Nail on the trim" adds `u1-trim-front-1` and `-2` and "Glue down the laminate" adds `u1-laminate-1` and `-2`; and its `hardware` has `brad-1-1-4in` 22.
6. **ST-02.AC6** Given FC-GC-08 (one cabinet), then "Mark the strip lines" and "Set in the strips" are left out, there are 19 steps, and step 9's caption ("Build the base frame") has no marks.
7. **ST-02.AC7** Given FC-GC-02 (box 48 1/4 wide), then "Screw in the feet" puts a foot in each of the four inside corners and no others (FC-D8); given FC-GC-10 (box 95 13/16 wide), it adds two against the right side of the fourth cross piece, one at each rail, and its `wall-screw` count is 24 (FC-D52); given FC-GC-09 (base height 3 1/2), there is no "Cut the feet" or "Screw in the feet" step and no `wall-screw` for feet.
8. **ST-02.AC8** Given every golden case, then each step's hardware codes are those in requirement 4, and the build's hardware totals equal `expected.hardware` and the sum of the steps' counts.
9. **ST-02.AC9** Given every golden case, then every step and the plan carry the view `(0.7, 0.45, 1)`.
10. **ST-02.AC10** Given every golden case, then each part's step is the step that adds it, and parts, sizes, positions, letters and explode offsets equal ST-01's.
11. **ST-02.AC11** Given FC-GC-01, then step 16's title is "Screw on the top" and its caption contains no digit.
12. **ST-02.AC12** Given the plan detail and FC-GC-01, then `shortName`, `glance`, `tools`, `finishing` and `questions` are requirement 10's, `assembly` covers every letter in the build exactly once, and given FC-GC-02 (no station), `assembly` has no E, G, K or N and no empty entry.

## Questions
None. Robert may reword any line.

## Implementation notes
**Built.** `FileCabinetWorkbenchSteps` (the steps, each part's step, the hardware totals) and `FileCabinetWorkbenchContent` (glance, assembly, tools, finishing, questions). The temporary steps of ST-01 Req 12 are gone, and with them the test `ST01_AC16`.

**Decisions the story left open.**
- **Counts per step** are on the engine's step (`AssemblyStep.HardwareCounts`), and the build's totals are their sum. The API still sends a step's codes only, as before; sending the counts would be a follow-up.
- **Halves (FC-D54).** The shorter right laminate and trim halves have their own letters (U, V), which requirement 10 doesn't list: U joins the F, G sentence and V joins M, T. Where the halves differ, captions name both ("the laminate half (F) ... and the laminate half (U) ..."); where they match, "2 laminate halves (F)".
- **Deeper cabinets.** When the box is deeper than 23 15/16 in, step 5 says "Rip the MDF 30\" wide" without "in half", which would be wrong there.
- **One laminate piece** reads "It is 1/2\" bigger", not "Each is".
- **Wrench or socket set** is marked required. The tool list is per plan, not per build, so it also shows for one box; its use line is "Bolting down the saw".
- **Saw and vac.** Every part needs a step, so the saw belongs to "Bolt down the saw" and the vac to "Park the shop vac".

**Tests.** `ST02_AC1` to `ST02_AC13` in `FileCabinetWorkbenchStepsTests`, and `ST02_AC12` (plan detail) in `FileCabinetWorkbenchApiTests`. AC10's "equal ST-01's" is ST-01's cut list, fit and explode tests, unchanged.
13. **ST-02.AC13** Given FC-GC-01, then step 12 "Drill the pocket holes" adds no part and carries no hardware, and every box joint in steps 14, 15 and 16 uses `pocket-screw-1-1-4in` and no `wood-screw-1-5-8in`; the only `wood-screw-1-5-8in` is step 28's.

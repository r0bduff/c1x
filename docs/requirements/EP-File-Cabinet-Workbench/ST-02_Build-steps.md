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
| Design refs | [decisions.md](decisions.md) FC-D15, FC-D20 to FC-D24, FC-D27 to FC-D32, FC-D35, FC-D37; [golden-cases.json](golden-cases.json); C1X plan writing guide §3 to §5; the revised design's Workbench page (hardware, tools, finishing and FAQ lists); EP-Tote-Wall CR-09 (the same kind of change for the tote wall) |

## Intent
To describe the workbench build as short, one action steps in phases, each with the words, fasteners and camera view a builder needs, so the step player can walk someone through it in the garage, because ST-01 leaves the plan with the concept's seven broad steps and no hardware.

## Definition of done
This story is complete when the default build returns its 26 steps in eight phases with captions built from its own numbers, the list adapts to the layout and the cabinet count, every fastener a step uses is in the hardware list with its count, every step passes the shared step check, and the plan carries its CR-27 content.

## Verified when
1. The default build (FC-GC-01) returns the 26 titles in requirement 1, in order, and every caption, check, caution, people count and step hardware equals FC-GC-01's `stepDetails`.
2. A one unit build has 17 steps (FC-GC-02): no saw, no second unit. One unit of one cabinet has 15 (FC-GC-08): no strip lines, no strips.
3. Every golden case's hardware totals equal its `expected.hardware`.

## Requirements
1. **The steps** (titles and captions are drafts Robert may edit; FC-D25). Each step names its phase, title, the parts it adds or works on, people and extras. Letters are FC-D15's. "Unit 1" parts are the `u1-` parts. The box is built on its back, then set on the base (FC-D28).

   | # (default) | Phase | Title | Adds | Works on | People | Extras | Only when |
   |---|---|---|---|---|---|---|---|
   | 1 | Prepare | Measure your cabinets | | `u1-cabinet-1` | 1 | check | |
   | 2 | Prepare | Measure your saw | | every saw part | 1 | check | `two-units-saw` |
   | 3 | Cut | Rip the plywood | | every A to E | 1 | caution | |
   | 4 | Cut | Crosscut the box parts | | every A to E | 1 | | |
   | 5 | Cut | Cut the hardboard | | every F, G | 1 | | |
   | 6 | Cut | Cut the 2x4 base parts | | every H, J, K | 1 | | |
   | 7 | Cut | Cut the feet | | every L | 1 | caution | |
   | 8 | Cut | Cut the front bands | | every M, N | 1 | | |
   | 9 | Base | Build the base frame | unit 1 H, J | | 1 | check | |
   | 10 | Base | Screw on the feet | unit 1 L | | 1 | check | |
   | 11 | Box | Mark the strip lines | | `u1-bottom`, `u1-top` | 1 | | `cabinetsPerUnit` > 1 |
   | 12 | Box | Join the sides to the bottom | `u1-bottom`, unit 1 A | | 1 | check | |
   | 13 | Box | Set in the strips | unit 1 D | | 1 | check | `cabinetsPerUnit` > 1 |
   | 14 | Box | Screw on the top | `u1-top` | | 1 | check | |
   | 15 | Box | Fix the box to the base | | every unit 1 A to D | 2 | | |
   | 16 | Cabinets | Slide in the cabinets | unit 1 cabinets | | 2 | check | |
   | 17 | Top | Fix the hardboard | `u1-hardboard` | | 1 | | |
   | 18 | Top | Nail on the front band | `u1-band` | | 1 | check | |
   | 19 | Second unit | Build the second unit | every `u2-` part and cabinet | | 2 | | two units |
   | 20 | Saw station | Set the units apart | | every unit 2 part, `station-shelf` | 2 | check | `two-units-saw` |
   | 21 | Saw station | Screw on the shelf cleats | K | | 1 | caution | `two-units-saw` |
   | 22 | Saw station | Fit the saw shelf | E | | 1 | check | `two-units-saw` |
   | 23 | Saw station | Fix the shelf hardboard | G | | 1 | | `two-units-saw` |
   | 24 | Saw station | Nail on the shelf band | N | | 1 | | `two-units-saw` |
   | 25 | Saw station | Bolt down the saw | the saw | | 1 | check, caution | `two-units-saw` |
   | 26 | Saw station | Park the shop vac | the vac | | 1 | | `two-units-saw` |

2. **Steps that drop out.** Steps marked "Only when" are left out otherwise; steps are renumbered 1 … n with no gaps. Totals: `two-units-saw` 26, `two-units` 18, `one-unit` 17; with one cabinet per unit, two fewer (steps 11 and 13): 24, 16 and 15.
3. **Captions** (drafts; `{…}` are the build's own values in the Cut style, PE-D23, `"` as the inch mark, PE-D5; counts as digits; a kind with no parts in the build is left out of its sentence, and a kind with one part is written "the …" with no count). FC-GC-01's `stepDetails` holds every caption below with the default's numbers; where this list and the case differ, the case wins.
   1. "Measure every cabinet and use the largest: {cw} wide, {cd} deep and {ch} tall. Same numbers? Carry on." Check: "Different numbers: change the cabinet sizes on the plan before you cut."
   2. "Measure your miter saw from the bottom of its base to the top of its table: {sd}. Same number? Carry on." Check: "Different number: change the saw drop on the plan before you cut."
   3. "Rip the plywood into strips {cd} and {s} wide, as the sheet layout shows." With one cabinet per unit there are no strips: "Rip the plywood into strips {cd} wide, as the sheet layout shows." Caution: "Long rips: support both sides of the cut and run the saw against a straight guide."
   4. "Crosscut {qty} sides (A) at {hs}, {qty} bottoms (B) at {W − 2P}, {qty} tops (C) at {W}, {qty} strips (D) at {ls} and the saw shelf (E) at {G}." Each size is the one across the rip, never the depth: with deep, short cabinets a side can be longer across the rip than up it.
   5. "Cut {qty} hardboard tops (F) {W} by {cd}, and the shelf hardboard (G) {G} by {cd}."
   6. "From 2x4, cut {qty} base rails (H) at {l} and {qty} cross pieces (J) at {l}, and 2 shelf cleats (K) at {l}."
   7. "From 4x4, cut {qty} feet (L), each {F} long." Caution: "Short blocks: clamp the 4x4 to the saw's fence and keep your hands clear of the blade."
   8. "From 1x2, cut {qty} front bands (M) at {l}, and the shelf band (N) at {l}."
   9. "Set two base rails (H) on edge and fit a cross piece (J) between them at each end and one centered at {marks} from the left end. Drive two 3" screws through the rail into each end of each cross piece." Marks: each strip's center from the unit's left end; "and one centered at … from the left end" is left out with one cabinet. Check: "Measure both diagonals. They should match within 1/16"."
   10. "Turn the frame upside down and set a foot (L) on each corner, flush with the outside faces, and one at the middle of each rail. Drive two 5" structural screws through each foot into the frame." ", and one at the middle of each rail" only when `W` > 36. Check: "Turn it over where the bench will go. It should sit flat without rocking."
   11. "Square a line across the inside face of the bottom (B) at {bottom marks} from its left end, and of the top (C) at {top marks}. Each line is a strip's left face." Bottom mark k: `k·sw + (k − 1)·P`; top mark k: the bottom mark plus `P`.
   12. "Work with the box lying on its back. Glue and screw a side (A) over each end of the bottom (B), flush at the bottom, front and back, with {S(cd, 6)} screws 1 5/8" long per side." Check: "Hold a framing square in each corner. Each side should be square to the bottom."
   13. "Glue a strip (D) on edge at each line, one flush with the front and one flush with the back. Drive two 1 5/8" screws through the bottom into each strip, heads countersunk flush." Check: "Hold a square against each strip. It should stand square to the bottom."
   14. "Glue the top edges of the sides and strips and set the top (C) on them, flush all round. Screw through the top into each side and strip, spaced as on the bottom." With one cabinet: "Glue the top edges of the sides …" and "into each side". No digit in the caption (FC-D21). Check: "Measure both diagonals of the front. They should match within 1/16"."
   15. "With a helper, stand the box up and set it on the base, flush at the back and both ends. Drive two 2" screws down through the bottom into each rail in every bay."
   16. "With a helper, slide a cabinet into each bay, its front flush with the front of the box." Check: "Each drawer should open without touching the strips." (With one cabinet: "… without touching the sides.")
   17. "Lay the hardboard top (F) on the top (C), smooth face up and flush all round. Fix it with {n} screws 1" long, 1/2" in from the edges and no more than 8" apart, so it can be lifted off and replaced."
   18. "Glue the front edge of the top (C) only, then nail the front band (M) across the front with {n} brad nails 1 1/4" long, its top flush with the hardboard (F)." Check: "Open the top drawer of each cabinet. It should clear the band."
   19. "Build the second unit the same way, steps {first} to {last}, with another {n} cabinets." First is "Build the base frame", last "Nail on the front band".
   20. "With a helper, stand the second unit {G} from the first, fronts in line. Lay the saw shelf (E) flat on the floor between them as a spacer, then lift it out." Check: "Lay a level across both counters. Shim under the feet until it reads level."
   21. "Mark a line {hs − sd} up from the bottom edge of each side (A) facing the station. Glue and screw a cleat (K) on edge with its top on the line, flush front and back, with {S(cd, 6)} screws 2" long." Caution: "Use 2" screws here. Longer ones come through the side into the cabinet bay."
   22. "Set the saw shelf (E) on the cleats (K), flush front and back, and drive {S(cd, 6)} screws 1 5/8" long down into each cleat." Check: "Lay a level on the shelf. It should read level both ways."
   23. "Lay the shelf hardboard (G) on the saw shelf (E), smooth face up, and fix it with {n} screws 1" long round the edges, as on the top."
   24. "Glue the shelf's front edge and nail the shelf band (N) across it with {n} brad nails 1 1/4" long, its top flush with the hardboard (G)."
   25. "Center the saw on the shelf and mark through the 4 holes in its base. Drill a 3/8" hole at each mark and bolt the saw down with 5/16" by 3" bolts, a washer each side and a lock nut under the shelf." Check: "Lay a straightedge from one counter across the saw table to the other. It should touch all three." Caution: "Unplug the saw before you drill or bolt it down."
   26. "Park the shop vac in the open bay under the saw shelf."
4. **Fasteners** (FC-D29, counts by FC-D30's rule `S(L, p) = max(2, ceil((L − 4) / p) + 1)`). Each step that fastens names its hardware with code and count; the build's totals are the sum over its steps. Hardware codes and names, each with a price row in EP-Plan-Engine CR-37 (`wood-glue`, `wood-screw-1-5-8in`, `hardboard-screw`, `saw-bolt` already there; the rest added there for this plan):

   | Code | Name | Steps (default numbering) | Count in the step |
   |---|---|---|---|
   | `screw-3in` | 3 in construction screws (already seeded) | 9, and in 19 | `4·(n + 1)` |
   | `structural-screw-5in` | 1/4 x 5 in structural wood screws | 10, and in 19 | 2 per foot |
   | `wood-screw-1-5-8in` | #8 x 1 5/8 in flat-head wood screws | 12, 13, 14, 22, and in 19 | 12: `2·S(cd, 6)`; 13: 2 per strip; 14: `2·S(cd, 6)` + 2 per strip; 22: `2·S(cd, 6)` |
   | `wood-screw-2in` | #8 x 2 in flat-head wood screws | 15, 21, and in 19 | 15: `4·n`; 21: `2·S(cd, 6)` |
   | `hardboard-screw` | #6 x 1 in flat-head wood screws | 17, 23, and in 19 | `2·S(L, 8) + 2·(S(cd, 8) − 2)` for a hardboard `L` long |
   | `brad-1-1-4in` | 1 1/4 in brad nails (18 gauge) | 18, 24, and in 19 | `S(L, 8)` for a band `L` long |
   | `wood-glue` | Wood glue | 12 only (FC-D37) | 1 |
   | `saw-bolt` | 5/16 x 3 in hex bolt with two flat washers and a nylon lock nut | 25 | 4 |

   "Build the second unit" carries the sum of steps 9 to 18's hardware for unit 2, without glue. Default totals (FC-GC-01): 82 `wood-screw-1-5-8in`, 34 `wood-screw-2in`, 32 `screw-3in`, 24 `structural-screw-5in`, 50 `hardboard-screw`, 19 `brad-1-1-4in`, 4 `saw-bolt`, 1 glue.
5. **Step views.** Every step carries the camera view `(0.7, 0.45, 1)`, which is also the plan's default view (FC-D24; EP-Builds-and-Guide ST-06).
6. **Part steps.** Each part's step number moves to the step that adds it in requirement 1. Parts, sizes, positions, letters and explode offsets don't change from ST-01. Step 15 adds no part: the box parts already stand where the model draws them.
7. **Sample step (note only).** The expected sample is "Screw on the top" (FC-D21): it shows an assembly action with no measurement in its words. The 0.7 money epic adds the flag; this story adds nothing for it.
8. **Golden cases.** Every case's `steps` and `hardware` are checked; FC-GC-01's `stepDetails` (phase, caption, check, caution, people and the step's hardware) are checked line for line.
9. **Version.** The plan stays `file-cabinet-workbench@1`: it has never been released, and no build of it is saved anywhere.
10. **Plan content** (EP-Plan-Engine CR-27), drafts Robert may edit, from the design page's lists and this epic's decisions:
    - `shortName`: "workbench".
    - `glance`: `people` "2 for lifting" with note "One person for most steps; a helper to stand the box and slide cabinets in"; `time` "One to two weekends"; `skill` "Beginner plus" with note "New skill: ripping plywood against a straight guide". No `holds` fact: no C1X plan states a load (PRODUCT-RULES 21).
    - `assembly`, in build order; a letter not in the build is dropped from its entry, and an entry left with none is dropped:
      - H, J: "The base frame lifts the box off the floor, with a cross piece under each strip to carry it."
      - L: "The 4x4 feet raise the frame, so you can slide shims under it on an uneven floor."
      - A, B: "The sides sit outside the bottom, so the bottom carries the cabinets and the sides carry the top."
      - D: "A strip stands at the front and the back of every gap, so the top is held at the corners of every bay."
      - C: "The top covers the sides and strips, and sits clear of the cabinets."
      - F, G: "The hardboard is screwed down only at its edges, so you can lift it off and replace it when it's worn."
      - M, N: "The pine bands cover the plywood's front edges and take the knocks."
      - E, K: "The saw shelf sits on two cleats, set so the saw's table lands level with the counter."
    - `tools` (and the use line the dev review asks CR-27 to add, where CR-27 has it):
      - Circular saw and a straight guide: required; use "Ripping and crosscutting the plywood and hardboard"; cheaper "Most home centers will rip the sheets to width for you if you bring the sheet layout."
      - Miter saw: helpful; use "Cutting the 2x4s, the 4x4 feet and the bands"; cheaper "A circular saw and a speed square do it too; cut a 4x4 from two sides."
      - Drill and driver: required; use "Pilot holes, countersinks and every screw"; cheaper "One drill works if you swap between the drill bit and the driver bit."
      - Countersink bit: required; use "Setting screw heads flush in the plywood and hardboard".
      - Level and square: required; use "Checking the box, the base and the saw shelf"; cheaper "A long straight board checks flat in place of a long level."
      - Hammer and a nail set: required; use "Nailing on the front bands"; cheaper "A brad nailer is faster if you have one."
      - Wrench or socket set: required for the saw station; use "Bolting down the saw".
      - Clamps: helpful; use "Holding the feet for cutting and the strips while the screws go in".
    - `finishing`:
      - "Wax the top": "Wax the hardboard top so glue and paint pop off it."
      - "Ease the bands": "Ease the sharp edges of the pine bands with sandpaper."
      - "Seal the plywood": "Seal the plywood ends with a coat of clear finish so shop spills don't soak in."
      - "Seal the feet": "On a concrete floor, seal the bottom of each foot so it doesn't soak up damp."
    - `questions`:
      - "What cabinets work?": "Any desk pedestal or small file cabinet that stands on its own, 12 to 18 in wide, 18 to 30 in deep and 24 to 30 in tall. Measure the largest one and enter its size; every bay is cut to fit it."
      - "How tall should a workbench be?": "Many people like the top near their wrist with their arms hanging, often 34 to 38 in. This plan's height comes from your cabinets, so check it on the plan before you build."
      - "How high is the counter?": "Your cabinet height plus about 9 in for the base, the box and the hardboard: about 36 1/2 in with the sample 27 1/2 in cabinets."
      - "Do the drawers still open?": "Yes. Each cabinet slides into its own bay with room each side and above, and the front band sits clear of the top drawer."
      - "What is the saw station?": "A lower shelf between two units that holds a miter saw with its table level with the counter, so long boards rest on both sides. The shop vac parks underneath."
      - "Why hardboard on top?": "It's cheap, smooth and hard. It's screwed down only at its edges, so when it's scarred you lift it off and screw down a new one."
      - "Can I take a cabinet out later?": "Yes. The front band hangs a little below the cabinet tops, so pull the band's nails, slide the cabinet out, and nail the band back on."
11. Not in this story: tools per step, right and wrong panels, dimension labels drawn in a step, pointing the cut steps at the sheet and board layouts by letter (a later change, once the build page draws them), and a load limit (none on any plan, PRODUCT-RULES 21).

## Assumptions
- ST-01 is merged: every part, letter and id exists.
- EP-Plan-Engine CR-21 and CR-27 are released, and EP-Builds-and-Guide ST-06 is merged into `release/0.6.0`.
- EP-Plan-Engine CR-37 is merged, with the rows this story adds to it (FC-D29), so every hardware code above has a price row (EP-Plan-Engine CR-25 fails the shopping list otherwise).

## Acceptance criteria
1. **ST-02.AC1** Given FC-GC-01, when configured, then the steps are the 26 in requirement 1, in order, with those phases, and every step passes the CR-21 shared step check.
2. **ST-02.AC2** Given FC-GC-01, then step 9 adds exactly `u1-rail-back`, `u1-rail-front` and the four `u1-cross-` parts; step 13 adds exactly the four `u1-strip-` parts; step 16 adds exactly the three `u1-cabinet-` groups; step 19 adds every `u2-` part and no other part.
3. **ST-02.AC3** Given FC-GC-01, then every step's caption, check, caution, people count and hardware equal `expected.stepDetails`, and step 4's caption names 4 sides (A), 2 bottoms (B), 2 tops (C), 8 strips (D) and the saw shelf (E) with the lengths in `expected.cutList`.
4. **ST-02.AC4** Given FC-GC-02 (one unit), then there is no "Measure your saw", "Build the second unit" or saw station step, and the steps run 1 … 17 with no gap.
5. **ST-02.AC5** Given FC-GC-04 (two units, no station), then there are 18 steps and the last is "Build the second unit", whose caption names steps 8 to 17.
6. **ST-02.AC6** Given FC-GC-08 (one cabinet), then "Mark the strip lines" and "Set in the strips" are left out, there are 15 steps, and step 9's caption has no marks.
7. **ST-02.AC7** Given FC-GC-02 (box 47 1/2 wide), then "Screw on the feet" names the middle feet; given FC-GC-03 (box 31 15/16 wide), it doesn't.
8. **ST-02.AC8** Given every golden case, then each step's hardware codes are those in requirement 4, and the build's hardware totals equal `expected.hardware` and the sum of the steps' counts.
9. **ST-02.AC9** Given every golden case, then every step and the plan carry the view `(0.7, 0.45, 1)`.
10. **ST-02.AC10** Given every golden case, then each part's step is the step that adds it, and parts, sizes, positions, letters and explode offsets equal ST-01's.
11. **ST-02.AC11** Given FC-GC-01, then step 14's title is "Screw on the top" and its caption contains no digit.
12. **ST-02.AC12** Given the plan detail and FC-GC-01, then `shortName`, `glance`, `tools`, `finishing` and `questions` are requirement 10's, `assembly` covers every letter in the build exactly once, and given FC-GC-02 (no station), `assembly` has no E, G, K or N and no empty entry.

## Questions
None. Robert may reword any line.

## Implementation notes
(filled in by the build agent)

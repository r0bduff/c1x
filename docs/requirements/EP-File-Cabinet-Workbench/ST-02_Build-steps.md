# ST-02: File cabinet workbench build steps

| Field | Value |
|---|---|
| Epic | EP-File-Cabinet-Workbench |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Size | M |
| Depends on | ST-01; EP-Plan-Engine CR-21, CR-27, EP-Builds-and-Guide ST-06; FC-D25 |
| Design refs | [decisions.md](decisions.md) FC-D15, FC-D20 to FC-D24; C1X plan writing guide §3 to §5; EP-Tote-Wall CR-09 (the same kind of change for the tote wall) |

## Intent
To describe the workbench build as short, one action steps in phases, each with the words, fasteners and camera view a builder needs, so the step player can walk someone through it in the garage, because ST-01 leaves the plan with the concept's seven broad steps and no hardware.

## Definition of done
This story is complete when the default build returns its 25 steps in eight phases with captions built from its own numbers, the list adapts to the layout, every fastener a step uses is in the hardware list, and every step passes the shared step check.

## Verified when
1. The default build (FC-GC-01) returns the 25 titles in requirement 1, in order, and step 4's caption names the box parts with the build's own sizes.
2. A one unit build has 16 steps: no saw, no second unit.
3. Every step has a phase, a caption, a people count and a camera view, and the hardware list totals what the steps use.

## Requirements
1. **The steps** (titles and captions are drafts for Robert to edit; FC-D25). Each step names its phase, title, the parts it adds (installs) or works on, people and extras. Letters are FC-D15's. "Unit 1" parts are the `u1-` parts.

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
   | 11 | Box | Screw down the bottom | `u1-bottom` | | 1 | | |
   | 12 | Box | Stand the sides | unit 1 A | | 1 | check | |
   | 13 | Cabinets | Slide in the cabinets | unit 1 cabinets | | 2 | check | |
   | 14 | Cabinets | Fit the strips | unit 1 D | | 1 | | |
   | 15 | Top | Screw down the top | `u1-top` | | 1 | | |
   | 16 | Top | Fix the hardboard | `u1-hardboard` | | 1 | | |
   | 17 | Top | Nail on the front band | `u1-band` | | 1 | | |
   | 18 | Second unit | Build the second unit | every `u2-` part and cabinet | | 2 | | two units |
   | 19 | Saw station | Set the units apart | | every unit 2 part | 2 | check | `two-units-saw` |
   | 20 | Saw station | Screw on the shelf cleats | K | | 1 | | `two-units-saw` |
   | 21 | Saw station | Fit the saw shelf | E | | 1 | | `two-units-saw` |
   | 22 | Saw station | Fix the shelf hardboard | G | | 1 | | `two-units-saw` |
   | 23 | Saw station | Nail on the shelf band | N | | 1 | | `two-units-saw` |
   | 24 | Saw station | Fix the saw down | the saw | | 1 | check, caution | `two-units-saw` |
   | 25 | Saw station | Park the shop vac | the vac | | 1 | | `two-units-saw` |

2. **Steps that drop out.** Steps marked "Only when" are left out otherwise; steps are renumbered 1 … n with no gaps. A step whose parts list is empty is left out (step 14 when `cabinetsPerUnit` is 1). Totals: `two-units-saw` 25, `two-units` 17, `one-unit` 16 (15 with one cabinet).
3. **Captions** (drafts; `{…}` are the build's own values in the Cut style, PE-D23, `"` as the inch mark, PE-D5; counts as digits):
   1. "Measure one cabinet at its widest point: {cw} wide, {cd} deep and {ch} tall. Same numbers? Carry on." Check: "Different numbers: change the cabinet sizes on the plan before you cut."
   2. "Measure your miter saw from the bottom of its base to the top of its table: {sd}. Same number? Carry on." Check: "Different number: change the saw drop on the plan before you cut."
   3. "Rip each 3/4 plywood sheet along its length into strips, as the sheet layout shows." Caution: "Long rips: support both sides of the cut and run the saw against a straight guide."
   4. "Crosscut {qty} sides (A) {w} by {l}, {qty} bottoms (B) {w} by {l}, {qty} tops (C) {w} by {l} and {qty} strips (D) {w} by {l}." With the station, before the full stop: ", and the saw shelf (E) {w} by {l}". A kind with no parts in the build is left out of the sentence.
   5. "Cut {qty} hardboard tops (F) {w} by {l}." With the station: "…, and the shelf hardboard (G) {w} by {l}."
   6. "From 2x4, cut {qty} base rails (H) at {l} and {qty} cross pieces (J) at {l}." With the station: "…, and 2 shelf cleats (K) at {l}."
   7. "From 4x4, cut {qty} feet (L), each {F} long." Caution: "Short blocks: clamp the 4x4 to the saw's fence and keep your hands clear of the blade."
   8. "From 1x2, cut {qty} front bands (M) at {l}." With the station: "…, and the shelf band (N) at {l}."
   9. "Set two base rails (H) on edge and screw a cross piece (J) between them at each end, and one centered at {marks} from the left end." (Marks: each strip's center from the unit's left end; "and one centered at …" is left out when there are no strips.) Check: "Measure both diagonals. They should match within 1/16"."
   10. "Screw a foot (L) under each corner of the frame, flush with the outside faces." When `W` > 36: "…, and one under the middle of each rail." Check: "Stand it where the bench will go. It should sit flat without rocking."
   11. "Glue and screw the bottom (B) onto the frame, {P} in from each end and flush front and back."
   12. "Stand a side (A) at each end, outside the bottom (B) and flush with it front and back. Glue and screw it to the bottom's edge." Check: "Hold a framing square in each corner. Each side should be square to the bottom."
   13. "Slide the {n} cabinets in, fronts flush with the front edge, leaving {P + 2c} between them for the strips." Check: "Each drawer should open without touching its neighbor."
   14. "Glue and screw a strip (D) to the bottom (B) between each pair of cabinets, flush with the front edge."
   15. "Set the top (C) over the sides and strips, flush front and back, and screw it down into the sides and each strip."
   16. "Lay the hardboard top (F) on the top (C), smooth face up and flush all round, and fix it with 1 in screws through the edges every 8 in, so it can be lifted off and replaced."
   17. "Glue and nail the front band (M) across the front, its top flush with the hardboard (F)."
   18. "Build the second unit the same way, steps {9} to {17}, with another {n} cabinets."
   19. "Stand the two units {G} apart, fronts in line." Check: "Measure the gap at the front and the back. They should match within 1/16"."
   20. "Screw a cleat (K) on edge to the inside face of each unit's side (A), its top {shY} up from the floor, flush front and back."
   21. "Set the saw shelf (E) on the cleats (K), flush front and back, and screw it down into each cleat."
   22. "Lay the shelf hardboard (G) on the saw shelf (E), smooth face up, and fix it the same way as the top."
   23. "Glue and nail the shelf band (N) across the front of the shelf, its top flush with the hardboard (G)."
   24. "Center the saw on the shelf and fix it down with bolts through the shelf at the holes in the saw's own base." Check: "Lay a straightedge from one counter across the saw table to the other. It should touch all three." Caution: "Unplug the saw before you fix it down."
   25. "Park the shop vac in the open bay under the shelf."
4. **Fasteners.** Each step that fastens names its hardware with type, size and count (writing guide rule 6). Hardware codes and names, from FC-D22: `screw-1-25in` "1 1/4 in screws #8 wood screws, uncoated (indoor)" (steps 11, 12, 14, 15, 21, and in 18); `screw-2-5in` "2 1/2 in screws `[TBD]`" (steps 9, 10, 20, and in 18); `wood-glue` "Wood glue" (steps 11, 12, 14, 17, 23, and in 18); `brad-1-25in` "1 1/4 in brad nails" (steps 17, 23, and in 18); hardboard fixing `[TBD: Q8]` (16, 22, and in 18); saw fixing `[TBD: Q9]` (24). Counts per step come from one spacing rule per joint, `[TBD: epic Question 7]`. The build's hardware totals equal the sum over its steps.
5. **Step views.** Every step carries the camera view `(0.7, 0.45, 1)`, which is also the plan's default view (FC-D24; EP-Builds-and-Guide ST-06).
6. **Part steps.** Each part's step number moves to the step that adds it in requirement 1. Parts, sizes, positions, letters and explode offsets don't change from ST-01.
7. **Sample step (note only).** The expected sample is "Screw down the top" (FC-D21): it shows an assembly action with no measurement in its words. The 0.7 money epic adds the flag; this story adds nothing for it.
8. **Golden cases.** Every case gains its step titles in order. FC-GC-01 also gains its captions with numbers, once Robert confirms the wording and the case's sizes.
9. **Version.** The plan stays `file-cabinet-workbench@1`: it has never been released, and no build of it is saved anywhere.
10. **Plan content** (EP-Plan-Engine CR-27): `shortName`, glance facts, one assembly note per letter, tools (required or helpful, with a cheaper way where there is one), finishing and up to eight questions, written from this epic's decisions and the concept model's notes. No family or personal story, no invented specs (`[TBD]` until known), plain words.
11. Not in this story: tools per step, right and wrong panels, dimension labels drawn in a step, finishing (waxing and sealing stay on the plan page's finishing list), and a load limit (none on any plan, PRODUCT-RULES 21).

## Assumptions
- ST-01 is merged: every part, letter and id exists.
- EP-Plan-Engine CR-21 (phases, captions, checks, cautions, people, worked on parts) is released, and EP-Builds-and-Guide ST-06 is merged into `release/0.6.0`.
- Any `[TBD]` left above is filled in a requirements change before the card moves to Ready.

## Acceptance criteria
1. **ST-02.AC1** Given FC-GC-01, when configured, then the steps are the 25 in requirement 1, in order, with those phases, and every step passes the CR-21 shared step check.
2. **ST-02.AC2** Given FC-GC-01, then step 9 adds exactly `u1-rail-back`, `u1-rail-front` and the four `u1-cross-` parts; step 13 adds exactly the three `u1-cabinet-` groups; step 18 adds every `u2-` part and no other part.
3. **ST-02.AC3** Given FC-GC-01, then step 4's caption names 4 sides (A), 2 bottoms (B), 2 tops (C), 4 strips (D) and the saw shelf (E) with the sizes in `expected.cutList`, written in the Cut style.
4. **ST-02.AC4** Given FC-GC-02 (one unit), then there is no "Measure your saw", "Build the second unit" or saw station step, and the steps run 1 … 16 with no gap.
5. **ST-02.AC5** Given FC-GC-04 (two units, no station), then there are 17 steps and the last is "Build the second unit".
6. **ST-02.AC6** Given a build with `cabinetsPerUnit` 1, then "Fit the strips" is left out and step 9's caption has no strip marks.
7. **ST-02.AC7** Given FC-GC-02 (box 47 5/8 wide), then step 10's caption includes the middle feet; given FC-GC-03 (box 32 wide), it doesn't.
8. **ST-02.AC8** Given every golden case, then each step's hardware codes are those in requirement 4, and the build's hardware totals equal the sum of the steps' counts.
9. **ST-02.AC9** Given every golden case, then every step and the plan carry the view `(0.7, 0.45, 1)`.
10. **ST-02.AC10** Given every golden case, then each part's step is the step that adds it, and parts, sizes, positions, letters and explode offsets equal ST-01's.
11. **ST-02.AC11** Given FC-GC-01, then step 15's title is "Screw down the top" and its caption contains no digit.

## Questions
- Robert may reword any line.
- Should the cut steps (3 to 8) point to the sheet layout and board layout by letter once the 0.6 build page draws them? Proposed: yes, in a later change, since nothing draws them yet.

## Implementation notes
(filled in by the build agent)

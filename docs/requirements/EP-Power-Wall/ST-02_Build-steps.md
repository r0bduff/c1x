# ST-02: Power tool wall build steps

| Field | Value |
|---|---|
| Epic | EP-Power-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Depends on | ST-01; EP-Plan-Engine CR-21, CR-27 (steps in phases with words); EP-Plan-Engine CR-32 (anchoring step), CR-37 (hardware price rows), EP-Builds-and-Guide ST-06 (step views) |
| Design refs | [decisions.md](decisions.md) PW-D6, PW-D7, PW-D10, PW-D16, PW-D18 to PW-D22, PW-D26 to PW-D31; C1X plan writing guide §1, §4, §5; concept model steps 1 to 7 |

## Intent
To describe the power tool wall's build as 21 short steps in seven phases, each with the words, fasteners and checks a builder needs, so the step player can walk someone through it on a phone and stop them at the anchoring steps until the rack is safely on the studs, because a loaded wall rack that is hung wrong can fall.

## Definition of done
This story is complete when every valid power tool wall returns its 21 steps in phases, with captions built from its own numbers, exact fasteners, the two anchoring steps flagged and checked, and a camera view for every step.

## Verified when
1. The default build (PW-GC-01) returns the 21 titles in Req 1, in order, in seven phases.
2. Steps 16 and 17 are the only anchoring steps, each with a check, a caution and the stud screw spec and count.
3. Changing the default from 6 to 8 tools (PW-GC-03) changes the sizes and counts in the captions (7 dividers, 3 studs) and nothing else in the step list.

## Requirements
1. **The steps** (draft wording; Robert's edits win). "Adds" sets each part's step (ST-01 Req 9); "works on" lists part ids highlighted without installing them.

   | # | Phase | Title | Adds | Works on | Extras |
   |---|---|---|---|---|---|
   | 1 | Prepare | Check your tools | | every part of `drill-0` | check |
   | 2 | Prepare | Find the studs | | | check |
   | 3 | Cut | Cut the long panels | | `bottom`, `shelf-1`, `shelf-2`, `backer` | caution |
   | 4 | Cut | Cut sides and dividers | | `side-left`, `side-right`, every divider | |
   | 5 | Cut | Rip the cleat strips | | `unit-cleat`, `wall-cleat`, `spacer` | caution |
   | 6 | Cut | Cut the lower shelf parts | | `low-back`, `low-shelf`, both brackets | |
   | 7 | Shape | Cut the drill slots | | `bottom` | check |
   | 8 | Shape | Shape the sides | | `side-left`, `side-right` | |
   | 9 | Box | Fix the dividers | `bottom`, every divider | | glue, box screws |
   | 10 | Box | Cap the dividers | `shelf-2` | | glue, box screws |
   | 11 | Box | Add the sides | `side-left`, `side-right` | | glue, box screws |
   | 12 | Box | Set the top shelf | `shelf-1` | | glue, box screws |
   | 13 | Box | Glue in the backer | `backer` | | check; glue, box screws |
   | 14 | Cleats | Fix the rack cleat | `unit-cleat` | | glue, short screws |
   | 15 | Cleats | Add the bottom spacer | `spacer` | | glue, short screws |
   | 16 | Cleats | Anchor the wall cleat | `wall-cleat` | | anchor; check; caution; stud screws |
   | 17 | Lower shelf | Anchor the back strip | `low-back`, every `low-screw` | | anchor; check; caution; stud screws |
   | 18 | Lower shelf | Glue on the lower shelf | `low-shelf` | | glue, box screws |
   | 19 | Lower shelf | Fix the brackets | both brackets | | glue, box screws |
   | 20 | Hang | Hang the rack | | | check; caution; 2 people |
   | 21 | Hang | Load the rack | every reference part | | caution |

   Every valid build has all 21 steps; none drops out (every build has at least one divider, one charger and two spare packs).
2. **Captions, checks and cautions** (draft wording). `{…}` is the generator's own value in the Cut style (PE-D23) with `"` as the inch mark (PE-D5); symbols are PW-D4's.
   1. "Measure your widest drill across the head. Under {c − 1} leaves 1/2" each side in a {c} bay." Check: "Is one battery pack taller than {pH} or longer than {pL}? Pick the closest kit on the plan before you cut."
   2. "Find each stud where the rack will hang and mark its centre. The plan expects them {stud spacing} apart, the first {first used stud} in from the rack's left end." Check: "Do your marks match the plan's {studCount} studs? If not, change the first stud distance on the plan before you cut."
   3. "Cut the slotted bottom (A) and two shelves (B) at {innerW} by {D − t}, and the backer (C) at {innerW} by {H}." Caution: "A full sheet is heavy. Break it down on the floor with a circular saw and a straight edge first."
   4. "Cut both sides (D, E) at {H} by {D}, then {S − 1} dividers (F) at {D − t} by {C}."
   5. "Rip two cleats (G) {cw} wide with a 45 degree bevel along one long edge, and a square spacer (H) {cw} wide. Cut all three to {W}." Caution: "Bevel rip: use the fence and a push stick, or a circular saw with a rip guide. Keep hands clear of the blade line."
   6. "Cut the back strip (J) at {W} by 4", the lower shelf (K) at {W} by {pL + 1.75}, and two brackets (L) as right triangles, 3 1/2" tall by {pL + 1.75 − t − 0.5} deep."
   7. "Mark {S} slot centres on the front edge of the bottom (A), the first {c/2} from the left end, then every {P}. Drill each round end with a 1 3/4" bit, {sl − sw/2} in from the front edge, then jigsaw the straight sides." Check: "Each slot is 1 3/4" wide and 6" deep from the front edge."
   8. "Clip the top front corner of both sides (D, E), 2 1/4" down the front edge and {D/2} along the top. Drill a 1 1/2" cord hole in the left side (D), {2t + C + G/2} up from its bottom and {D/2} from its back edge."
   9. "Glue the {S − 1} dividers (F) upright on the bottom (A), the first one's left face {P − t} from the left end, then every {P}, back edges flush. Screw up through the bottom with {n(D − t)} screws into each divider ({screws} in all)."
   10. "Glue the charger shelf (B) on top of the dividers (F), flush with the bottom (A) at the back and ends. Screw down into each divider with {n(D − t)} screws ({screws} in all)."
   11. "Glue and screw the sides (D, E) to the ends of the bottom (A) and charger shelf (B), {n(D − t)} screws into each end ({screws} in all). Cord hole on the left, clipped corner at the top front, and the sides stand {t} proud at the back for the backer."
   12. "Glue and screw the top shelf (B) between the sides, {G} above the charger shelf, {n(D − t)} screws through each side ({screws} in all)."
   13. "Glue the backer (C) between the sides, behind the bottom and both shelves. Screw through each side into its edge, then through the backer into each shelf ({screws} screws in all); it squares the rack." Check: "Measure both diagonals of the front. They should match within 1/16"."
   14. "Glue a cleat (G) across the back, its top 1/2" below the top of the sides, bevel at the bottom with the long point down and toward the wall. Drive {screws} of the 1 1/4" screws through it into the backer; longer screws would poke through inside the rack."
   15. "Glue the spacer (H) across the bottom of the back, flush with the bottom of the sides, and drive {screws} of the 1 1/4" screws into the backer. It holds the rack plumb on the wall."
   16. "Screw the second cleat (G) level across the studs, bevel up and sloping down toward the wall, its bottom {wallCleatBottom} up from the floor. Drive two 1/4 x 3 1/2" flat-head structural screws into each of the {studCount} studs, one 1" from the top edge and one 1" from the bottom, heads flush." Check: "Every screw bites into a stud, not just drywall, and the cleat reads level end to end." Caution: "Find the studs first. Drywall anchors alone will not hold a loaded rack."
   17. "Screw the back strip (J) level across the studs, its bottom {lowerShelfBackBottom} up from the floor. Drive two 1/4 x 3 1/2" flat-head structural screws into each of the {studCount} studs, one 1" from the top edge and one 1" from the bottom, heads flush." Check and caution: the same as step 16, naming the strip.
   18. "Glue the lower shelf (K) onto the top edge of the back strip (J), flush at the back and ends, and screw down into the strip with {screws} screws."
   19. "Glue a bracket (L) under each end of the shelf, 1" in from the end, its square corner tight to the back strip. Drill pilot holes and drive {n(bracket)} screws down through the shelf into each bracket."
   20. "Lift the rack and drop its cleat (G) over the wall cleat (G) so the bevels hook together." Check: "The spacer (H) sits flat on the wall and the sides read plumb." Caution: "Lift with a helper. Hang it only after every wall cleat screw is in a stud."
   21. "Drop each drill in by its handle. Set the chargers on the charger shelf with the cords out through the side hole, and stand the spare packs on the lower shelf." Caution: "Heavy tools and packs go low. Check the rack sits tight on its cleat before you load it."
3. **Fasteners.** Each step that uses a fastener lists its hardware code. Every code needs a price row (EP-Plan-Engine CR-25 Req 6); `wall-screw` is already stocked and EP-Plan-Engine CR-37 seeds the other three. The hardware lines (PW-D26, PW-D27, PW-D29):
   - `wood-glue` "Wood glue, 8 fl oz bottle": 1 (steps 9 to 15, 18, 19).
   - `wood-screw-1-5-8in` "#8 x 1 5/8" wood screws", every joint into a panel edge: each joint gets `n(L) = max(2, ceil(L / 6) + 1)` screws, `L` the joint's length, the first and last 1" from its ends. The joints: step 9 and step 10, `S − 1` each at `D − t`; step 11, 4 at `D − t`; step 12, 2 at `D − t`; step 13, 2 at `H` (sides into the backer's edges) and 3 at `innerW` (backer into the bottom and both shelves); step 18, 1 at `W`; step 19, 2 at the bracket length. The line is their sum.
   - `wood-screw-1-1-4in` "#8 x 1 1/4" wood screws", face to face where two 23/32" layers meet (a 1 5/8" screw would come out inside the rack): step 14 and step 15, `n(innerW)` each into the backer.
   - `wall-screw` "1/4 x 3 1/2" flat-head structural screws" (the stocked wall screw, TW-D18): `2 × studCount × perStud`, with `perStud` = 2, one 1" below the top edge and one 1" above the bottom edge of the cleat or strip, heads driven flush so the rack and brackets sit tight, no pilot hole (steps 16, 17). The anchoring captions name this exact spec and count.

   `{screws}` in a caption is that step's own total and `{n(…)}` the count per joint; both come from the generator, never typed (writing guide rule 1). `expected.hardware` and `expected.screwsPerStep` in the golden cases hold them. Step text uses only plain ASCII: `x` for "by", never the multiplication sign (CR-21's step check).
4. **Anchoring** (PW-D19, CR-32): steps 16 and 17 carry `anchor: true`. No other step does.
5. **People:** step 20 needs 2; every other step 1.
6. **Step views** (PW-D21, EP-Builds-and-Guide ST-06): the plan's default view is (0.55, 0.32, 1). Steps 14, 15 and 16 use (0.8, 0.45, −0.75); steps 17, 18 and 19 use (0.55, −0.12, 1). Every other step uses the default.
7. **No load rating** (Robert, 2026-12-15): no step, caution or summary states a weight. The plan is wall-hung, so the site's one wall-hung notice shows with it (EP-Plan-Engine CR-32).
8. **Sample step (EP-Paid-Plans, 0.6.0; note only, not a requirement):** step 13, "Glue in the backer" (PW-D22). Its check names a 1/16" tolerance, which is not a build size; Robert decides if that counts as a measurement.
9. **Plan content** (EP-Plan-Engine CR-27): `shortName`, glance facts, one assembly note per letter, tools (required or helpful, with a cheaper way where there is one), finishing and up to eight questions, written from this epic's decisions and the concept model's notes. No family or personal story, no invented specs (`[TBD]` until known), plain words.
10. Not in this story: tools per step, right and wrong panels, dimension labels drawn in a step, the step player and its gate on the anchoring check (front end), and withholding step text from an unpaid visitor (EP-Paid-Plans, 0.6.0).

## Assumptions
- ST-01 is done: every part exists with its id, letter and step number.
- EP-Plan-Engine CR-21's step fields and shared step check, CR-32's `anchor` flag, and EP-Builds-and-Guide ST-06's step `view` are merged.
- The golden cases are computed at the stock's real 23/32 (PW-D26, PW-D28).

## Acceptance criteria
1. **ST-02.AC1** Given PW-GC-01, when configured, then the steps are the 21 in Req 1, in order, with those phases, and they pass the shared step check.
2. **ST-02.AC2** Given PW-GC-01, then step 9 adds exactly `bottom` and the 5 dividers, step 17 adds `low-back` and the 4 screw heads, step 20 adds nothing, and step 21 adds every reference part and no other part.
3. **ST-02.AC3** Given each `ok` golden case, then steps 16 and 17 have `anchor: true`, a check and a caution, and no other step has `anchor: true`.
4. **ST-02.AC4** Given each `ok` golden case, then steps 16 and 17 each name "two 1/4 x 3 1/2" flat-head structural screws into each of the {studCount} studs", the hardware lines equal `expected.hardware` (code and quantity, `wall-screw` = `4 × studCount`), and the screw count each of steps 9 to 19 names equals `expected.screwsPerStep`.
5. **ST-02.AC5** Given PW-GC-01, then step 3's caption reads "Cut the slotted bottom (A) and two shelves (B) at 29 1/4" by 9 1/4", and the backer (C) at 29 1/4" by 21 1/8"." and step 16's caption says "64 3/8" up from the floor" and "each of the 2 studs". (Values at `t` = 23/32, PW-D28.)
6. **ST-02.AC6** Given PW-GC-03, then step 4 names 7 dividers, step 16 names 3 studs, and the 21 titles and phases equal PW-GC-01's.
7. **ST-02.AC7** Given PW-GC-01, then steps 14 to 16 have view (0.8, 0.45, −0.75), steps 17 to 19 have view (0.55, −0.12, 1), every other step has the default (0.55, 0.32, 1), and step 20 needs 2 people while every other step needs 1.
8. **ST-02.AC8** Given each `ok` golden case, then every caption is at most 300 characters, every check and caution at most 200, and no caption contains `[TBD`.
9. **ST-02.AC9** Given PW-GC-01, then no step caption, check, caution or summary value contains a weight.

## Questions
None. Settled 2026-12-16 under Robert's delegation (PW-D28 to PW-D34).

## Implementation notes
(filled in by the build agent)

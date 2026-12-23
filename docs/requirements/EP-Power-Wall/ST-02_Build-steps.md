# ST-02: Power tool wall build steps

| Field | Value |
|---|---|
| Epic | EP-Power-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Depends on | ST-01; EP-Plan-Engine CR-21, CR-27 (steps in phases with words); EP-Cut-Optimizer CR-03 (crosscut first); EP-Plan-Engine CR-32 (anchoring step), CR-37 (hardware price rows), EP-Builds-and-Guide ST-06 (step views) |
| Design refs | [decisions.md](decisions.md) PW-D44 to PW-D47 and PW-D27; C1X plan writing guide §1, §4, §5; concept model `prototypes/power-wall-model/power-wall.js` `steps()` |

## Intent
To describe the power tool wall's build as 18 short steps in six phases, each with the words, fasteners and checks a builder needs, so the step player can walk someone through it on a phone and stop them at the anchoring step until the wall cleat is on the studs, because a loaded wall rack that is hung wrong can fall.

## Definition of done
This story is complete when every valid power tool wall returns its 18 steps in phases, with captions built from its own numbers, exact fasteners, the anchoring step flagged and checked, and a camera view for every step.

## Verified when
1. The default build (PW-GC-01) returns the 18 titles in Req 1, in order, in six phases.
2. Step 16 is the only anchoring step, with a check, a caution and the stud screw spec and count.
3. Changing the default from 6 to 8 tools (PW-GC-03) changes the sizes and counts in the captions (3 studs) and nothing else in the step list.

## Requirements
1. **The steps** (draft wording; Robert's edits win). "Adds" sets each part's step (ST-01 Req 10); "works on" lists part ids highlighted without installing them.

   | # | Phase | Title | Adds | Works on | Extras |
   |---|---|---|---|---|---|
   | 1 | Prepare | Check your tools | | every part of `tool-0` | check |
   | 2 | Prepare | Find the studs | | | check |
   | 3 | Cut | Cut the sheet into strips | | every sheet part | check; caution |
   | 4 | Cut | Cut the strips into parts | | every sheet part | check |
   | 5 | Cut | Rip the cleats, cut the lip | | `unit-cleat`, `wall-cleat`, `lip` | check; caution |
   | 6 | Shape | Drill the slot holes | | `bottom` | check |
   | 7 | Shape | Cut the slots open | | `bottom` | check |
   | 8 | Shape | Mark the sides | | `side-left`, `side-right` | check |
   | 9 | Box | Fix the bottom | `bottom`, `side-left`, `side-right` | | glue, box screws |
   | 10 | Box | Set the charger shelf | `charger-shelf` | | check; glue, box screws |
   | 11 | Box | Add the lip | `lip` | | glue, box screws |
   | 12 | Box | Set the top shelf | `top-shelf` | | glue, box screws |
   | 13 | Box | Glue in the backer | `backer` | | check; glue, box screws |
   | 14 | Cleats | Fix the rack cleat | `unit-cleat` | | glue, short screws |
   | 15 | Cleats | Add the bottom spacer | `spacer` | | glue, short screws |
   | 16 | Cleats | Anchor the wall cleat | `wall-cleat`, every `wall-screw` | | anchor; check; caution; stud screws |
   | 17 | Hang | Hang the rack | | | check; caution; 2 people |
   | 18 | Hang | Load the rack | every reference part | | caution |

   Every valid build has all 18 steps; none drops out.
2. **Captions, checks and cautions** (draft wording). `{…}` is the generator's own value in the Cut style (PE-D23) with `"` as the inch mark (PE-D5); symbols are PW-D38's.
   1. "Each tool hangs through a 1 1/2" slot: the handle drops in and the head or battery foot rests on the bottom. Check every handle is no wider than 1 1/4" and every foot at least 2 1/2" wide." Check: "Is one battery pack taller than {pH} or longer than {pL}? Pick the closest kit on the plan before you cut."
   2. "Find each stud where the rack will hang and mark its centre. The plan expects them {stud spacing} apart, the first {first used stud} in from the rack's left end. Leave about 13" of clear wall below the rack for the hanging tools." Check: "Do your marks match the plan's {studCount} studs? If not, change the first stud distance on the plan before you cut."
   3. "Lay the plywood across a few 2x4s, good face down. Starting at one end, cut the sheet across its 4 ft width into {n} strips: {strip widths, in layout order}. Measure each from the fresh edge and saw on the waste side of your line." When the strips and their saw cuts take no more than 4 ft of the sheet, add "It all fits on a half sheet.", and join the second and third sentences with a semicolon to stay within three. Check: "Each strip measures the same at both ends." Caution: "Use a straight edge clamped to the sheet as a saw guide. Many stores will make these cuts for you if you bring the list." Strips and counts come from `sheetLayout`. When crosscut strips need more than one sheet, the second sentence is "Starting at one end, cut the sheets across their 4 ft width into {n} strips, one sheet at a time: {strip widths}." When the layout rips first (a rack wider than 48", PW-D45), the second sentence is "Cut along the 8 ft length into these strips, one sheet at a time: {strip widths}."
   4. "Cut each strip square to length and pencil each part's letter on it. {for each strip: "{width} strip: {letters} {length}", joined by "; "}. The bottom (A) gets its slots in steps 6 and 7." The last sentence is left out where it would take the caption past 300 characters. Check: "Parts cut from the same strip are exactly the same width." When a part is narrower than its strip (only when the layout rips first), add "ripped to {width}" after its length, and the check is "Every part matches its length and width on the cut list."
   5. "On the 6 1/2" cleat strip (G), mark 3 1/2" in from one edge. Tilt the saw blade to 45 degrees and rip along the mark: the two halves are both cleats, each with one sloped edge. Cut the lip (J) from a 1x2, {iw} long." Check: "Lay the two cleats sloped edge to sloped edge: they should fit back together into the flat strip." Caution: "Bevel rip: use the fence and a push stick, or a circular saw with a rip guide. Keep hands clear of the blade line." (The cleat strip, 6 1/2" wide, is one piece of the sheet layout in steps 3 and 4, PW-D45.)
   6. "Draw each slot's centre line square in from the front edge of the bottom (A): the first {P/2} from the left end, then every {P}. Mark each line 3 1/4" in from the front edge. With scrap clamped underneath so the back face doesn't splinter, drill a 1 1/2" hole on each mark." Check: "Each hole's far edge is 4" in from the front edge." The picture shows the bottom with round holes only.
   7. "At each hole, draw two lines square in from the front edge, 3/4" either side of the centre line, so they just touch the sides of the hole. Cut along both lines with a jigsaw, from the front edge into the hole. The waste drops out and the far half of the hole is the slot's round end." Check: "Each slot is 1 1/2" wide and 4" deep from the front edge, with a round end." The picture shows the two cut lines at each slot and the waste slid out toward the front.
   8. "Lay the sides (D, E) inside up, back edges together. From the bottom, mark {back mark} at the back edge and {front mark} at the front edge, and join them for the charger shelf's underside. Draw the top shelf line {yt − y0} up and drill a 1 1/2" cord hole in D, centred {cord hole − y0} up, 2 1/4" from the back." Check: "Hold the sides face to face: the lines should match exactly." The back mark is `ybk − y0 + t/4` and the front mark `ybk − y0 − (D − t)/4`, each to the nearest 1/16.
   9. "Stand the sides on their back edges. Glue the slotted bottom (A) between them, flush at the bottom and front, {t} in from the back for the backer, and screw through each side with {n(D − t)} screws ({screws} in all)."
   10. "Glue the charger shelf (F) between the sides with its underside on the lines, back edge {t} in from the back. Screw through each side with {n(s)} screws ({screws} in all)." Check: "The shelf drops toward you, 1" for every 4" of depth, and its front edge sits level side to side."
   11. "Glue the lip (J) on edge along the front of the charger shelf, its face flush with the shelf's front edge, and screw up through the shelf with {screws} screws. It stops chargers and packs sliding off."
   12. "Glue and screw the top shelf (B) between the sides, {yt − y0} up from the bottom and {t} in from the back, {n(D − t)} screws through each side ({screws} in all)."
   13. "Glue the backer (C) between the sides, behind the bottom and both shelves. Screw through each side into its edge, then through the backer into the bottom and both shelves ({screws} screws in all); it squares the rack." Check: "Measure both diagonals of the front. They should match within 1/16"."
   14. "Glue a cleat (G) across the back, its top 1/2" below the top of the sides, bevel at the bottom with the long point down and toward the wall. Drive {screws} of the 1 1/4" screws through it into the backer; longer screws would poke through inside the rack."
   15. "Glue the spacer (H) across the bottom of the back, flush with the bottom of the sides, and drive {screws} of the 1 1/4" screws into the backer. It holds the rack plumb on the wall."
   16. "Screw the second cleat (G) level across the studs, bevel up and sloping down toward the wall, its bottom {wallCleatBottom} up from the floor. Drive two 1/4 x 3 1/2" flat-head structural screws into each of the {studCount} studs, one 1" from the top edge and one 1" from the bottom, heads flush." Check: "Every screw bites into a stud, not just drywall, and the cleat reads level end to end." Caution: "Find the studs first. Drywall anchors alone will not hold a loaded rack."
   17. "Lift the rack and drop its cleat (G) over the wall cleat (G) so the bevels hook together." Check: "The spacer (H) sits flat on the wall and the sides read plumb." Caution: "Lift with a helper. Hang it only after every wall cleat screw is in a stud."
   18. "Slide each tool in from the front: drills and impact drivers sit upright on their heads, chuck toward the wall; multi-tools and grinders hang by the battery foot. Set the chargers and spare packs on the charger shelf against the lip, cords out through the side hole, and cases on top." Caution: "Take the battery off a tool before you hang it. Check the rack sits tight on its cleat before you load it."
3. **Fasteners** (PW-D46). Each step that uses a fastener lists its hardware code. Every code needs a price row (EP-Plan-Engine CR-25 Req 6); CR-37 seeds them. The hardware lines:
   - `wood-glue` "Wood glue, 8 fl oz bottle": 1 (steps 9 to 15).
   - `wood-screw-1-5-8in` "#8 x 1 5/8" wood screws": `n(L) = max(2, ceil(L / 6) + 1)` per joint, the first and last 1" from its ends. Step 9, 2 at `⌊D − t⌋`; step 10, 2 at `s`; step 11, 1 at `iw`; step 12, 2 at `⌊D − t⌋`; step 13, 2 at `H` and 3 at `iw`.
   - `wood-screw-1-1-4in` "#8 x 1 1/4" wood screws": steps 14 and 15, `n(iw)` each into the backer.
   - `wall-screw` "1/4 x 3 1/2" flat-head structural screws": `2 × studCount` in step 16 (PW-D27).

   `{screws}` in a caption is that step's own total and `{n(…)}` the count per joint; both come from the generator, never typed (writing guide rule 1). `expected.hardware` and `expected.screwsPerStep` in the golden cases hold them. Step text uses only plain ASCII: `x` for "by", never the multiplication sign (CR-21's step check).
4. **Anchoring** (PW-D44, CR-32): step 16 carries `anchor: true`. No other step does.
5. **People:** step 17 needs 2; every other step 1.
6. **Step views** (PW-D47, EP-Builds-and-Guide ST-06): the plan's default view is (0.55, 0.32, 1). Steps 14, 15 and 16 use (0.8, 0.45, −0.75); steps 6 and 7 use (0.12, 1, 0.75); step 8 uses (−0.95, 0.4, 0.75). Steps 3 and 4 use (0.05, 1, 0.55) and step 5 (−0.75, 0.55, 0.6); laying the pieces flat as the concept draws them needs its own card. Every other step uses the default.
7. **No load rating** (Robert, 2026-12-15): no step, caution or summary states a weight. The plan is wall-hung, so the site's one wall-hung notice shows with it (EP-Plan-Engine CR-32).
8. **Sample step (EP-Paid-Plans, 0.6.0; note only, not a requirement):** step 13, "Glue in the backer" (PW-D22).
9. **Plan content** (EP-Plan-Engine CR-27): `shortName`, glance facts, one assembly note per letter, tools (required or helpful, with a cheaper way where there is one), finishing and up to eight questions, written from this epic's decisions and the concept model's notes. No family or personal story.
10. Not in this story: tools per step, right and wrong panels, marks drawn on a part in a step (the concept draws them on steps 6 to 8; the guide needs its own card for that), the step player and its gate on the anchoring check (front end), and withholding step text from an unpaid visitor (EP-Paid-Plans).

## Assumptions
- ST-01 is done: every part exists with its id, letter and step number.
- EP-Plan-Engine CR-21's step fields and shared step check, CR-32's `anchor` flag, and EP-Builds-and-Guide ST-06's step `view` are merged.

## Acceptance criteria
1. **ST-02.AC1** Given PW-GC-01, when configured, then the steps are the 18 in Req 1, in order, with those phases, and they pass the shared step check.
2. **ST-02.AC2** Given PW-GC-01, then step 9 adds exactly `bottom`, `side-left` and `side-right`, step 16 adds `wall-cleat` and the 4 screw heads, step 17 adds nothing, and step 18 adds every reference part and no other part.
3. **ST-02.AC3** Given each `ok` golden case, then step 16 has `anchor: true`, a check and a caution, and no other step has `anchor: true`.
4. **ST-02.AC4** Given each `ok` golden case, then step 16 names "two 1/4 x 3 1/2" flat-head structural screws into each of the {studCount} studs", the hardware lines equal `expected.hardware` (code and quantity, `wall-screw` = `2 × studCount`), and the screw count each of steps 9 to 16 states equals `expected.screwsPerStep`.
5. **ST-02.AC5** Given PW-GC-01, then step 8's caption says "9 1/8" at the back edge and 6 5/8" at the front edge", "16 3/16" up" and "centred 11 7/16" up", and step 16's caption says "63 1/8" up from the floor" and "each of the 2 studs". (Values at `t` = 23/32.)
6. **ST-02.AC6** Given PW-GC-03, then step 16 names 3 studs, and the 18 titles and phases equal PW-GC-01's.
7. **ST-02.AC7** Given PW-GC-01, then steps 14 to 16 have view (0.8, 0.45, −0.75), steps 6 to 8 have the views in Req 6, and step 17 needs 2 people while every other step needs 1.
8. **ST-02.AC8** Given each `ok` golden case, then every caption is at most 300 characters, every check and caution at most 200, and no caption contains `[TBD`.
9. **ST-02.AC9** Given PW-GC-01, then no step caption, check, caution or summary value contains a weight.
10. **ST-02.AC10** Given PW-GC-01, then step 3's caption names 6 strips, 19 7/8", 9 1/4", 9 1/4", 9", 6 1/2" and 3 1/2", in that order, and does not say it fits on a half sheet (PW-D51); given PW-GC-02, then it ends with the half sheet sentence; given PW-GC-06, then it says to cut along the 8 ft length and names the strips of `expected.sheets.layout`.

## Questions
- None. PW-D45 was settled on 2026-12-22 (crosscut first).

## Implementation notes
Built in `Plans.Core/Plans/PowerWall`: `PowerWallSteps.cs` (the 18 steps and the hardware lines) and `PowerWallContent.cs` (Req 9). No API contract or `web/` change; the existing endpoints and build page serve them.

**Choices the story left open**
- The hardware totals are the sum of the steps' counts, so a caption and the shopping list can't disagree.
- Step 3's strips come from the same `SheetLayouter` call the sheet drawing uses.
- Steps 3, 4 and 8 are tightened to fit the step check (300 characters, 3 sentences); Req 2 above has the printed words.
- Fixed in review: step 3 says "sheets" when crosscut strips need two, and step 4 names the width of a part narrower than its strip (the sides on the 12-tool rack).
- Step 1 highlights `tool-0`; steps 3 and 4 highlight every plywood part.
- Two content lines are worded to be true on every rack: the power strip is not drawn on racks under 10" deep (PW-D30), and a store's strip cuts still leave the crosscuts.

**Not done:** pieces laid flat in steps 3 to 5 (Req 6); a step can't move parts yet, so it needs its own card.

**Tests** (`tests/Plans.Core.Tests/PowerWall/PowerWallStepsTests.cs`): `ST02_AC1` to `ST02_AC10`, one per criterion; `ST02_Req2` runs the step check across the rack sizes; `ST02_Req9` checks the plan content.

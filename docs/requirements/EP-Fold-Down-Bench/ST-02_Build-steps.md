# ST-02: Fold-down bench build steps

| Field | Value |
|---|---|
| Epic | EP-Fold-Down-Bench |
| Type | Story |
| Agent | Back end |
| Release | 0.6.0 |
| Status | Tracked on the board |
| Depends on | ST-01; EP-Plan-Engine CR-21 (0.5), CR-27 (0.6); EP-Plan-Engine CR-32 (anchoring step), EP-Builds-and-Guide ST-06 (0.6) |
| Design refs | [decisions.md](decisions.md) FB-D11, FB-D13, FB-D16, FB-D18, FB-D19; C1X plan writing guide §1, §4 and §5; EP-Tote-Wall CR-09 (the same kind of change for the tote wall) |

## Intent
To describe the fold-down bench's build as 15 short steps in phases, each with the words, fasteners and camera a builder needs, with the ledger anchoring step marked so the step player can't skip it, so the build guide can walk someone through hanging a load-bearing top safely, because ST-01 gives the steps only a title.

## Definition of done
This story is complete when every fold-down bench returns its 15 steps with phase, caption, check, caution, people, worked-on parts, fasteners and view, the anchoring step carries `anchor: true` with the exact lag spec, the hardware lines add up across the steps, and every golden case passes the shared step check.

## Verified when
1. The default build's steps read in order from "Find and mark the studs" to "Fold it up", in seven phases.
2. Step 6, "Lag the ledger to the studs", is flagged as the anchoring step, names the 3/8 × 5" lag and says 3 lags for the default build, and has a check.
3. Adding up the fasteners named in every step gives the hardware list.

## Requirements
1. **Steps.** Phase, title, what the step adds (installs, from ST-01) or works on, people, and extras. Letters are CR-22's (FB-D13).

   | # | Phase | Title | Adds | Works on | People | Extras |
   |---|---|---|---|---|---|---|
   | 1 | Prepare | Find and mark the studs | | every stud | 1 | check |
   | 2 | Cut | Cut the ledger and cleat | | A, B | 1 | |
   | 3 | Cut | Cut the top frame | | C, D | 1 | |
   | 4 | Cut | Cut the top | | E | 1 | caution |
   | 5 | Cut | Cut the legs and latch block | | F, G, H | 1 | |
   | 6 | Ledger | Lag the ledger to the studs | A, every lag head | every stud | 2 | anchor, check, caution |
   | 7 | Ledger | Fit the cleat | B | | 1 | |
   | 8 | Top | Drill the pocket holes | | D | 1 | |
   | 9 | Top | Build the top frame | C, D | | 1 | check |
   | 10 | Top | Fasten the top | E | | 1 | |
   | 11 | Top | Hinge the top to the ledger | both hinge leaves | | 2 | caution |
   | 12 | Legs | Join the legs | F, G | | 1 | |
   | 13 | Legs | Hang the legs | | F, G | 2 | check |
   | 14 | Latch | Fit the latch block | H | | 1 | |
   | 15 | Latch | Fold it up | | | 1 | check, caution |

2. **Captions** (draft wording for Robert to edit; numbers from the build in the Cut style, PE-D23, with `"` as the inch mark, PE-D5; `{…}` is a value from ST-01's geometry; hardware is FB-D11 and FB-D24):
   1. "Find the studs where the bench will hang and mark each centre {height}" up from the floor, where the ledger's top edge goes. The plan expects the first {first stud}" from the bench's left end, then every {spacing}"." Check: "Your marks should be {spacing}" apart. If not, change the stud settings on the plan before you cut."
   2. "Cut the 2x6 ledger (A) and the 2x2 cleat (B) to {width}"."
   3. "Cut {rail count} rails (C) at {width}" and {cross count} cross pieces (D) at {cross length}"."
   4. "Cut the top (E) from 3/4 plywood at {width}" by {depth}"." Caution: "Support both sides of the cut so the sheet can't pinch the blade."
   5. "Cut 2 legs (F) at {leg length}", the stretcher (G) at {stretcher length}" and the latch block (H) at 5"."
   6. "Hold the ledger (A) level with its top edge {height}" up from the floor. At each stud, drill a 3/8" hole through the ledger and a 15/64" pilot 3" into the stud, then drive a 3/8 × 5" lag screw with a washer, {lag count} in all, low on the ledger below where the cleat goes." Check: "The ledger reads level end to end and every lag is snug in a stud." Caution: "Lag into studs only. Drywall anchors will not hold a loaded bench."
   7. "Glue the cleat (B) along the ledger's face, its top {top thickness}" below the ledger's top edge. At each stud drive a 1/4 × 6" structural screw through the cleat into the stud, {lag count} in all, then {cleat screw count} 2 1/2" screws into the ledger between them." Check: "Every 6" screw is in a stud."
   8. "Drill two pocket holes in each end of every cross piece (D), set for 1 1/2" stock."
   9. "Lay the two rails (C) flat and pocket-screw the {cross count} cross pieces (D) between them, one at each end and the rest {cross spacing}" apart on centre." Check: "Measure both diagonals. They should match within 1/16"."
   10. "Glue and screw the top (E) to the frame, flush on every edge."
   11. "Set the top on the cleat (B) and join it to the ledger (A) with the piano hinge along the back edge, flush with both surfaces." Caution: "The top can't stand on its own yet. Prop the front edge or have a helper hold it until the legs are on."
   12. "Screw the stretcher (G) between the legs (F), its bottom 8" up from their bottom ends."
   13. "Hinge the legs (F) under the front rail (C), {leg inset}" in from each end, with a 4" T-hinge each, strap down the leg's wall side, so they swing toward the wall. Fit a 10" locking folding brace from each leg's inside face to the underside of the top." Check: "Legs down and braces locked, the top reads level and a leg won't swing when you push its foot toward the wall."
   14. "Screw the latch block (H) to the stud at {latch stud}" from the bench's left end, its bottom {depth + 1/2}" above the work surface. Fix it with two 1/4 × 8" structural screws through its length into the stud, then fit a turn button to it."
   15. "Fold the top up against the wall and turn the latch to hold it. The legs hang straight down in front." Check: "Folded, the bench stands {folded depth}" off the wall." Caution: "Keep fingers clear of the hinge line as it folds."

   The `{…}` values are: height = `H`; rail count 2; cross count `n`; cross length `D − 7`; cross spacing `(W − 3.5) / (n − 1)` rounded to 1/16 (FB-D6); leg length `Hb`; stretcher length `W − 10`; lag count = studs; cleat screw count per FB-D24; top thickness `topT`; leg inset 3 1/2 (FB-D4); latch stud = its centre (FB-D8); folded depth per FB-D10.
3. **Anchoring step.** Step 6 carries `anchor: true` (EP-Plan-Engine CR-32), its check, and the exact spec: 3/8 × 5" hex lag screw with a flat washer, 3/8" clearance hole through the ledger, 15/64" pilot 3" into the stud (FB-D11), count = studs, into studs. It is the only anchoring step.
4. **Hardware lines** (codes, names, counts; FB-D11, FB-D24):

   | Code | Name | Count | Step |
   |---|---|---|---|
   | `lag-screw` | 3/8 × 5" hex lag screws with flat washers | studs | 6 |
   | `cleat-stud-screw` | 1/4 × 6" structural wood screws | studs | 7 |
   | `cleat-screw` | 2 1/2" construction screws | 2 + the sum over gaps of `ceil(g / 8) − 1` (FB-D24) | 7 |
   | `pocket-screw` | 2 1/2" coarse-thread pocket screws | 4 per cross piece, two each end | 9 |
   | `top-screw` | #8 × 1 1/4" wood screws | `2 × (ceil((W − 2) / 8) + 1) + n × max(1, floor((D − 7) / 8))` | 10 |
   | `piano-hinge` | Steel piano hinge, 1 1/2" wide open, 0.060" thick or heavier, with its screws, cut to `W − 2` | 1 | 11 |
   | `stretcher-screw` | 3" construction screws | 4, two through each leg | 12 |
   | `leg-hinge` | 4" heavy-duty steel T-hinges | 2, one per leg | 13 |
   | `leg-brace` | 10" locking folding braces | 2, one per leg | 13 |
   | `latch-screw` | 1/4 × 8" structural wood screws | 2 | 14 |
   | `latch` | Turn button | 1 | 14 |
   | `wood-glue` | Wood glue, 8 fl oz bottle | 1 | 7, 10 |

   Each step names the hardware it uses with its count for this build. The counts across all steps equal the hardware lines.
5. **Step views** (EP-Builds-and-Guide ST-06): every step uses the plan's default view (0.62, 0.34, 1) except steps 12 and 13, which look from low and in front, (0.5, −0.1, 1), so the leg hinges show, and step 15, which looks from the side, (1, 0.2, 0.2), so the fold shows. Draft directions for Robert to change.
6. **Sample step (note only, 0.7):** step 11 is expected to be the free sample (FB-D19). Not a requirement in this release.
7. **Version.** The plan stays `fold-down-bench@1`: this story adds words to the steps ST-01 returns, and no part changes.
8. **Plan content** (EP-Plan-Engine CR-27): `shortName`, glance facts, one assembly note per letter, tools (required or helpful, with a cheaper way where there is one), finishing and up to eight questions, written from this epic's decisions and the concept model's notes. No family or personal story, no invented specs (`[TBD]` until known), plain words.
9. Not in this story: tools per step, right and wrong panels, the step player itself (EP-Builds-and-Guide), and withholding step text from an unpaid visitor (0.7).

## Assumptions
- ST-01 is merged: parts, pivots, step numbers and titles exist.
- EP-Plan-Engine CR-21 is merged, and EP-Plan-Engine CR-32 gives the anchor flag and EP-Builds-and-Guide ST-06 gives the step view.
- The hardware is set (FB-D11, FB-D24), so no `[TBD]` is left in any caption or hardware line.

## Acceptance criteria
1. **ST-02.AC1** Given FB-GC-01, when configured, then the steps are the 15 in requirement 1, in order, with those phases and people, and every step passes the shared step check (CR-21).
2. **ST-02.AC2** Given every `ok` golden case, then the step list is the same 15 titles (no step drops out).
3. **ST-02.AC3** Given FB-GC-01, then step 2's caption reads "Cut the 2x6 ledger (A) and the 2x2 cleat (B) to 48"." and step 3's reads "Cut 2 rails (C) at 48" and 3 cross pieces (D) at 17"."
4. **ST-02.AC4** Given every `ok` case, then exactly one step has `anchor: true`, it is step 6 "Lag the ledger to the studs", it has a check, and its caption names the lag size and a lag count equal to `expected.lagCount`.
5. **ST-02.AC5** Given FB-GC-01, then step 1 works on every stud, step 6 adds the ledger and every lag head, step 9 adds both rails and every cross piece, and step 13 works on both legs and the stretcher.
6. **ST-02.AC6** Given every `ok` case, then for each hardware code the counts named in the steps add up to its hardware line, and no step names a code that isn't a line.
7. **ST-02.AC7** Given every `ok` case, then the `lag-screw` count equals `expected.lagCount` and the `pocket-screw` count equals 4 × `expected.crossPieceCount`.
8. **ST-02.AC8** Given FB-GC-01, then every step has a view direction, steps 12, 13 and 15 have those in requirement 5, and the rest have the default.
9. **ST-02.AC9** Given every `ok` case, then no caption, check or caution holds `[TBD]`, a part length used as a name, or "repeat for the rest" without a count.
10. **ST-02.AC10** Given FB-GC-02 (72 in wide), then step 9's caption gives the cross piece spacing rounded to 1/16 (FB-D6), and step 14's names the latch stud at 36".

## Questions
(none yet; Robert's open questions are in [epic.md](epic.md))

## Implementation notes
(filled in by the build agent)

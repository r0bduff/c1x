# CR-29: Angled cuts: bevels and miters at any common angle

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, CR-A clipped corners, PE-D20) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | Release plan items 28 and 60 (merged here, MAP-to-1.0 "Angled cuts"); 0.6.0 dev review (2026-12-16: taper note, no `Mirrored` flag); cold frame thread's needs (`c1x-research/cold-frame/engine-needs.md`: taper to a point, parallel rafter ends); Robert, 2026-12-15: "should be capable of many common woodworking angles not just a 45 degree"; PE-D20 (slopes in geometry, degrees to 0.1° on screen); concept models `power-wall.js` (45 degree French cleat), `cold-frame.js` (20 and 30 degree raked sides, beveled top course), `firewood-rack.js` (3 in 12 roof), `arch-trellis.js` (30 degree rafters), `birdhouse.js` (roof slope); plan writing guide §3 (cut list notes) |

## Intent
To let a plan cut a board at any angle a woodworker sets a saw to, with the blade tilted (a bevel) or the board turned on the miter saw (a miter), and to tell the builder that angle in the cut list, so the power tool wall's 45 degree cleat, the cold frame's 20 or 30 degree slopes, a 3 in 12 roof, a 22.5 degree octagon or a 30 degree rafter all use one cut model, because today the engine can only cut square through the thickness and every angled plan would otherwise need its own workaround (Robert, 2026-12-15).

## What changes
- **ST-03** gave cuts three kinds: `Hole`, `Slot` and `Clip`. A fourth kind, **`Bevel`**, removes a wedge through the thickness along one whole edge of the face: the blade tilted, not turned.
- **CR-A**'s `Clip` already cuts any square-blade angle: a full-width clip is a miter or plumb cut on an end, a partial one a taper or a clipped corner. Its geometry doesn't change. What's new is that the cut list names its angle (PE-D20's second half, which no card had written yet).
- **New:** a full-length clip along a long edge (a taper, such as a cold frame's sloped side board) gets its own cut list note with the width at each end, instead of "Clip one corner".
- **Changed:** the part number rule. Two parts share a number when their cuts match after a half turn about any of the blank's three axes, so a beveled strip flipped over to face the other way is the same part with no flag.
- **New:** one `Slope` value used for every angle a plan gives, made from a rise and run (exact, as `InPlaneRotation` already is), a roof pitch ("3 in 12") or a saw angle in degrees.

## Already built, kept as is
`Cut`, `Hole`, `Slot`, `Clip`, `InPlaneRotation`, the face frame (u, v) on the blank before any turn, and the cut checks in `PlanResultChecker`. `Bevel` is added beside them in `src/Plans.Core/Results/Cut.cs`; it doesn't change how the other kinds are placed or checked. PE-D20 stands: sizes and positions stay exact `decimal`; degrees exist only in display text.

## Definition of done
This change is complete when a plan can put a bevel at any angle from 1/2 to 45 degrees on any edge, can give a clip or a turn by saw angle or roof pitch as well as by rise and run, the cut list names every bevel and miter angle the way a saw's scale reads it and every taper by its end widths, parts that match after a half turn share a number, and the checker refuses a cut that can't be made.

## Verified when
1. A test plan with a 3/4 in plywood strip beveled 45 degrees along one long edge returns that bevel and the cut list note "Rip one edge at 45°".
2. The same test plan with bevels at 15, 22.5 and 30 degrees lists "Rip one edge at 15°", "… 22.5°" and "… 30°".
3. A 1x4 with both ends mitered at 22.5 degrees lists "Miter both ends at 22.5°" with each end's mark, and a 2x6 with a 3 in 12 plumb cut lists "Miter one end at 14° (3 in 12)".
4. A 1x6 side board 48 in long with one long edge tapered from full width to 2 in lists "Taper one edge from 5 1/2" to 2"".
5. A bevel steeper than 45 degrees, two bevels on one edge, or a bevel that would leave less than 1/8 in of the face fails the result check with a message naming the part.

## Requirements
1. **Slope.** `Slope(Rise, Run)`, both `decimal`, Run > 0, the same ratio `InPlaneRotation` uses (tan θ = Rise / Run). Three ways to make one:
   - `Slope.FromRiseRun(rise, run)`: exact, for angles that come from the plan's own geometry (a cold frame's back height over its depth).
   - `Slope.FromPitch(rise, 12)`: a roof pitch, exact, and it remembers the pitch so the note can say "(3 in 12)".
   - `Slope.FromDegrees(d)`: a saw angle, `d` from 0.1 to 89.9; Rise = tan(d) to 6 decimal places, Run = 1. For set angles such as 7.5, 15, 22.5, 30, 45 and 60, and for a plan input given in degrees (the cold frame's slope). The only place the engine computes a tangent; the result is a `decimal` ratio from then on.
   `InPlaneRotation` gains a constructor from a `Slope`, so a turned part (a rafter, a brace) can be given by angle or pitch too. Existing callers don't change.
2. **The bevel.** `Bevel(Edge, Slope, LongFace)`: `Edge` is the face edge it runs along (`UMin`, `UMax`, `VMin`, `VMax`, the same edges as `Slot`); `Slope` is the blade's tilt off square, between 1/2 and 45 degrees (what table saws and miter saws tilt to); `LongFace` says which face keeps the long point (`Front` = the face the (u, v) frame is on, `Back` = the other). A bevel always runs the whole length of its edge.
3. **Two bevels per part at most,** on different edges. A bevel and a clip may share a corner; the checker allows it when the clip's line stays inside the face left after the bevel.
4. **Checks.** The result checker refuses a bevel whose slope is outside 1/2 to 45 degrees, two bevels on one edge, or a bevel that leaves less than 1/8 in of face across the part. The remaining face is the width across that edge minus (thickness × Rise / Run). [Exactly 1/8 in passes](https://github.com/r0bduff/c1x/issues/289#issuecomment-7917410229). A full-width clip steeper than 60 degrees off square is allowed but its note says to mark and cut the line (Req 6), since a miter saw doesn't swing that far.
5. **Angle text.** Degrees off square, worked out from the slope with `double` in the display step only (PE-D20), rounded to 0.1° with a trailing ".0" dropped: "45°", "22.5°", "14°", "18.4°". When the slope came from `FromPitch`, the pitch follows in brackets: "14° (3 in 12)".
6. **Cut list notes.** Written from the cuts, never typed by the plan; the blank's length, width and thickness stay the blank's (the cut list lists the board you start from):
   - Bevel along the part's length: "Rip one edge at {angle}", "both edges" when two match.
   - Bevel across an end: "Bevel one end at {angle}", "both ends" when two match.
   - Full-width clip on an end, up to 60 degrees off square: "Miter one end at {angle}, mark {DU} back from the long point", "Miter both ends at {angle}" when both ends match with the long points on the same edge (each end's mark once), "Miter both ends at {angle}, parallel" when the long points are on opposite edges (a rafter: the ends are parallel, so one saw setting cuts both).
   - Full-width clip steeper than 60 degrees: "Mark and cut one end: {DU} along, {DV} across".
   - Full-length clip along a long edge (`DU` equals the blank's length): "Taper one edge from {W} to {W − DV}", both widths measured across the board from its uncut edge, in the Cut style; when `DV` equals the width, "Taper one edge from {W} to a point". No angle (a taper is marked and cut along a line, or on a taper jig).
   - Any other partial clip (a clipped corner): "Clip one corner: {DU} by {DV}", as CR-A's marks already are; no angle.
7. **Part numbers.** Two parts share a number when they are the same blank (stock, role, length, width, thickness) and their cuts match as given or after a half turn of the blank about any one of its three axes: about the thickness axis (`UMin` ↔ `UMax`, `VMin` ↔ `VMax`, clip corners turned the same way, long face unchanged), about the length axis (`VMin` ↔ `VMax`, long face `Front` ↔ `Back`) or about the width axis (`UMin` ↔ `UMax`, long face `Front` ↔ `Back`). Hole and slot positions move the same way. The checker's two identity rules (parts sharing a number are identical; parts with different numbers differ) both use this match. There is no `Mirrored` flag: the power tool wall's two cleats, one placed flipped, match after a half turn and share a letter. The tote wall's part numbers don't change (its braces already share numbers by length and end cut).
8. **API.** Cuts in the configure response gain kind `bevel` with `edge`, `rise`, `run` and `longFace`, and every bevel and clip gains `angleText` (Req 5) so the front end and the PDF show the same words. The OpenAPI document and the generated client follow.
9. **Golden cases.**
   - PE-GC-58: the test plan's 3/4 in × 3 1/2 in × 48 in strip with a 45 degree bevel along `VMax`, long point on the front: note "Rip one edge at 45°", blank unchanged.
   - PE-GC-59: a 3/4 in × 3 1/2 in × 24 in board with both ends mitered at 22.5 degrees (`FromDegrees(22.5)`), long points on the same edge: note "Miter both ends at 22.5°, mark 1 7/16" back from the long point", blank 24 in long point to long point.
   - PE-GC-60: a 1 1/2 in × 5 1/2 in × 48 in rafter with a 3 in 12 plumb cut on one end (`FromPitch(3, 12)`): note "Miter one end at 14° (3 in 12), mark 1 3/8" back from the long point".
   - PE-GC-61: a 3/4 in × 5 1/2 in × 48 in board with a full-length clip, `DV` 3 1/2: note "Taper one edge from 5 1/2" to 2"".
10. Not in this change: drawing the bevel (EP-Model-Viewer CR-18), compound cuts (a bevel and a miter in one pass at the same end; none of the 14 launch plans' concept models uses one, so it waits for the first plan that does), curved cuts (0.9) and recessed cuts such as dados and half laps (one 0.8 change, MAP-to-1.0).

## Assumptions
- A blank is still a rectangle; a bevel only removes material from it.
- The cut list and Cut Optimizer place parts by their blank, so the board layout (EP-Cut-Optimizer ST-01) needs no change.
- Mark lengths in notes use the Cut style rounding (nearest 1/16 in), as CR-A's clip marks already do. PE-GC-59's mark is 3.5 × tan 22.5° = 1.4497 in → 1 7/16"; PE-GC-60's is 5.5 × 3/12 = 1.375 in → 1 3/8".

## Acceptance criteria
1. **CR-29.AC1** Given the test plan's strip with a 45 degree bevel along `VMax`, when configured, then its cut is `{ kind: bevel, edge: VMax, rise: 1, run: 1, longFace: Front, angleText: "45°" }` and its cut list note is "Rip one edge at 45°" (PE-GC-58).
2. **CR-29.AC2** Given bevels made with `FromDegrees` 0.5, 7.5, 15, 22.5, 30 and 45, then the notes read "Rip one edge at 0.5°", "… 7.5°", "… 15°", "… 22.5°", "… 30°" and "… 45°".
3. **CR-29.AC3** Given a 2x4 with a 30 degree bevel along `UMin` (across an end), then the note is "Bevel one end at 30°".
4. **CR-29.AC4** Given bevels at 0.4 and 45.1 degrees, then both fail the check naming the part; at 0.5 and 45, both pass.
5. **CR-29.AC5** Given a 1/2 in thick part 5/8 in wide with a 45 degree bevel across that width, then exactly 1/8 in of face remains and the check passes. With the same thickness and bevel on a 9/16 in wide part, only 1/16 in remains and the check fails, naming the part.
6. **CR-29.AC6** Given PE-GC-59, then the note is "Miter both ends at 22.5°, mark 1 7/16" back from the long point" and the blank is 24 in.
7. **CR-29.AC7** Given PE-GC-60, then the note is "Miter one end at 14° (3 in 12), mark 1 3/8" back from the long point".
8. **CR-29.AC8** Given a slope from `FromRiseRun(5, 16)` (a cold frame side), then the angle text is "17.4°" and all sizes and positions are exact decimals with no rounding from the angle.
9. **CR-29.AC9** Given a full-width clip at 70 degrees off square, then the note is "Mark and cut one end: {DU} along, {DV} across" and the check passes.
10. **CR-29.AC10** Given the power tool wall's two cleats (each a strip with a 45 degree bevel, one placed with its bevel on the other edge and its long point on the other face), then they match after a half turn and the checker accepts one part number; given two strips whose bevels differ in slope, then one part number fails the identity check.
11. **CR-29.AC11** Given an `InPlaneRotation` made from `Slope.FromPitch(3, 12)`, then the part is placed exactly as one made from run 12, rise 3.
12. **CR-29.AC12** Given the tote wall, then its configure response and golden cases are unchanged, apart from `angleText` on clips if any of its parts has one.
13. **CR-29.AC13** Given the committed OpenAPI document, then it describes the `bevel` cut and `angleText`, and the generated client compiles.
14. **CR-29.AC14** Given a 3/4 in × 5 1/2 in × 48 in board with a clip `DU` 48, `DV` 3 1/2 along `VMax` (PE-GC-61), then its note is "Taper one edge from 5 1/2" to 2""; given `DV` 5 1/2, then "Taper one edge from 5 1/2" to a point"; given `DU` 12, then "Clip one corner: 12" by 3 1/2"".
15. **CR-29.AC15** Given a 1 1/2 in × 1 1/2 in × 30 in 2x2 with both ends clipped full width at 20 degrees, long points on opposite edges, then its note is "Miter both ends at 20°, parallel" with the end mark once.

## Questions
(none)

## Implementation notes
Built on `story/EP-Plan-Engine/CR-29`.

The release merge combines CR-36's turn axis with CR-29's cut angle fields in the configure response. A turn built from a slope can specify any of the three axes and defaults to thickness. The AC11 test compares pitch and rise/run turns about each axis.

**What was built** (all in `src/Plans.Core/Results/` unless said)
- `Slope.cs`: `Slope` with `FromRiseRun`, `FromPitch`, `FromDegrees`. `InPlaneRotation` also takes a `Slope`.
- `Cut.cs`: the `Bevel` cut and `LongFace`. `Clip.EndCut(corner, slope, width, orientation)` makes a full-width end cut from a slope and keeps the pitch.
- `CutNotes.cs`: the angle text and the cut list note.
- `PlanResultChecker.cs`: the bevel checks (under rule 2.5) and part numbers that match after a half turn (rule 2.3).
- `src/Plans.Api/Contracts/PartDto.cs`: the `bevel` cut and `angleText`. The client and the tote wall's recorded responses were regenerated (only `angleText` was added). Two hand-written web test parts gained `angleText` so they still compile.

**Decisions left to the builder**
- **The note is not in the configure response.** Req 8 lists only `bevel` and `angleText`, and AC12 allows no other change to the tote wall's response. `CutNotes.For(part)` gives the words; the cut list page and the PDF need a later card to carry them.
- **A part with several notes** joins them with "; ".
- **Every clip has `angleText`**, tapers and clipped corners too: the angle off a square cut across the board. Their notes name no angle.
- **Parallel ends** read "Miter both ends at 20°, parallel, mark 9/16\" back from the long point".
- **A clip sharing a corner with a bevel** (Req 3) passes only when its distance across the beveled edge is no more than the width the bevel leaves. So a full-width miter at that corner is refused. This is the strict reading; no launch plan needs both on one corner.
- **Two bevels on opposite edges with long points on the same face** narrow that other face twice, so the 1/8 in check adds them.
- **The 1/2 degree limit** is `tan 0.5°` to 6 places (0.008727), the same value `FromDegrees(0.5)` gives, so no degrees are used in the check.
- **60 degrees** is compared using the six-place slope before display rounding, so `FromDegrees(60)` is still a miter.
- **Part numbers** compare cuts in each part's own (u, v) face, as before this change. Two equal blanks laid with their length along different face axes are not turned into one another first.

**AC → test** (`AngledCutsTests` in Core, `AngledCutsApiTests` in Api)

| AC | Test |
|---|---|
| CR-29.AC1 | `CR29_AC1_AFortyFiveDegreeRipBevel_GoldenCase58`, `CR29_AC1_ABevelOnTheWire` |
| CR-29.AC2 | `CR29_AC2_TheNoteReadsTheSawAngle` |
| CR-29.AC3 | `CR29_AC3_ABevelAcrossAnEnd` |
| CR-29.AC4 | `CR29_AC4_ABevelIsBetweenHalfADegreeAndFortyFive` |
| CR-29.AC5 | `CR29_AC5_AtLeastAnEighthOfFaceMustRemain` |
| CR-29.AC6 | `CR29_AC6_MiterBothEnds_GoldenCase59` |
| CR-29.AC7 | `CR29_AC7_APitchPlumbCutNamesThePitch_GoldenCase60` |
| CR-29.AC8 | `CR29_AC8_ARiseAndRunSlopeKeepsSizesExact` |
| CR-29.AC9 | `CR29_AC9_ASteepEndIsMarkedAndCut` |
| CR-29.AC10 | `CR29_AC10_CleatsThatMatchAfterAHalfTurnShareANumber`; also `CR29_Req7_HolesSlotsAndClipsTurnWithTheBlank` |
| CR-29.AC11 | `CR29_AC11_ARotationFromAPitchIsTheSameAsOneFromRunAndRise` |
| CR-29.AC12 | `CR29_AC12_TheToteWallsClipsGainOnlyAnAngle`, the tote wall golden and fixture tests |
| CR-29.AC13 | `CR29_AC13_OpenApiDescribesTheBevelAndTheAngle`; the web build compiles the client |
| CR-29.AC14 | `CR29_AC14_TapersAndClippedCorners_GoldenCase61` |
| CR-29.AC15 | `CR29_AC15_ParallelEndsAreOneSawSetting` |

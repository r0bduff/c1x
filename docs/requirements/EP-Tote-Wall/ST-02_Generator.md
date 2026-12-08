# ST-02: Tote wall generator

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-01 |
| Design refs | [decisions.md](decisions.md) TW-D1–TW-D11, TW-D15–TW-D27; EP-Plan-Engine PE-D6, PE-D19 (turned parts) and [paper-test.md](../EP-Plan-Engine/paper-test.md) §5; platform design doc §5.3 |

## Intent
To turn a user's tote wall inputs into the complete rack (every board with its size, position and part number, plus hardware, build steps and summary numbers), so the user can see, cut and build exactly the rack they configured, because the 3D model, cut list and build guide are all derived from this one output.

## Definition of done
This story is complete when configuring any valid tote wall returns the full result, and the result for every `ok` golden case matches the expected parts, hardware and summary exactly.

## Verified when
1. The default 4 × 5 returns 10 uprights at 81½, two 2x4 and two treated stringers at 91½, 40 rails, 20 totes and two 2-bay back braces at 93¾, with rail tops 15⅞ … 79⅞, and "Boards: 8 ft".
2. Every tote sits with its lip on its two rails and an even gap above and below, and each brace runs from the floor at one end of its section to the top of the frame at the other.
3. Changing 4 × 4 to 5 × 5 keeps every existing part id.

## Requirements
1. **Geometry** per TW-D1–TW-D11, TW-D22 and TW-D23–TW-D27, using the shared `ToteWallGeometry` from ST-01. `pitch = T + o`; `S` = top stringer bottom; rail height `rw` = `(W − k) / 2` (1 11/16, `k` = 0.125) when `ripRails` is on, `W` (3½) when off; b is 0-based in formulas, i = 0 … B. **`zb`** = `T` when free-standing, 0 when wall-mounted (TW-D25): add `zb` to every Z in the table below.
2. **Parts** (ids TW-D21, part numbers TW-D15, display hints TW-D20, steps TW-D16), all role `cut` unless stated:

   | Part | Per | Stock | L × W × Th | Orientation (X / Y / Z) | Min corner (back / front) |
   |---|---|---|---|---|---|
   | Bottom stringer `S-02` (`treatedBottom` on) or `S-01` (off) | frame | 2x4-treated or 2x4 | width × W × T | L / Th / W | (0, 0, 0) / (0, 0, d − W) |
   | Top stringer `S-01` | frame | 2x4 | width × W × T | L / Th / W | (0, S, 0) / (0, S, d − W) |
   | Upright `U-01` | frame × i | 2x4 | (S − T) × W × T | Th / L / W | (i·pitch, T, 0) / (i·pitch, T, d − W) |
   | Left rail `R-01` (ripped) or `R-02` (whole) | bay × row | 2x4 | d × rw × T | Th / W / L | (T + b·pitch, railTop − rw, 0) |
   | Right rail, same | bay × row | 2x4 | d × rw × T | Th / W / L | ((b + 1)·pitch − T, railTop − rw, 0) |
   | Tote `B-01` (role `reference`) | bay × row | tote id or `custom` | d × r × h | W / Th / L | (T + b·pitch + (o − r)/2, railTop − L, 0) |
   | Back brace `X-NN` (free-standing only) | section s | 2x4 | Lb × W × T | L / W / Th, `Rotation { Run, Rise }`, clips `UMinVMax` and `UMaxVMin` (DU, DV = W) | (u 0, v 0) corner at (x0, T, 0), on top of the bottom stringer, where x0 = the section's first upright × pitch; `Min` is the turned blank's bounding-box minimum (EP-Plan-Engine CR-A): `Min = (x0 − W·sinθ, T, 0)` with sinθ = Rise / √(Rise² + Run²) (so brace-1's `Min.X` is negative: that is cut-off waste); Z `0 … T`, no `zb` |

   (Ids use 1-based b, n and s. For the tote, length = d, width = r, thickness = h, oriented so r runs along X, h along Y, d along Z. Totes carry the container hints in TW-D20. Brace sections, `Lb`, Rise, Run and DU per TW-D24 and TW-D26.)
3. **Hardware** per TW-D18 with codes and names: `screw-3in` "3 in construction screws" (frames, plus braces when free-standing); `screw-2-5in` "2 1/2 in construction screws"; `wall-screw` "1/4 x 3 1/2 in structural screws", only when wall-mounted. No sill gasket.
4. **Steps** per TW-D16 with these plain titles and hardware codes:
   1. "Build the back and front frames" (`screw-3in`).
   2. "Rip and install the rails", or "Install the rails" when `ripRails` is off (`screw-2-5in`).
   3. Free-standing: "Brace the back" (`screw-3in`; the brace parts). Wall-mounted: "Attach the rack to the wall" (`wall-screw`; no parts).
   4. "Slide in the totes" (none).
5. **Summary** per TW-D19: `overallWidth` (in, headline, label "Wide"), `toteCount` (count, headline, label "Totes"), `overallHeight` (in, "Tall"), `overallDepth` (in, "Deep"), `boardLength` (ft, "Boards": the shortest `2x4` stock length every cut part fits, braces included; uses EP-Plan-Engine CR-09's feet unit), `railHeights` table (columns "Row", "Rail top"; one row per rail row, bottom first).
6. Output order: parts grouped by step, then by id; deterministic across calls.
7. **Front-end fixture (EP-Model-Viewer MV-D8):** commit the API's configure response for the default build (no inputs, the same as TW-GC-01) as `web/src/testing/fixtures/tote-wall-default.json`, produced by the real endpoint, with a test in `tests/Plans.Api.Tests` that fails if it no longer matches what the endpoint returns. Record TW-GC-17 (5 × 5) the same way as `web/src/testing/fixtures/tote-wall-5x5.json` (EP-Model-Viewer ST-07 and ST-09 use it). When a later change alters the response (e.g. EP-Plan-Engine CR-11 adds `extent`), the same test makes that change re-record both. These are the only files this story adds under `web/`.
8. Not in this story: cut-list grouping and stock counts, showing end-cut marks and angles (EP-Builds-and-Guide, PE-D20), optimization, step text beyond plain titles, any `web/` change other than the fixture in requirement 7.

## Assumptions
- ST-01 is done: the plan is registered, validates, and `ToteWallGeometry` exists.
- EP-Plan-Engine's result model and `PlanResultChecker` (ST-03) are available.
- Gate TW-G1 passed (2026-12-06) and, after the brace reopening, again: every decision and golden case is confirmed.
- EP-Plan-Engine's turned parts (CR-A, built in ST-03 and released in 0.1.0) are available: `InPlaneRotation`, clips, the decimal square root and the checker's floor rule.

## Acceptance criteria
1. **ST-02.AC1** For every golden case with `outcome: ok`, rail tops, overall width/height/depth and tote count in the summary equal the expected values exactly.
2. **ST-02.AC2** For every such case, grouping the `cut` parts by part number gives exactly the expected `cutList` (part number, stock, quantity, length, width, thickness), and grouping `reference` parts gives `reference`.
3. **ST-02.AC3** For every such case, hardware quantities equal `expected.hardware` (no other hardware codes present) and step titles equal `expected.steps` in order.
4. **ST-02.AC4** For every such case, the result passes `PlanResultChecker` (EP-Plan-Engine ST-03).
5. **ST-02.AC5** Geometry sanity for TW-GC-01:
   - no two `cut` parts overlap in volume, judged on finished outlines for turned parts (neighbouring braces' bounding boxes overlap; their real shapes don't);
   - each rail's top equals its row's rail top, and its side face is flush against an upright's inside face;
   - every tote's lip lands on its rails (tote min Y + L = rail top) with ⅜" play each side of the rim;
   - the bottom row's totes sit `gap` above the bottom stringer's top, and the top row's lids sit `gap` below the top stringer;
   - each brace's lowest point is at Y `T` (top of the bottom stringer) at its section's left outer face, its highest point is within 1/16 below `S` (underside of the top stringer) at the right outer face, its ends are plumb within 1/16, and it lies wholly in Z `0 … T` (behind every other part).
6. **ST-02.AC6** Part ids for a 5 × 5 configuration are a superset of those for 4 × 4 (ids stable across resizes).
7. **ST-02.AC7** TW-GC-07's output equals TW-GC-01's (parts, hardware, steps, summary).
8. **ST-02.AC8** TW-GC-11 (no table saw) has the same part ids, rail tops and positions in X and Z as TW-GC-01; only rail height, part number and step 2's title differ. TW-GC-12 (untreated) differs from TW-GC-01 only in the bottom stringers' stock, part number and display hint.
9. **ST-02.AC9** For every case with `braces`, each brace's id, part number, bays spanned, length and end cut (the clips' DU) equal the expected values exactly, and `atan(Rise / Run)` in degrees is within 0.05 of `angleDegrees`.
10. **ST-02.AC10** TW-GC-13 (wall-mounted) has no brace parts, and every other part is TW-GC-01's part moved −1½ in Z; same ids otherwise.
11. **ST-02.AC11** Brace sections follow TW-D24: the default (TW-GC-01) gets 2 + 2 on 8 ft boards; TW-GC-17 (5 × 5) gets 3 + 2 on the 10 ft boards its stringers need; TW-GC-05 (8 bays) gets 4 + 4; TW-GC-15 gets 2 + 2 on the 12 ft boards its uprights need. In every case `boardLengthFeet` is the same with and without the braces.
12. **ST-02.AC12** For every `ok` case, the `boardLength` summary value equals `expected.boardLengthFeet`.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

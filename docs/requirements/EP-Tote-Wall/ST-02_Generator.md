# ST-02: Tote wall generator

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-01 |
| Design refs | [decisions.md](decisions.md) TW-D1–TW-D11, TW-D15–TW-D22; platform design doc §5.3 |

## Intent
To turn a user's tote wall inputs into the complete rack (every board with its size, position and part number, plus hardware, build steps and summary numbers), so the user can see, cut and build exactly the rack they configured, because the 3D model, cut list and build guide are all derived from this one output.

## Definition of done
This story is complete when configuring any valid tote wall returns the full result, and the result for every `ok` golden case matches the expected parts, hardware and summary exactly.

## Verified when
1. The default 5 × 5 returns 12 uprights at 81½, two 2x4 and two treated stringers at 114, 50 rails and 25 totes, with rail tops 15⅞ … 79⅞.
2. Every tote sits with its lip on its two rails and an even gap above and below.
3. Changing 4 × 4 to 5 × 5 keeps every existing part id.

## Requirements
1. **Geometry** per TW-D1–TW-D11 and TW-D22, using the shared `ToteWallGeometry` from ST-01. `pitch = T + o`; `S` = top stringer bottom; rail height `rw` = `(W − k) / 2` (1 11/16, `k` = 0.125) when `ripRails` is on, `W` (3½) when off; b is 0-based in formulas, i = 0 … B.
2. **Parts** (ids TW-D21, part numbers TW-D15, display hints TW-D20, steps TW-D16), all role `cut` unless stated:

   | Part | Per | Stock | L × W × Th | Orientation (X / Y / Z) | Min corner (back / front) |
   |---|---|---|---|---|---|
   | Bottom stringer `S-02` (`treatedBottom` on) or `S-01` (off) | frame | 2x4-treated or 2x4 | width × W × T | L / Th / W | (0, 0, 0) / (0, 0, d − W) |
   | Top stringer `S-01` | frame | 2x4 | width × W × T | L / Th / W | (0, S, 0) / (0, S, d − W) |
   | Upright `U-01` | frame × i | 2x4 | (S − T) × W × T | Th / L / W | (i·pitch, T, 0) / (i·pitch, T, d − W) |
   | Left rail `R-01` (ripped) or `R-02` (whole) | bay × row | 2x4 | d × rw × T | Th / W / L | (T + b·pitch, railTop − rw, 0) |
   | Right rail, same | bay × row | 2x4 | d × rw × T | Th / W / L | ((b + 1)·pitch − T, railTop − rw, 0) |
   | Tote `B-01` (role `reference`) | bay × row | tote id or `custom` | d × r × h | W / Th / L | (T + b·pitch + (o − r)/2, railTop − L, 0) |

   (Ids use 1-based b and n. For the tote, length = d, width = r, thickness = h, oriented so r runs along X, h along Y, d along Z. Totes carry the container hints in TW-D20.)
3. **Hardware** per TW-D18 with codes and names: `screw-3in` "3 in construction screws"; `screw-2-5in` "2 1/2 in construction screws"; `wall-screw` "1/4 x 3 1/2 in structural screws", only when `TIP_RISK` fires. No sill gasket.
4. **Steps** per TW-D16 with these plain titles and hardware codes:
   1. "Build the back and front frames" (`screw-3in`).
   2. "Rip and install the rails", or "Install the rails" when `ripRails` is off (`screw-2-5in`).
   3. "Slide in the totes" (none).
   4. Only when `TIP_RISK` fires: "Attach the rack to the wall (recommended)" (`wall-screw`; no parts).
5. **Summary** per TW-D19: `overallWidth` (in, headline, label "Wide"), `toteCount` (count, headline, label "Totes"), `overallHeight` (in, "Tall"), `overallDepth` (in, "Deep"), `railHeights` table (columns "Row", "Rail top"; one row per rail row, bottom first).
6. Output order: parts grouped by step, then by id; deterministic across calls.
7. Not in this story: cut-list grouping and stock counts (EP-Builds-and-Guide), optimization, step text beyond plain titles, any `web/` change.

## Assumptions
- ST-01 is done: the plan is registered, validates, and `ToteWallGeometry` exists.
- EP-Plan-Engine's result model and `PlanResultChecker` (ST-03) are available.
- Gate TW-G1 passed (2026-12-06): every decision and golden case is confirmed.

## Acceptance criteria
1. **ST-02.AC1** For every golden case with `outcome: ok`, rail tops, overall width/height/depth and tote count in the summary equal the expected values exactly.
2. **ST-02.AC2** For every such case, grouping the `cut` parts by part number gives exactly the expected `cutList` (part number, stock, quantity, length, width, thickness), and grouping `reference` parts gives `reference`.
3. **ST-02.AC3** For every such case, hardware quantities equal `expected.hardware` (no other hardware codes present) and step titles equal `expected.steps` in order.
4. **ST-02.AC4** For every such case, the result passes `PlanResultChecker` (EP-Plan-Engine ST-03).
5. **ST-02.AC5** Geometry sanity for TW-GC-01:
   - no two `cut` parts overlap in volume;
   - each rail's top equals its row's rail top, and its side face is flush against an upright's inside face;
   - every tote's lip lands on its rails (tote min Y + L = rail top) with ⅜" play each side of the rim;
   - the bottom row's totes sit `gap` above the bottom stringer's top, and the top row's lids sit `gap` below the top stringer.
6. **ST-02.AC6** Part ids for a 5 × 5 configuration are a superset of those for 4 × 4 (ids stable across resizes).
7. **ST-02.AC7** TW-GC-07's output equals TW-GC-01's (parts, hardware, steps, summary).
8. **ST-02.AC8** TW-GC-11 (no table saw) has the same part ids, rail tops and positions in X and Z as TW-GC-01; only rail height, part number and step 2's title differ. TW-GC-12 (untreated) differs from TW-GC-01 only in the bottom stringers' stock, part number and display hint.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

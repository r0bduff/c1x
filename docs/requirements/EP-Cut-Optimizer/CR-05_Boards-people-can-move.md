# CR-05: Buy boards people can move → ST-01

| Field | Value |
|---|---|
| Epic | EP-Cut-Optimizer |
| Type | Change request |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.7.2 |
| Depends on | ST-01 |
| Design refs | EP-Tote-Wall TW-D19, TW-D28 |

## Intent
To tell the builder to buy 8 and 10 ft boards, because those are what people can realistically get home, unless longer ones save a lot of money.

## What Robert said (2026-12-30)
"People can realistically only move an 8 or 10 ft board. However if a 12 or 16 heavily optimizes the material cost it's what we should recommend."

## Requirements
1. **Mixed lengths.** Boards of one stock may be different lengths (changes ST-01 Req 1). Each cut goes where the whole set costs least.
2. **8 and 10 ft first.** A 12 or 16 ft board is bought only for a part that fits nothing shorter.
3. **Unless it saves a lot.** Longer boards are used for everything when that cuts the cost of that stock by 20% or more. (20% is Claude's reading of "heavily".)
4. **Kerf, rips and order** are as ST-01 Req 2 to 4: 1/8" cuts, and the same layout every time.
5. **The summary says "Longest board needed"** in place of "Boards", because a build may now use several lengths. The number is unchanged.

## Acceptance criteria
1. **CR-05.AC1** Given the default tote wall, then it still buys 21 8 ft 2x4s and 2 treated 8 ft 2x4s.
2. **CR-05.AC2** Given a 5 bay tote wall, then it buys 22 8 ft and 3 10 ft 2x4s and 2 treated 10 ft 2x4s, not all 10 ft.
3. **CR-05.AC3** Given parts that all fit a 10 ft board, then 12 and 16 ft boards appear only when they save 20% or more.

## Implementation notes
- `BoardLayouter.CheapestBoards` in `Plans.Core/Layout/BoardLayout.cs`, with the two numbers at the top (`EasyToMove`, `WorthHauling`).
- Measured over 576 tote wall sizes: the average lumber cost falls from $91.83 to $88.33. 92 sizes, mostly 6 bays and up, cost a few dollars more because their uprights now come from 8 ft boards instead of 12 or 16 ft ones.
- ST-01.AC9 (every board of TW-GC-05 is 16 ft) no longer holds.

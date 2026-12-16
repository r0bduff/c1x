# ST-01: Boards to buy and how to cut each one

| Field | Value |
|---|---|
| Epic | EP-Cut-Optimizer |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Depends on | none (uses part letters from EP-Plan-Engine/CR-22 when present) |
| Design refs | Epic "Already decided"; EP-Builds-and-Guide notes ("Ripped parts in the v1 stock count"); C1X plan writing guide §3 (shopping list and cutting diagrams); TW-D19, TW-D24, PE-D17 |

## Intent
To tell the builder exactly how many boards of each kind to buy and which pieces to cut from each board, at their size, so they buy once and waste little, because a plain parts list buys too much (the tote wall's 40 rails come from 7 boards, not 40) and the shopping list and cutting diagram need the count.

## Already built, kept as is
The tote wall's "Boards" summary (TW-D19, `BoardLengthFeet` in the generator) stays as it is; requirement 1 gives the same answer, and AC9 holds the two together. The layout is a plan-agnostic step in `Plans.Core` (its own folder, for example `Plans.Core/Layout`), run by `PlanEngine` after a plan generates its parts, so no generator, controller or front-end code changes for it. It replaces the "simple stock count" that the EP-Builds-and-Guide outline planned for the cut list.

## Definition of done
This story is complete when every configure response includes a board layout for its board parts: the boards to buy by stock and length, and the pieces on each board with the saw kerf allowed for, and the default tote wall's layout matches its golden case.

## Verified when
1. The default tote wall's layout buys 21 8 ft 2x4s and 2 8 ft treated 2x4s (proposed golden value; see Questions).
2. Its rails are cut as 30" pieces, three to a board, each ripped into two rails.
3. A test plan of mixed lengths gets a layout where no board holds more than its length, kerf included.

## Requirements
1. **Board length.** For each board stock (kind `board`), every board in the layout is the same length: the shortest length the store sells (PE-D17: 8, 10, 12, 16 ft) that the longest part of that stock fits. This matches the "Boards" summary (TW-D19), so the two never disagree.
2. **Kerf.** 1/8" between pieces on a board, and along a rip. No kerf after the last piece on a board. Board ends are used as they come (no trim allowance; see Questions).
3. **Rips.** A part narrower than its stock is cut from a full-width piece ripped lengthwise: as many parts side by side as fit, `floor((stock width + kerf) / (part width + kerf))`. A 1 11/16" rail from a 3 1/2" 2x4 comes two to a rip. The layout places the full-width piece; the rip yields its parts.
4. **Packing.** First fit, longest piece first: each piece goes on the first board with room, else a new board. Ties in length go in part-number order, then part-id order. The result is the same every time for the same parts (no randomness), so saved builds regenerate identically.
5. **Result.** The configure response gains a `boardLayout`: for each stock, the board length, the board count, and each board's pieces in cutting order, each with its part number, letter (when the plan declares letters), length, how many parts it yields after ripping, and the board's leftover length. It also gains one `buyList` for the whole build, one line per stock and length: stock id, kind (`board`), length, count. ST-02 adds its sheet lines to the same `buyList`, so the shopping list reads one list.
6. **Reference parts and sheets** are not in the board layout. Sheets are counted in ST-02.
7. **Locked plans.** The layout holds cut sizes, so it is part of what an unpaid visitor must not get from a paid plan (release 0.7, item 40). Nothing extra is needed now: unreleased plans never leave the server (EP-Plan-Engine CR-20).
8. **Golden cases.** Each plan's golden cases gain the board buy list for at least the default build; the tote wall's TW-GC-01, TW-GC-05 (8 bays, 16 ft boards) and TW-GC-11 (whole-board rails) get it (values in Questions, AC1, AC4 and AC9).
9. Not in this story: choosing other stock lengths, mixing lengths to waste less, caching layouts by cut-list hash, prices, and the drawing of the layout (the cutting diagram, release plan item 23).

## Assumptions
- Cut parts carry their stock, length and width (ST-03), so the layout needs nothing plan-specific.
- 8 ft boards are the common case (TW-D28); longer stock only when a part needs it.

## Acceptance criteria
1. **ST-01.AC1** Given TW-GC-01, then the buy list is 2x4 × 8 ft × 21 and treated 2x4 × 8 ft × 2 (once confirmed).
2. **ST-01.AC2** Given TW-GC-01, then the rails come from 7 boards: six boards with three 30" pieces and one with two, each piece yielding 2 rails (40 rails).
3. **ST-01.AC3** Given TW-GC-01, then every upright (81 1/2") is on its own board, and each board's leftover is its length minus its pieces and the kerfs between them.
4. **ST-01.AC4** Given TW-GC-11 (whole-board rails), then rails are not ripped (one rail per piece) and the buy list is 2x4 × 8 ft × 28 and treated 2x4 × 8 ft × 2 (once confirmed).
5. **ST-01.AC5** Given a test plan with pieces 50", 46", 46" and 4" of one stock on 8 ft boards, then board 1 holds 50" and 4" and board 2 holds both 46" pieces (50" + 1/8" + 46" is 96 1/8", which doesn't fit).
6. **ST-01.AC6** Given the same inputs twice, then the layout is identical.
7. **ST-01.AC7** Given a configure call with errors, then there is no layout.
8. **ST-01.AC8** Given the committed OpenAPI document, then it describes `boardLayout` and `buyList` and the generated client compiles.
9. **ST-01.AC9** Given TW-GC-05 (8 bays), then every board in the layout is 16 ft, matching its "Boards" summary of 16 ft, and the buy list is 2x4 × 16 ft × 19 and treated 2x4 × 16 ft × 2 (once confirmed).

## Questions
- **Golden values to confirm.** TW-GC-01: 21 × 8 ft 2x4 (2 braces, 2 stringers, 10 uprights, 7 rail boards) and 2 × 8 ft treated 2x4. This matches the plan writing guide's example ("2x4 x 8 ft x 21"). Worked the same way: TW-GC-11 (whole-board rails) 28 × 8 ft 2x4 and 2 treated; TW-GC-05 (8 bays, 16 ft boards) 19 × 16 ft 2x4 and 2 × 16 ft treated. (The 0.5.0 card review worked all three through requirement 4 by hand and got the same counts: TW-GC-05 puts two rail pieces on each brace board's offcut, 2 stringer + 2 brace + 9 upright + 6 rail boards.)
- **Board ends.** Allow nothing for trimming factory ends (proposed), or take 1/2" off each board? Nothing keeps the tote wall's 81 1/2" uprights and 91 1/2" stringers on 8 ft boards with room to spare; 1/2" still fits them.
- **One board length or mixed?** Proposed: every board of a stock is the same length, matching the "Boards" summary, so a wide rack (TW-GC-05) buys all 16 ft boards. The other choice buys each part on the shortest board it fits (uprights on 8 ft, stringers on 16 ft), which wastes less but means two lengths to haul.
- **Spares.** Add an extra board to the buy list (some sellers add 10%)? Proposed no; the shopping list story can add a line suggesting one.

## Implementation notes
(filled in by the build agent)

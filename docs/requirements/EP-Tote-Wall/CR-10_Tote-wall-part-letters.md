# CR-10: Tote wall part letters

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Change request (→ ST-02) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Depends on | EP-Plan-Engine/CR-22 (part letters and the shared letter check) |
| Design refs | TW-D15, TW-D21; C1X plan writing guide §3 "Part letters" (Robert's rule, 2026-12-14); design system, part letter pill |

## Intent
To give every part a builder cuts for the tote wall a single letter (A, B, C) that stays the same at every size, so the builder can pencil it on each piece and find it again in the cut list, the board layout and the steps, because Robert's rule is that builders see simple letters, never codes like U-01.

## What changes
- **TW-D15** part numbers stay for the engine and golden cases. Each cut part also gets a **letter**, declared by the plan as EP-Plan-Engine CR-22 asks.
- Split out of EP-Tote-Wall CR-09 in the 0.5.0 card review, so the cut list and board layout can use letters before the step wording is settled.

## Already built, kept as is
Part ids (TW-D21), part numbers (TW-D15), sizes, positions, step numbers and hardware are untouched. The plan stays `tote-wall@1` (TW-D35): letters add a field and change no part.

## Definition of done
This change is complete when every cut part in every tote wall build carries its letter, totes carry none, a part keeps its letter at every size and option, the tote wall passes the shared letter check, and every golden case passes with its letters.

## Verified when
1. The default build (TW-GC-01) returns uprights as A, rails as B, stringers as C, treated stringers as D and braces as E, and totes with no letter.
2. A build with ripping off (TW-GC-11) still has rails as B, and one with treated bottoms off (TW-GC-12) has no D.
3. Every golden case passes, with nothing changed but the new letters.

## Requirements
1. **Letters** (proposed; see Questions), in the order the builder first cuts the parts: **A** Upright (`U-01`) · **B** Rail (`R-01` ripped, or `R-02` whole board; never both in one build, so they share B, declared exclusive as CR-22 Req 4 allows) · **C** Stringer (`S-01`) · **D** Treated stringer (`S-02`) · **E**, **F**, … Brace (`X-01`, `X-02`, …, one letter per brace length, in part-number order). Totes have no letter.
2. **Gaps.** When treated bottoms are off, D is simply missing and the braces keep E onward.
3. **Golden cases.** TW-GC-01 gains the letter of each part in its cut list. Every other case passes unchanged apart from the new `letter` on its parts.
4. Not in this story: where the front end shows letters (cut list, steps, 3D labels), and the step captions that name them (CR-09).

## Assumptions
- EP-Plan-Engine CR-22 is merged.
- The brace part numbers (`X-01`, `X-02`, …) follow TW-D24's brace sections, so a build has at most as many brace letters as brace lengths.

## Acceptance criteria
1. **CR-10.AC1** Given TW-GC-01, when configured, then every `U-01` part has letter A, every `R-01` part B, every `S-01` part C, every `S-02` part D, every `X-01` part E, and no tote has a letter.
2. **CR-10.AC2** Given TW-GC-11 (ripping off), then every rail is part `R-02` with letter B.
3. **CR-10.AC3** Given TW-GC-12 (treated bottoms off), then no part has letter D and every other letter is as in requirement 1.
4. **CR-10.AC4** Given TW-GC-09 (braces of two lengths, `X-01` and `X-02`), then `X-01` braces have E and `X-02` braces have F.
5. **CR-10.AC5** Given every golden case, then the tote wall passes the shared letter check (EP-Plan-Engine CR-22) and every case passes.

## Questions
- **Letters.** A Upright, B Rail, C Stringer, D Treated stringer, E and on for braces, as the writing guide's example. Do you want the treated stringer to share C with the plain stringer instead (they're the same length; the shopping list already separates the lumber)? (Moved here from CR-09.)

## Implementation notes
- `ToteWallV1` declares `PartLetters` and `ExclusivePartNumbers` (`R-01`/`R-02` share B, as CR-22 Req 4 allows). CR-22's engine stamps the letters; the generator is untouched, so ids, sizes, positions and the plan version (`tote-wall@1`) don't change.
- Braces are declared `X-01` to `X-08` (letters E onward, skipping I, via `PartLetters.At`): a build has at most one brace section per bay and bays top out at 8. `CR10_Req1` builds 8 bays and runs the letter check.
- Tests: `tests/Plans.Core.Tests/ToteWall/ToteWallLetterTests.cs`, one per AC, reading each case's inputs from `golden-cases.json`.
- `golden-cases.json` was not edited (agents don't change golden files), so Req 3's "TW-GC-01 gains the letter of each part" is checked in the tests, not in the file. Adding letters to the file is a requirements change for Robert.
- The open question (treated stringer sharing C) is unanswered; built as the ACs say (D).
- Recorded web fixtures re-recorded with `C1X_RECORD_FIXTURES=1`; the only difference is the new `letter` on cut parts.
- Notes copied here at review (PR #351): a hook blocked the build agent's edit.

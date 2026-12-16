# DF-003: Size-limit and longest-board messages read wrong in three cases

| Field | Value |
|---|---|
| Status | Open (drafted by the 0.4.0 continuity review, 2026-12-15; filed on Robert's yes) |
| Severity | Minor |
| Found in | EP-Plan-Engine/CR-16 (the shared size-limit check) and EP-Tote-Wall/CR-07 (the tote wall's checks); the board-length wording since EP-Plan-Engine/CR-13 |
| Found in build | `release/0.4.0` at `4d24204` (no rc deployed with the checks yet) |
| Fixed in build | pending UAT |
| Found by | Build reviews of #190, #194 and #242 (follow-up cards #191, #198, #241) |
| Golden case that should have caught it | TW-GC-20 and TW-GC-24 (they pinned the wrong wording; corrected in this fix) |
| Card fields | Back end · Sonnet · Size S · Release 0.4.0 · Depends on: none |

Replaces follow-up cards #191, #198 and #241, which close when this card is filed. Robert's rule (2026-12-15): bugs are fixed, not parked.

## Steps to reproduce
1. Configure the default tote wall (TW-GC-01, 84 1/2" tall) with Max height set to exactly 84 1/2".
2. Configure it again with no Max height set.
3. Configure a 5-bay tote wall with a treated bottom while treated boards are sold only up to 8 ft (the case in `ToteWallValidationTests`, around line 273).

## Expected
1. At exactly the limit the check still fails as a warning (Robert, 2026-12-12: max height warns, and triggers at or above the limit), and it says so plainly: title "Too tall for your ceiling", detail `Right at the limit`, message `84 1/2" tall: right at your ceiling of 84 1/2".` The same for width: `Right at the limit`, `91 1/2" wide: right at your max width of 91 1/2".`
2. With no limit set, the passing row doesn't claim the build fits a limit that doesn't exist: title `No max height set` (or `No max width set`), message `No max height set.` It stays a pass, so the result still lists every check (CR-16).
3. The longest-board message writes the board the way the summary does since CR-13: `… wider than the longest board (8'), so build two racks side by side.` (feet and inches, `LengthStyle.Size`).
4. Two check messages with the same fields and the same status are equal, whether the status was set or came from the severity.

## Actual
1. `84 1/2" tall, but your ceiling is 84 1/2": 0" too tall.` and detail `0" over`.
2. Title `Fits under your ceiling` with detail `No max height set`.
3. `(8 ft)`.
4. `ValidationMessage` compares a private nullable status field, so a message with the status set to its default and one without compare unequal.

Nobody sees 1 and 2 today (the plan page has no Checks section), but the limit box (EP-Plan-Page/ST-08) and the 0.5 size-panel warnings read these checks.

## Fix notes
- `src/Plans.Core/Rules/SharedRules.cs` `CheckSizeLimit`: an at-the-limit branch (size == max) with the wording above; the not-set branch's title. Update `SharedRulesTests` (line ~41).
- `src/Plans.Core/Plans/ToteWall/ToteWallV1.cs` `FormatBoard`: use `InchFormatter.Format(inches, LengthStyle.Size)`; update the expected text in `ToteWallValidationTests` (~line 283). This changes a pinned message on purpose: it is the fix.
- `src/Plans.Core/Results/ValidationMessage.cs`: leave the status out of equality, or store it only when it differs from the severity's default.
- Golden cases (Robert, 2026-12-15: update them in this fix): TW-GC-20 already is TW-GC-01 with `ceilingHeight` 84.5, so it is the at-the-limit case and no new one is added. TW-GC-20 and TW-GC-24 now expect detail `Right at the limit`; TW-GC-01, 04, 13, 20, 21, 22, 23 and 24 expect the not-set titles. Its AC is `DF003_AC1`; the not-set title (`DF003_AC2`), the board wording (`DF003_AC3`) and equality (`DF003_AC4`) get unit tests.
- No front-end change: the page shows the engine's words.

### Built
- `SharedRules.CheckSizeLimit`: at-the-limit branch (`Right at the limit`, plain message; height says "ceiling", width says "max width"); not-set title is now `No max height set` / `No max width set`.
- `ToteWallV1`: the longest-board message uses `InchFormatter.Format(.., LengthStyle.Size)`; `FormatBoard` removed.
- `ValidationMessage`: explicit `Equals`/`GetHashCode` compare the resulting `Status`, not the private field.
- Golden cases were already updated by the requirements commit; the tote wall golden tests load them.

### Tests
- DF003_AC1: `DF003_AC1_AtTheLimitSaysSoPlainlyForHeightAndWidth`, `CR16_AC4_SizeLimitIs...`, `CR08_AC2_AC3_AC4_...` (TW-GC-20/24).
- DF003_AC2: not-set titles in `CR16_AC4_SizeLimitIs...` and `CR16_AC4_WidthUses...`.
- DF003_AC3: `ST01_Req6_TheTreatedStockLimits...` (`longest board (8')`).
- DF003_AC4: `DF003_AC4_MessagesWithTheSameFieldsAndStatusAreEqual`.

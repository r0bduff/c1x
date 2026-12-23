# CR-39: Cut notes in the configure response

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ CR-29, ST-08 configure response) |
| Agent | Back end |
| Size | XS |
| Release | 0.6.0 |
| Depends on | CR-29 (merged: `CutNotes.For`) |
| Design refs | Follow-up #411 (from #289); CR-29 Req 8 and AC12 (why the note wasn't sent then); EP-Builds-and-Guide CR-15 shows it, ST-08 prints it |

## Intent
To send each cut part's cut list note ("Miter both ends at 22 1/2°, parallel", "Taper one edge from 5 1/2" to 2"") in the configure response, so the build page's cut list and the PDF can tell the builder how to cut angled parts, because CR-29 writes the note in Core but nothing sends it, and the cold frame and workbench have angled parts.

## What changes
- `PartDto` gains an optional `cutNote` (string), from `CutNotes.For(part)`.

## Already built, kept as is
`CutNotes.For` and its wording (CR-29), the `angleText` on each clip and bevel, and the locked preview (EP-Paid-Plans ST-01), whose blurred cuts the note is worked out from, so an unbought plan's note carries only rounded numbers.

## Definition of done
This change is complete when every cut part with a bevel or clip carries `cutNote` in the configure response, parts without one carry none, and the OpenAPI document and generated client describe it.

## Requirements
1. **Field.** `cutNote` on a cut part when `CutNotes.For(part)` is not null; left out otherwise (as `letter` is), so a tote wall part with no angle sends nothing new.
2. **Preview.** No special case: a locked result's parts already have blurred cuts, so their notes use the rounded numbers.
3. **OpenAPI.** The document and the generated TypeScript client follow.
4. Not in this change: showing it (EP-Builds-and-Guide CR-15), new note wording.

## Acceptance criteria
1. **CR-39.AC1** Given PE-GC-59's mitered part and a test part with a taper, then each one's `cutNote` equals `CutNotes.For` for that part.
2. **CR-39.AC2** Given TW-GC-01, then every part without a bevel or clip has no `cutNote`, and the response is otherwise unchanged.
3. **CR-39.AC3** Given the committed OpenAPI document, then it describes `cutNote` and the generated client compiles.

## Questions
(none)

## Implementation notes
Built on `story/EP-Plan-Engine/CR-39`.

**What was built**
- `PartDto.cutNote` (`src/Plans.Api/Contracts/PartDto.cs`), filled from `CutNotes.For(part)` on cut parts and left out when null; a Power Wall tool drawn with clipped corners has none. A locked preview goes through the same code, so its note comes from the blurred cuts.
- The OpenAPI document, the TypeScript client and the recorded responses under `web/src/testing/fixtures/` were regenerated; the only addition is `cutNote`.
- `ToteWallCompatibilityTests` takes `cutNote` out before hashing, so the release baseline still proves the rest of every tote wall response is unchanged.

**AC → test**

| AC | Test |
|---|---|
| CR-39.AC1 | `CR39_AC1_AMiteredAndATaperedPartCarryTheirNotes` (PE-GC-59, and PE-GC-61's taper) |
| CR-39.AC2 | `CR39_AC2_OnlyTheToteWallsAngledPartsCarryANote`; `CR38_AC8_EveryToteWallGoldenResponseMatchesTheRelease` |
| CR-39.AC3 | `CR39_AC3_OpenApiDescribesTheCutNoteAsOptional`; the web build compiles the client |

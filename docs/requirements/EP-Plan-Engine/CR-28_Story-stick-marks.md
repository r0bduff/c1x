# CR-28: Story stick marks

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-05, ST-08) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | After 1.0 (Robert, 2026-12-15) |
| Size | S |
| Depends on | CR-22 (part letters) |
| Design refs | `docs/design/revised/StoryStick.dc.html`; release plan item 38 |


> **Moved after 1.0** with EP-Builds-and-Guide/ST-05 (Robert, 2026-12-15). Kept for then; not built in 0.6.0.
## Intent
To have a plan list the marks for its story stick (each a distance along one board with a letter and a short label), so the printable story stick sheet built in 0.5.0 shows the build's real marks, because a story stick lets a builder mark repeated positions without measuring each time, and only the plan knows where those positions are.

## What changes
- **ST-05**'s plan contract gains an optional `StoryStick` member; **ST-08**'s configure response gains `storyStick` when the plan has one.

## Definition of done
This change is complete when a tote wall configure response carries its story stick marks, the 0.5.0 story stick sheet shows them on UAT without a "Sample" tag, and the OpenAPI document and client describe the field.

## Verified when
1. The tote wall's story stick sheet on UAT shows the rail marks for the configured rows, and changing rows changes the marks.

## Requirements
1. **Shape.** `storyStick` is `{ title, length, lengthText, marks }`: `title` (what the stick is for, e.g. "Rail heights on the uprights"), `length` in inches (the board the stick is marked on), and `marks`, a list of `{ at, atText, letter?, label }` in order from the stick's end, with `at` in inches and `atText` written with the fraction display.
2. **Tote wall marks.** One mark per rail position on an upright, measured from the floor end, with the rail's letter (CR-22); the values match the positions the generator already uses.
3. **Golden case.** Add the next free tote wall golden case: TW-GC-01's marks.
4. **API.** OpenAPI and the generated client describe `storyStick`.
5. Not in this change: the sheet (EP-Builds-and-Guide ST-05), more than one stick per plan.

## Acceptance criteria
1. **CR-28.AC1** Given TW-GC-01, then `storyStick.marks` has one mark per rail position, each `at` equal to the generator's rail position.
2. **CR-28.AC2** Given a plan with no story stick, then `storyStick` is absent.
3. **CR-28.AC3** Given the committed OpenAPI document, then it describes `storyStick` and the generated client compiles.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

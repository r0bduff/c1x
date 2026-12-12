# ST-05: Checks

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-03 (the answer it reads); EP-Plan-Engine/CR-16 (the `checks` list) and EP-Tote-Wall/CR-07 (the tote wall's checks) |
| Design refs | Design canvas Plan board (Checks rows ✓ ! ×); EP-Plan-Engine/CR-16, EP-Tote-Wall/CR-07, CR-08; decisions PP-D5 |

## Intent
To list every check the engine reports for the current design, passed or not, in plain words beside the setting that causes it, so the user knows what is fine, what to think about and what to fix, because a design that can't be built or could tip over must not look fine.

## Definition of done
This story is complete when the Checks panel shows exactly the engine's checks for the current design, in its order, each marked passed, watch-out or failed, and a failed check also shows beside its input.

## Verified when
1. The default tote wall (TW-GC-01) shows five checks: four passed and "Top row needs a step stool" as a watch-out, in the engine's words.
2. Setting a 72 in max height (TW-GC-04) turns "Fits under your ceiling" to a red failed check, in Checks and beside the max height input, while the model still updates.
3. A plan whose answer has no checks shows no Checks panel.

## Requirements
1. **Source:** the answer's `checks` list (EP-Plan-Engine/CR-16), in the engine's order. Title and detail are shown as sent; nothing is written, reworded or added in the front end (PP-D5).
2. **Rows:** an icon and word for the status that doesn't rely on colour alone (passed ✓, watch-out !, failed ×), then the title, then the detail in mono. The panel is a labelled region; changed rows are announced politely (`aria-live="polite"`), failed ones first in the announcement.
3. **Failed and watch-out checks** that name an input also show their message under that input (in the error or advisory style), linked to it for screen readers. The message is the matching `validation` message the engine sends for the same code.
4. **No `figure` links in 0.4.0:** a check's figure name is ignored until the Drawings epic says what it points at.
5. **No checks:** when the list is empty the panel is absent.
6. **While updating or invalid:** Checks keeps the last answer's rows until the next answer. Only an `invalid` outcome dims the model (ST-03); a failed check never does (PP-D13).
7. **Placement:** below the settings on phones, between settings and shopping list in the right column on desktop (PP-D12).
8. Not in this story: links from a row to a figure, advice written by the page.

## Assumptions
- EP-Plan-Engine/CR-16 and EP-Tote-Wall/CR-07 are merged (the `checks` list and the tote wall's checks); EP-Tote-Wall/CR-08 adds the width check, which this page shows without change.
- Until they are merged the page is built against a fixture of the agreed shape.

## Acceptance criteria
1. **ST-05.AC1** Given the TW-GC-01 fixture, then Checks shows its five rows in order, four passed and the reach check as a watch-out, with the fixture's titles and details.
2. **ST-05.AC2** Given the TW-GC-04 fixture (outcome `ok`, parts present), then "Fits under your ceiling" shows as failed with the red ×, its message also sits beside Max height, and the model is not dimmed. Warn only: a failed check never blocks or dims.
3. **ST-05.AC3** Given an answer with an empty `checks` list and no validation messages, then no Checks panel shows.
4. **ST-05.AC4** Given a made-up answer with one passed, one watch-out and one failed check, then all three show in order with their non-colour icons, and the page code contains no rule codes, titles or message text.
5. **ST-05.AC5** Given a check with no input named, then it shows in Checks only.
 Given an answer with a validation message and no checks, then the message shows as a row.
6. **ST-05.AC6** Browser tests at phone and desktop: rows readable at 375 and 360 wide, no sideways scroll, no console errors. PR screenshots at both sizes.
7. **ST-05.AC7** Manual check in UAT: the default build's watch-out and the 72 in max height failure read clearly on Robert's phone.

## Questions
(none — build agents add questions here and stop)

## Implementation notes
(filled in by the build agent)

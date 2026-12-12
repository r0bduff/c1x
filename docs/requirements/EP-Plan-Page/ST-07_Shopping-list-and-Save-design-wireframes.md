# ST-07: Shopping list and Save design wireframes

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-01 |
| Design refs | Design canvas Plan board (Shopping list card, Save design button); decisions PP-D6; Robert's release plan (0.5 builds them) |

## Intent
To show where the shopping list and Save design will be, clearly marked as coming, so the user sees the page's final shape and what is still to come, because showing guessed prices or a save that doesn't really save would mislead them.

## Definition of done
This story is complete when the plan page has a Shopping list card and a Save design button in their final places, both marked "coming soon", that show no figures and save nothing.

## Verified when
1. A "Shopping list" card sits below Checks (phones) or in the right column (desktop) saying it is coming soon.
2. A "Save design" pill in the action row says it is coming soon when pressed.
3. Nothing on either shows a price, a quantity or a made-up board.

## Requirements
1. **Shopping list card:** the heading, a one-line description ("Your boards and screws, with an estimate from prices you type in"), a "Coming soon" tag, and a greyed outline of the final table (empty rows, no numbers). The outline is hidden from screen readers.
2. **Save design:** a pill in the action row. Pressing it opens a small note under it, "Saving designs is coming in the next release. For now, copy the link to keep your design." with a button that opens Share link (ST-06) once built. It stores nothing in the browser.
3. **No invented content:** no prices, quantities, board counts or estimates anywhere on the page.
4. **Phones:** the card is full width; the note appears under the button; targets at least 44 px.
5. **Static markup, no component logic:** the card is plain markup and the Save note a simple show/hide, because 0.5 replaces both.
6. Not in this story: the real list, estimate, prices, save, build records, the bottom bar with the estimate (0.5).

## Assumptions
- ST-01's frame has the action row and the places.

## Acceptance criteria
1. **ST-07.AC1** Given the page, then the Shopping list card shows its heading, description and "Coming soon", and the page text contains no `$`.
2. **ST-07.AC2** Given Save design is pressed, then the note shows, nothing is written to browser storage, and no request is made to the engine.
3. **ST-07.AC3** Given a screen reader, then the table outline is hidden and the card reads as heading, description, status.
4. **ST-07.AC4** Browser tests at phone and desktop: both elements in place and the note readable; no sideways scroll; no console errors. PR screenshots at both sizes.
5. **ST-07.AC5** Manual check in UAT: the card and note read clearly on Robert's phone.

## Questions
(none — build agents add questions here and stop)

## Implementation notes
(filled in by the build agent)

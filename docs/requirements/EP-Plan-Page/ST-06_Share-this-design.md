# ST-06: Share this design

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-04 (the address it copies) |
| Design refs | Design canvas "Share this design" panel; decisions PP-D7; EP-Model-Viewer ST-04 (the old Copy link) |

## Intent
To let the user copy the link to their exact design, so they can send it to a friend, a partner or themselves, because the design lives in the address and nobody should have to copy it by hand.

## Definition of done
This story is complete when "Share link" opens a panel with the design's full address and a Copy link button that puts it on the clipboard.

## Verified when
1. Pressing "Share link" opens a panel with the design's summary line and its full web address.
2. Pressing "Copy link" shows "Copied" and pasting gives that address.
3. On a phone the panel is a sheet from the bottom; Escape or tapping outside closes it.

## Requirements
1. **Button:** "Share link" in the page's action row (ST-01), a 44 px pill.
2. **Panel:** a dialog with a heading "Share this design", the sentence "Anyone with the link opens your exact design: <the summary pill's text>.", the full address in mono (`https://www.cutonce.build/tote-wall?…`, taken from the real site address, not typed), and a "Copy link" button.
3. **Copy:** puts the full address on the clipboard and shows "Copied" for about two seconds (`aria-live`). If copying isn't allowed, the address is selected so it can be copied by hand and the button says "Press and hold to copy" on touch devices.
4. **Phone share sheet:** where the browser can share (Web Share), a "More options…" button opens it with the address and a short title. Nothing else. Pinterest, Facebook, Instagram, X and email buttons are not built (PP-D7).
5. **Dialog behaviour:** use the native `<dialog>` opened with `showModal()`, which gives focus trapping, Escape and an inert background; no new dependency. Focus returns to the button; the close button and tapping outside also close it; page scroll is locked while open. Desktop: centred card, 480 px wide; phone: bottom sheet with rounded top corners.
6. Not in this story: link previews, social buttons (0.11), saved short ids.

## Assumptions
- ST-04 keeps the address in step with the design.

## Acceptance criteria
1. **ST-06.AC1** Given a design at the address `?bays=3`, then the panel shows the full address ending `?bays=3` and the current summary text.
2. **ST-06.AC2** Given Copy link is pressed, then the clipboard holds that address and "Copied" shows, then reverts.
3. **ST-06.AC3** Given clipboard access is refused, then the address is selected and no error shows.
4. **ST-06.AC4** Given Escape, the close button or a tap outside, then the panel closes and focus returns to "Share link"; tabbing never leaves the panel while it is open.
5. **ST-06.AC5** Given a browser without Web Share, then "More options…" is absent; given one with it, then it calls it with the address.
6. **ST-06.AC6** Browser tests at phone (sheet) and desktop (card): open, copy, close; no console errors. PR screenshots at both sizes.
7. **ST-06.AC7** Manual check in UAT: Robert copies the link on his phone, opens it on a computer and sees the same design.

## Questions
(none — build agents add questions here and stop)

## Implementation notes
(filled in by the build agent)

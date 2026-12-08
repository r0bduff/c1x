# ST-10: Tap a tote to slide it out and see its size

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-04, ST-07, EP-Tote-Wall ST-05 (tote names) |
| Design refs | [decisions.md](decisions.md) MV-D15; brand tokens |

## Intent
To let the user tap or click a tote so it slides out of the rack with a small pop-up naming the tote and its size, so they can check the rack fits the totes they own, because seeing the exact tote and its measurements is the quickest way to trust the plan.

## Definition of done
This story is complete when tapping or clicking any container part on `/tote-wall` slides it out with a pop-up showing its name and size, and tapping again puts it back, on phone and desktop.

## Verified when
1. Clicking a tote slides it smoothly out the front about two-thirds of its depth; a pop-up reads "Greenmade 27 gal tote" and `20 1/4" wide × 30" deep × 14 1/2" tall`.
2. Clicking it again, the close button, or anywhere else slides it back and closes the pop-up; clicking another tote swaps.
3. On a phone, a tap does it; a sideways drag still turns the model without opening anything.

## Requirements
1. **What's tappable** (MV-D15): parts with appearance `container`, on `/tote-wall` (`drag` mode) only. Hover on desktop shows a pointer cursor and a faint highlight. Nothing in the viewer names totes.
2. **Slide out:** the part moves +Z (out of the rack, toward the room) by two-thirds of its Z size over about 0.4 s, eased; back the same way. One part out at a time.
3. **Pop-up** (brand style, pill-rounded card): the part's `name`, then its size as "{X text} wide × {Z text} deep × {Y text} tall" using the part's `lengthText`/`widthText`/`thicknessText` matched to the world axes through its `orientation`; a close button. Placed next to the part on desktop; a bottom sheet over the lower canvas on phones.
4. **Close:** tap the part again, the close button, Escape, a tap outside, a view change, or a model update (ST-07) slides it back.
5. **Phones:** a tap is a touch that moves less than 10 px; more is a drag (turns the model, opens nothing). Close button is a 44 px target. Bottom sheet fits 360 px wide.
6. Keyboard: Escape closes; the pop-up's close button is focusable.
7. Reduced motion: no slide; the pop-up still opens.
8. Not in this story: the home hero (no taps there), non-container parts, adjusting the tote.

## Assumptions
- ST-04 and ST-07 are done; tote parts carry names (EP-Tote-Wall ST-05); `PartDto` has `lengthText`, `widthText`, `thicknessText` (EP-Plan-Engine ST-08).

## Acceptance criteria
1. **ST-10.AC1** Given the default fixture, when a tote is clicked, then it ends 20 in further out in +Z (two-thirds of 30, within 0.01 in) and the pop-up shows "Greenmade 27 gal tote" and `20 1/4" wide × 30" deep × 14 1/2" tall`, exactly as the API texts them (drawn fractions come in EP-Configurator ST-07, 0.4.0).
2. **ST-10.AC2** Given a tote out, when it, the close button, Escape or empty space is clicked, then it returns to its place and the pop-up closes; when another tote is clicked, the first returns and the second slides out.
3. **ST-10.AC3** Given a click on a non-container part, then nothing happens.
4. **ST-10.AC4** Given the phone project, a tap on a tote opens the bottom sheet within the 375 px width; a 30 px sideways drag starting on a tote turns the model and opens nothing.
5. **ST-10.AC5** Given reduced motion, the pop-up opens and the tote doesn't move.
6. **ST-10.AC6** No plan name or the word "tote" in viewer code (ST-02.AC5 still passes). Browser tests both projects, no console errors; PR screenshots at both sizes.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

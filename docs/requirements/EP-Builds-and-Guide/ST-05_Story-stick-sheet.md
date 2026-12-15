# ST-05: Story stick sheet

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | After 1.0 (Robert, 2026-12-15) |
| Size | M |
| Depends on | ST-01; EP-Site-Shell CR-13 (drafts); EP-Plan-Engine CR-28 for live marks |
| Design refs | `docs/design/revised/StoryStick.dc.html`; release plan item 38 |

> **Moved after 1.0** (Robert, 2026-12-15: "i dont really think the tote wall requires it anyway"). Written and kept for then; not built in 0.5.0.

## Intent
To build the printable full-size story stick page at `/:planId/build/story-stick`, strips on US Letter printed at 100% with a 1 in check box, trim and tape lines and the build's marks, so a builder can tape one strip to an upright and mark every rail in one go, because it saves measuring the same heights again and again, and the page is ready for the plan's marks when the engine sends them.

## Definition of done
This story is complete when the story stick page draws the board's strips at true size from a `storyStick` (EP-Plan-Engine CR-28's shape), prints on US Letter at 100% with the 1 in box measuring 1 in, and stays a UAT-only draft with sample marks until CR-28 lands.

## Verified when
1. On UAT, the tote wall's story stick page shows the sample marks with a "Sample" tag; printing it at 100% gives strips whose 1 in box measures 1 in with a tape measure.
2. After CR-28 lands, the marks match the configured rows and the tag is gone.

## Requirements
1. **When.** A draft page (SS-D18) until the configure response has `storyStick` (CR-28); then live for any plan that sends one, and ST-01's link to it shows. Plans with no story stick have no page (404). When the server leaves a section's field out (as the 0.7.0 lock will for a visitor who hasn't bought a paid plan), that section draws nothing in production instead of failing, so 0.7.0 changes only the server.
2. **Shape it reads.** `{ title, length, lengthText, marks: [{ at, atText, letter?, label }] }`, as CR-28 says; the sample is written in that shape.
3. **Screen view.** The board's header ("← Build guide", "Print at 100%"), "Story stick: {plan name}", the size stamp, the lead, the five numbered instructions exactly as the board has them, and "Marks on the upright, from its bottom end" with the marks listed in words.
4. **Print.** US Letter, portrait, `@page` margins set, true scale (1 CSS inch = 1 in at 100%). The stick's length is split into strips that fit the page height less a tape zone; each strip has its outer cut line, a TRIM line at the top, a TAPE zone at the bottom matching the next strip, the running inch numbers, each mark as a line across with its letter and label, BOTTOM END on the first strip, the strip number and stamp, and the 1 in check box with "This box should measure exactly 1 in. If not, print at 100%." Drawn as SVG in inches.
5. **No numbers made here.** Marks and the length come from the response; the page only lays out strips.
6. Not in this change: the marks (CR-28), A4 paper, the PDF (0.7.0).

## Acceptance criteria
1. **ST-05.AC1** Given production and no `storyStick`, then the page is a 404 and ST-01 draws no link to it.
2. **ST-05.AC2** Given a stick 84 in long, then the strips together cover 0 to 84 in with each mark on the strip and height it belongs to.
3. **ST-05.AC3** Given print media, then each strip prints on its own US Letter page with the 1 in box drawn 1 in square in the SVG's inch units.
4. **ST-05.AC4** Given a mark with a letter, then its line shows the letter and label.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

# ST-07: The PDF lists lumber and hardware apart for drawn plans

| Field | Value |
|---|---|
| Epic | EP-Drawn-Plans |
| Type | Story (changes EP-Builds-and-Guide ST-08's shopping list) |
| Agent | Back end |
| Size | XS |
| Release | 0.7.0 |
| Status | Built first, written after (#566); tracked on the board |
| Depends on | ST-03 |
| Design refs | EP-Builds-and-Guide ST-08 |

## Intent
To make the PDF's shopping list match the drawn plan page, Lumber and Hardware apart, so the printout reads the same as the screen.

## Definition of done
This story is complete when the tote wall's and the workbench's PDFs list lumber and hardware under their own headings, and every other plan's PDF is unchanged.

## Verified when
1. On UAT, the tote wall's PDF lists Lumber, then Hardware.
2. A purchased workbench's PDF does the same.
3. The cold frame's PDF prints as before.

## Requirements
1. For a plan version marked `picturesFrom`, the PDF's shopping list has a Lumber part and a Hardware part, in that order, as on the plan page.
2. Every other plan prints as before.

## Assumptions
- The PDF exists (EP-Builds-and-Guide ST-08).

## Acceptance criteria
1. **ST-07.AC1** Given the tote wall at version 2, then its PDF lists lumber and hardware apart.
2. **ST-07.AC2** Given the cold frame, then its PDF's shopping list is unchanged.

## Questions
(none)

## Implementation notes
Built in #566, before this story was written. Checks: `PdfTests`.

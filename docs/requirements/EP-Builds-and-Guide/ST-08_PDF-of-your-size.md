# ST-08: PDF of your size, built on the server

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | EP-Plan-Engine CR-20 (released check), CR-21, CR-22, CR-25, CR-27; EP-Cut-Optimizer ST-01, ST-02. EP-Paid-Plans ST-01 (the lock) comes after this story and wraps its endpoint (Req 1), so it is not a blocker here |
| Design refs | Release plan item 35 (the PDF ships in 1.0 as the print pack, Robert 2026-12-14); `docs/design/revised/Plan.dc.html` ("Get this sized plan as a PDF"); `Build.dc.html` (what a printed build page holds); foundational decision 10 (the PDF is its own endpoint) |

## Intent
To give every build a PDF made on the server from the same configure result, with its size, shopping list, cut list, cutting diagram and steps, so a builder can download one file for the garage or the hardware store, and the paid lock can guard one endpoint, because printing from the browser is a backup and the PDF is part of what a buyer pays for.

## What changes
- **New:** `POST /api/v1/plans/{id}/pdf`, taking the same body as configure and answering a PDF.
- **New:** a PDF builder in its own project, `Plans.Pdf` (Api → Pdf → Core), using QuestPDF. Core stays free of it (foundational decision 9).

## Already built, kept as is
The configure pipeline, the released check (CR-20), the units formatter (ST-02, PE-D23), part letters, the board and sheet layouts, the shopping list and the plan content. The PDF reads the configure result and computes nothing of its own.

## Definition of done
This change is complete when posting any valid tote wall build to the PDF endpoint returns a Letter-size PDF whose sizes, counts and steps match that build's configure response, an invalid build returns the same validation errors as configure, an unreleased plan returns 404, and the QuestPDF license check is recorded.

## Verified when
1. TW-GC-01's PDF opens and its cut list, board count and step count match the configure response.
2. A build with a blocking error answers 400 with the configure errors and no PDF.
3. The ADR records the QuestPDF license read before merge.

## Requirements
1. **Endpoint.** `POST /api/v1/plans/{id}/pdf` with configure's body. It runs the same pipeline, then builds the PDF. Answers: 200 `application/pdf` with `Content-Disposition: attachment; filename="cutonce-{plan id}.pdf"`; 400 with configure's error body when the build has a blocking error; 404 for anything CR-20 doesn't release (the same catalog check, so it can't be forgotten). For a paid plan, the lock in EP-Paid-Plans ST-01 decides first; this story adds no check of its own.
2. **Pages**, US Letter portrait, 0.5 in margins, in this order:
   1. **Cover:** plan name and version, the overall size (W × H × D in the Cut style), the inputs that differ from the defaults as plain lines, the page address that reopens this build (`https://www.cutonce.build/{plan id}?{query}`, the same address the plan page builds), the date it was made, and an order number when the request carries one from EP-Paid-Plans. Picture: ST-09.
   2. **Shopping list:** CR-25's lines with quantities and the estimate as the plan page shows it, plus hardware.
   3. **Cut list:** by letter: letter, part name, count, finished size in the Cut style, stock and any cut notes (angled ends, bevels, holes).
   4. **Cutting diagram:** each board and sheet from the layout, drawn to scale as rectangles with each piece's letter and length, kerf shown, one row per board.
   5. **Steps:** phase headings, then each step's number, title, caption, check, caution, "2 people" where it says so, a tick box, and "Anchor: tick only when it's into the studs" on anchoring steps. Step pictures: ST-09.
3. **Formatting.** Every size uses the shared formatter (nearest 1/16, PE-D23). Text is the site's body font if its license allows embedding, else an open font; the choice goes in the ADR. Black on white; orange only as the brand mark.
4. **Speed.** The default tote wall PDF is built in under 3 s on the CI runner.
5. **License.** Before merge, the agent reads QuestPDF's current license terms and records in `docs/adr/` which license applies at this revenue and when it must be re-checked (CLAUDE.md: re-check before monetizing).
6. **OpenAPI.** The endpoint is in the OpenAPI document; the generated client gets a method that returns a blob.
7. Not in this change: pictures (ST-09), emailing the PDF (EP-Paid-Plans ST-04), the buttons that download it (EP-Paid-Plans ST-03), the story stick (ST-05 prints its own sheet), A4 paper.

## Assumptions
- The PDF is made on each request and not cached; build records and caches are after 1.0.

## Acceptance criteria
1. **ST-08.AC1** Given TW-GC-01, when the PDF is requested, then it answers 200 `application/pdf`, and its text holds every cut list line and every step title of the configure response.
2. **ST-08.AC2** Given TW-GC-01, then the cutting diagram has as many boards as the board layout, with every piece's letter.
3. **ST-08.AC3** Given a build with a blocking error, then it answers 400 with configure's errors.
4. **ST-08.AC4** Given an unreleased plan in production, then it answers 404.
5. **ST-08.AC5** Given TW-GC-01, then the cover shows the overall size and the page address with the query the plan page would build.
6. **ST-08.AC6** Given a request carrying an order number, then the cover shows it; without one, it shows none.
7. **ST-08.AC7** Given the CI runner, then the default PDF builds in under 3 s.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

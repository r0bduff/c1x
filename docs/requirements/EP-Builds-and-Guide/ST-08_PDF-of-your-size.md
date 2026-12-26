# ST-08: PDF of your size, built on the server

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Story |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | EP-Plan-Engine CR-20 (released check), CR-21, CR-22, CR-25, CR-27, CR-29 and CR-39 (cut notes and their configure field), CR-30, CR-36; EP-Cut-Optimizer ST-01, ST-02; EP-Paid-Plans ST-01 (the lock, device keys and order numbers) and ST-09 (saved builds), all built in 0.6.0; [DF-010](../defects/DF-010_Two-builds-of-one-plan.md) (one build per plan) |
| Design refs | Release plan item 35 (the PDF ships in 1.0 as the print pack, Robert 2026-12-14); `docs/design/revised/Plan.dc.html` ("Get this sized plan as a PDF"); `Build.dc.html` (what a printed build page holds); foundational decision 10 (the PDF is its own endpoint); EP-Paid-Plans PA-D1 (one lock), PA-D4 (the PDF is withheld from the preview), PA-D17, PA-D18 (device keys, what a device may see), PA-D19 (the free PDF needs an email, Robert 2026-12-18) |

## Intent
To give every build a PDF made on the server from the same configure result, with its size, shopping list, cut list, cutting diagram and steps, so a builder can download one file for the garage or the hardware store, and the 0.6.0 lock guards one more endpoint the same way, because printing from the browser is a backup and the PDF is part of what a buyer pays for.

## What changes
- **New:** `POST /api/v1/plans/{id}/pdf`, taking the same body as configure and answering a PDF.
- **New:** a PDF builder in its own project, `Plans.Pdf` (Api → Pdf → Core), using QuestPDF, which ST-12 also calls to email the PDF. Core stays free of it (foundational decision 9).

## Already built, kept as is
The configure pipeline, the released check (CR-20), the lock (`engine.Configure(..., owned)` and `devices.OwnsAsync`, EP-Paid-Plans ST-01), saved builds and their may-see rule (EP-Paid-Plans ST-09), the units formatter (ST-02, PE-D23), part letters, cut notes (CR-29), the board and sheet layouts, the shopping list, the wall-hung notice (ST-10) and the plan content. The PDF reads the configure result and computes nothing of its own.

## Definition of done
This change is complete when a device that has saved a tote wall build, or owns a paid plan, gets a Letter-size PDF whose sizes, counts and steps match that build's configure response; any other device gets no PDF; an invalid build returns the same validation errors as configure; an unreleased plan returns 404; and the QuestPDF license check is recorded.

## Verified when
1. On UAT, after saving TW-GC-01 with an email, its PDF opens and its cut list, board count and step count match the configure response.
2. After the test purchase, the power tool wall's default PDF opens with its order number on the cover, its sheet layout and its anchoring steps; another browser that hasn't bought it gets no PDF.
3. A build with a blocking error answers 400 with the configure errors and no PDF.
4. The ADR records the QuestPDF license read before merge.

## Requirements
1. **Endpoint.** `POST /api/v1/plans/{id}/pdf` with configure's body and the device's `X-Device-Key`. It runs the same pipeline, then builds the PDF. Answers, in this order:
   1. 404 for anything CR-20 doesn't release (the same catalog check, so it can't be forgotten).
   2. **Paid plan:** the device must own it (`devices.OwnsAsync`, as configure asks); otherwise 404, as EP-Paid-Plans ST-09 answers for a paid plan the device doesn't own. Configure is called with `owned: true` only after that check, so a forgotten check still gets the locked preview, never a full PDF (PA-D1, PA-D4).
   3. **Free plan:** the device may see a saved build of this plan, at any size (EP-Paid-Plans ST-09 Req 3, PA-D18, PA-D19, PA-D30); otherwise 403 with code `PDF_NEEDS_EMAIL`, which the plan page answers by asking for an email (ST-13).
   4. 400 with configure's error body when the build has a blocking error.
   5. 200 `application/pdf` with `Content-Disposition: attachment; filename="cutonce-{plan id}.pdf"`.
   The same limits as configure's (`ConfigureRateLimit`) apply.
2. **Pages**, US Letter portrait, 0.5 in margins, in this order:
   1. **Cover:** plan name and version, the overall size (W × H × D in the Cut style), the inputs that differ from the defaults as plain lines, the page address that reopens this build (`https://www.cutonce.build/{plan id}?{query}`, the same address the plan page builds), the date it was made, and, for a paid plan, the order number of the device's purchase of it (EP-Paid-Plans ST-01's `purchases`; the newest one when there are several). A wall-hung plan's cover carries its generic notice (ST-10, PRODUCT-RULES 21), never a load rating. Picture: ST-09.
   2. **Shopping list:** CR-25's lines with quantities and the Home Depot estimate (the plan page's default store), plus hardware, with weatherstrip in whole feet and no price, never rounded to rolls (CR-37).
   3. **Cut list:** by letter: letter, part name, count, finished size in the Cut style, stock and the part's cut notes as CR-29 writes them (angles, bevels, tapers, clips), plus holes and slots.
   4. **Cutting diagram:** each board and sheet from the layouts (EP-Cut-Optimizer ST-01, ST-02), drawn to scale as rectangles with each piece's letter and size, kerf shown, ripped pieces split into their lettered strips, one row per board and one block per sheet, as the build page draws them (ST-11).
   5. **Steps:** phase headings, then each step's number, title, caption, check, caution, "2 people" where it says so, a tick box, and "Anchor: tick only when it's into the studs" on anchoring steps. Step pictures: ST-09.
3. **Formatting.** Every size uses the shared formatter (nearest 1/16, PE-D23). Text is the site's body font if its license allows embedding, else an open font; the choice goes in the ADR. Black on white; orange only as the brand mark.
4. **Speed.** The default tote wall PDF is built in under 3 s on the CI runner.
5. **License.** Before merge, the agent reads QuestPDF's current license terms and records in `docs/adr/` which license applies at this revenue and when it must be re-checked (CLAUDE.md: re-check before monetizing).
6. **OpenAPI.** The endpoint is in the OpenAPI document; the generated client gets a method that returns a blob.
7. Not in this change: pictures (ST-09), emailing the PDF (ST-12), the plan page's buttons (ST-13), the story stick (after 1.0), A4 paper.

## Assumptions
- The PDF is made on each request and not cached; caches are after 1.0.
- Making a PDF never changes the saved build, whatever size it is for (PA-D30).
- Requiring a saved build for the free PDF is the email gate of PA-D19: the email that saved the build is the one the PDF is tied to.

## Acceptance criteria
1. **ST-08.AC1** Given TW-GC-01 saved by this device, when the PDF is requested, then it answers 200 `application/pdf`, and its text holds every cut list line and every step title of the configure response.
2. **ST-08.AC2** Given TW-GC-01, then the cutting diagram has as many boards as the board layout, with every piece's letter.
3. **ST-08.AC3** Given a build with a blocking error, then it answers 400 with configure's errors.
4. **ST-08.AC4** Given an unreleased plan in production, then it answers 404.
5. **ST-08.AC5** Given TW-GC-01, then the cover shows the overall size and the page address with the query the plan page would build.
6. **ST-08.AC6** Given a device that owns the power tool wall, when its default PDF is requested, then the cover shows that purchase's order number and the wall-hung notice, the cut list shows its cut notes, and the cutting diagram holds its sheet layout; the tote wall's cover shows no order number.
7. **ST-08.AC7** Given the CI runner, then the default PDF of each released plan builds in under 3 s.
8. **ST-08.AC8** Given a paid plan and a device that doesn't own it (or no device key), then it answers 404 and no PDF; given the tote wall and a device with no saved build of it, then it answers 403 `PDF_NEEDS_EMAIL`.
9. **ST-08.AC9** Given a device that saved TW-GC-01, when it asks for a different size, then it answers 200 with that size's PDF, and the saved build keeps its size and progress.

## Questions
(none)

## Implementation notes

**What was built**
- `src/Plans.Pdf`: `PlanPdf.Build(configureResult, schema, orderNumber, date)` returns the bytes. It names no plan, checks no ownership, and refuses an invalid or locked result, so a preview can never become a PDF. ST-12 calls the same method.
- `POST /api/v1/plans/{id}/pdf` in `PlansController`, with the answers in requirement 1's order.
- The web client's `PlansApi.pdf(id, request)` returns a blob. An error body is a blob too, so ST-13 reads its text to find `PDF_NEEDS_EMAIL`.
- License and font: [ADR 0013](../../adr/0013-pdf-library-license-and-font.md).

**Choices made in the build**
- The 400 is a `ValidationProblemDetails` keyed by the validation code, as saving a build answers.
- A paid plan's order number comes from the device's purchases, the rows `OwnsAsync` asks about (newest first, refunded and failed left out).
- The PDF has its own limit, 10 a minute per network address: one PDF is about as much work for the server as 100 configures. (It first shared configure's 120 a minute; changed 2026-12-26 after the code review.)
- The links on the cover open the site that made the PDF (`SITE_URL`), so a UAT PDF opens UAT.
- Every board is drawn on its own, not collapsed to "× N". A board's offcut is in its heading; a sheet's offcut is grey without sizes.
- Holes and slots are counted by size; where they go is in the steps.
- The hardware is also listed with the exact counts the build uses, beside the packs to buy.
- "Date made" is the UTC date.

**Proof**

| Criteria | Tests |
|---|---|
| AC1, AC2, AC5, AC6, AC7 (pages) | `PdfTests` in `Plans.Api.Tests`, on the real plans, reading the PDF's text |
| AC4, AC8 (refusals without a database) | `PdfTests` |
| AC1, AC3, AC6, AC8, AC9 (saved builds and purchases) | `PdfDatabaseTests` in `Plans.Data.Tests` (needs Docker: runs in CI) |
| Requirement 6 | `PdfTests.ST08_Req6…`, the generated `schema.ts` |

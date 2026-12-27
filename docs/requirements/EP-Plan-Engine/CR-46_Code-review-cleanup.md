# CR-46: The code review's cleanup

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-04's repeating groups, EP-Site-Shell CR-13's samples, EP-Paid-Plans ST-01's rate limits) |
| Agent | Back end, Front end |
| Size | M |
| Release | 0.7.0 |
| Status | Built first, written after (#558); tracked on the board |
| Depends on | none |
| Design refs | PE-D39 (ends PE-D11), SS-D26 (ends the sample half of SS-D18 and PP-D15's samples); EP-Builds-and-Guide ST-08 and ST-13 (the PDF's limit and links, written into those stories) |

## Intent
To act on the code review: remove code nothing uses, give the PDF its own limits, count an IPv6 network as one visitor, and keep shared rules in one place, so the codebase is smaller and each rule has one home before ten more plans are added.

## What changes
- **Repeating-group inputs** leave the contract, normalizer, API and client (PE-D39). No planned plan needs them.
- **Sample content** goes: the draft wrapper, its samples, the paid plan sample page and `/draft-test` (SS-D26). A section with no data shows nothing, in UAT too. UAT still opens plans that aren't released and still shows Legal's unfinished Store links and Email. `/drawing-test` stays, UAT only.
- **The PDF** has its own rate limit, 10 a minute per address, and its links open the site that made it (`SITE_URL`). Both are written into EP-Builds-and-Guide ST-08 and ST-13.
- **Rate limits** count an IPv6 /64 network as one visitor. The spam check still gets the real address.
- **One home for each shared rule:** "this purchase still opens the plan", "this version or the latest" in the catalog, and the answer for a refused build.
- **The result checker** moves out of the shipped code into the tests.
- **Part names** on the page and in the PDF are each checked on the same golden cases, `EP-Builds-and-Guide/BG-GC-01` to `BG-GC-05` (status proposed), in place of a new API field.
- **Unused files go:** styles, usings, four logo files, `@angular/forms`, `prettier`, `HANDOFF-domain.md`. Kept on purpose: `Slope.FromPitch`, for the firewood rack's roof.

## Already built, kept as is
Every endpoint's answer apart from the removed repeating-group fields; the Legal page's wording (the review's item 8, left alone).

## Definition of done
This change is complete when the removed code is gone with every test passing, and the limits behave as above.

## Verified when
1. On UAT, a section with no data shows nothing, and `/draft-test` is a 404.
2. Eleven PDF downloads in a minute from one address get "Too many tries. Try again in a minute." on the eleventh.
3. Two addresses in one IPv6 /64 share one rate limit.

## Requirements
1. As listed under What changes.
2. Nothing a planned plan needs is removed.
3. Not in this change: the Legal page's wording.

## Assumptions
- The planned plans were checked first, so nothing they need is cut.

## Acceptance criteria
1. **CR-46.AC1** Given the OpenAPI document and the generated client, then neither has repeating-group inputs.
2. **CR-46.AC2** Given UAT, then no page draws sample content and `/draft-test` doesn't exist.
3. **CR-46.AC3** Given 11 PDF requests in a minute from one address, then the 11th gets 429, and configure's limit is unchanged.
4. **CR-46.AC4** Given two IPv6 addresses in one /64, then they share a limit; given the spam check, then it gets the real address.
5. **CR-46.AC5** Given a PDF made on UAT, then its links open UAT.
6. **CR-46.AC6** Given BG-GC-01 to BG-GC-05, then the page and the PDF give the same part names.

## Questions
(none)

## Implementation notes
Built in #558, before this change was written. Checks: `OpenApiTests` (AC1), the web unit and browser tests with the samples removed (AC2), `RateLimitTests` (AC3, AC4), `PdfTests` and `PdfDatabaseTests` (AC5), the page's and the PDF's part-name tests on `EP-Builds-and-Guide/golden-cases.json` (AC6). The cut-release skill also takes package updates now.

# ADR 0013: The PDF library, its license and the font

| Field | Value |
|---|---|
| Status | Accepted when the pull request that adds it merges |
| Requirements | [EP-Builds-and-Guide/ST-08](../requirements/EP-Builds-and-Guide/ST-08_PDF-of-your-size.md), requirements 3 and 5 |
| Built in | EP-Builds-and-Guide/ST-08 (`src/Plans.Pdf`) |
| Terms read | 2026-12-23, `LICENSE.md` inside the QuestPDF 2026.9.2 NuGet package |

## Context
The server builds the PDF of a build (ST-08), and ST-12 emails the same bytes. CLAUDE.md §2 names
QuestPDF and asks for its terms to be read again before C1X makes money. C1X now sells plans, so the
terms were read before it was added.

## Decision

**QuestPDF 2026.9.2, under the QuestPDF Community License, version 3.0 (effective 6 July 2026).**
It is a source-available commercial license, not an open-source one, and not MIT.

- **Why it applies.** It is free for an individual, commercial projects included, while that person's
  annual gross revenue **from all sources**, not only C1X, is at most USD 1,000,000. An organisation
  qualifies under the same figure. Publicly traded companies and public-sector bodies never qualify.
- **Self-certified.** Nobody checks it up front. Merging this is the owner saying it is true.
- **Developers.** Any number, and code an AI agent writes counts as the owner's.
- **What C1X may do.** Ship the library compiled inside its own application. It may not offer PDF
  making as a product of its own.
- **In the code.** `QuestPDF.Settings.License = LicenseType.Community`, set in `PlanPdf`.

**Check again:**
- before raising the version of the `QuestPDF` package (the license shipped with a release is the one
  that governs it);
- when the owner's annual gross revenue gets near USD 1,000,000;
- when a company takes C1X over, buys it or merges with it.

If C1X stops qualifying, there are 90 days to buy a paid license or stop using QuestPDF.

**Font: Barlow, the site's body font,** in Regular and SemiBold. It is under the SIL Open Font
License 1.1, which allows embedding it in a document and shipping it with software. The two files and
the license are in `src/Plans.Pdf/Assets`. Ligatures are off, so copied and searched text reads as
written.

## Consequences
- The only dependency with a revenue limit. Core stays free of it: only `Plans.Pdf` references it.
- Other choices (an HTML page printed by a headless browser, or a permissively licensed low-level
  PDF library) would cost a browser in the image or hand-written page layout. Not worth it while the
  license is free for C1X.

# EP-Drawn-Plans

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Built in 0.7.0 before its stories were written; the stories record what was built (In UAT) |
| Release | [0.7.0](../releases/REL-0.7.0.md) |
| Branch | none: stories use `release/0.7.0` (RP-D22) |
| Agents | Back end, Front end |
| Key | `DP` (decisions stay where they were logged: EP-Plan-Engine PE-D40 to PE-D43, EP-Site-Shell SS-D28) |
| Design | The redesign mockup's tote wall and file cabinet workbench plan and build pages (2026-12-26) |
| Builds on | The step model (EP-Plan-Engine CR-21, CR-40, CR-44), released plans never change (CR-42), saved builds keep their version (EP-Paid-Plans CR-13), the lock (EP-Paid-Plans ST-01), the PDF (EP-Builds-and-Guide ST-08), the ink look (EP-Ink-Look ST-01) |

## Why
The redesign mockup drew one size of one plan by hand. To work at every size the engine allows, each build step now says what its own picture shows, and the website only draws what it is told (PE-D40). A plan that does this gets the ink look's plan page and build page, chosen by the plans list, so a new plan moves over without a website change (SS-D28). The decision was to build the tote wall first, then the file cabinet workbench after a look in UAT, straight into 0.7.0 and without story files. This epic writes that machinery down as stories. The two plans' own versions are change requests in their plan epics.

## Goals
- Every step can describe its picture: where to look, what to fill the picture with, parts drawn away from where they end up, which way new parts come in from, orange measurements and pencil marks with their words, extra pieces for that step, parts to hide.
- One plan page and one build page that draw any such plan at any size, with no plan's name in their code.
- A build saved on an older version keeps the pages and steps it was made with.
- Paid plans keep their sizes behind the lock on the new pages too.

## Non-goals
- The cold frame and the power tool wall. They keep today's pages until their revisions are final (REL-0.7.0).
- Buying on the plan page for a plan whose button the page doesn't yet carry (a `shortcut:` comment in the tote wall's page marks it; ST-06 adds it for paid plans).

## Anti-goals
- A plan id, name or size in `web/` code for these pages.
- A step picture the engine didn't describe.

## Stories

| ID | Title | Agent | Size | Status |
|---|---|---|---|---|
| [ST-01](ST-01_Steps-describe-their-pictures.md) | Every step describes its own picture | Back end | L | Built (#563, #566), In UAT |
| [ST-02](ST-02_Drawn-build-page.md) | The drawn build page and its step player | Front end | L | Built (#564, #569), In UAT |
| [ST-03](ST-03_Drawn-plan-page.md) | The drawn plan page | Front end | L | Built (#565, #569), In UAT |
| [ST-04](ST-04_Fewest-sheets.md) | A plan can ask for the fewest sheets | Back end | M | Built (#566), In UAT |
| [ST-05](ST-05_Tools-as-finished-3D-models.md) | A tool can be a finished 3D model | Back end, Front end | S | Built (#566), In UAT |
| [ST-06](ST-06_Paid-plans-on-the-drawn-pages.md) | A paid plan on the drawn pages | Front end | M | Built (#566), In UAT |
| [ST-07](ST-07_PDF-lists-lumber-and-hardware-apart.md) | The PDF lists lumber and hardware apart for drawn plans | Back end | XS | Built (#566), In UAT |

Order: ST-01, then ST-02 and ST-03, then ST-04 to ST-07. The plans that use them: [EP-Tote-Wall CR-12](../EP-Tote-Wall/CR-12_Tote-wall-version-2.md) (after ST-01) and [EP-File-Cabinet-Workbench CR-05](../EP-File-Cabinet-Workbench/CR-05_Workbench-version-2.md) (after ST-04 to ST-06).

Golden cases: none of its own. The plans' version 2 tests configure every size and check every step's words and picture.

## Defects
- [DF-009](../defects/DF-009_Box-round-saw-and-vac-and-clipping-saw-shelf.md): the saw shelf's MDF showed through its laminate on the workbench's drawn plan page (back in 0.7.0-rc.34; fixed in #567).

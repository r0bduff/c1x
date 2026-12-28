# EP-Ink-Look

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Built in 0.7.0 before its stories were written; the stories record what was built (In UAT) |
| Release | [0.7.0](../releases/REL-0.7.0.md) |
| Branch | none: stories use `release/0.7.0` (RP-D22) |
| Agents | Front end |
| Key | `IL` (decisions stay where they were logged: EP-Site-Shell SS-D27, EP-Home-and-About HA-D19, HA-D20) |
| Design | The redesign mockup (2026-12-26); styles `web/src/styles/ink.css` under `.ink` on a page's `<main>`; brand tokens `web/src/styles/c1x-tokens.css` |
| Builds on | EP-Site-Shell (header, footer, Support, Legal), EP-Home-and-About (Home, Plans, About), EP-Paid-Plans (Get my plans back, My plans), EP-Site-Shell ST-17 (Show us your build) |

## Why
The redesign mockup gave the site's own pages a new look, the ink look: Stack Sans, drafting paper, ink drawings and thick rules in place of cards (SS-D27). The decision was to put it straight into 0.7.0 ("This goes straight to 0.7 release"), so it was built from the mockup in three pull requests before any story existed. This epic writes those three steps down as stories, so the board and the requirements match the code.

## Goals
- Home, Plans, About, Show us your build, Get my plans back, Support, and Legal and privacy in the ink look, at 375 × 812 (touch) and 1280 × 800.
- A new header and footer on every page.
- Home leads a visitor from an ad to a plan: one ink-drawn tote wall that changes size, comes apart, goes back together, then shows every plan on the site (HA-D20).

## Non-goals
- The plan and build pages. A plan whose steps describe their own pictures gets its own ink pages in [EP-Drawn-Plans](../EP-Drawn-Plans/epic.md); the others keep today's pages.
- Confirm your email, Save your build and the 404, which keep the older look until they are redrawn (SS-D27).
- Attaching an image on Support: the support endpoint takes text only.

## Anti-goals
- A plan name, price or count written into a page. Names and prices come from the plans list, sizes and parts from the engine.
- Hover-only controls or information (phones first).

## Stories

| ID | Title | Agent | Size | Status |
|---|---|---|---|---|
| [ST-01](ST-01_Header-footer-Support-Get-my-plans-back-Legal.md) | The ink look's frame: header, footer, Support, Get my plans back and Legal | Front end | M | Built (#560), In UAT |
| [ST-02](ST-02_Plans-and-Show-us-your-build.md) | Plans and Show us your build in the ink look | Front end | M | Built (#561), In UAT |
| [ST-03](ST-03_Home-and-About.md) | Home and About in the ink look | Front end | L | Built (#562), In UAT |

ST-02 and ST-03 rely on ST-01's styles and frame. No golden cases: the epic computes nothing.

## Open before 0.7.0 goes live
Show us your build (ST-02) says a 50% code works only for the email on file and covers the whole order, however many plans. The server does neither yet (REL-0.7.0, scope change of 2026-12-26). That work is not a story here.

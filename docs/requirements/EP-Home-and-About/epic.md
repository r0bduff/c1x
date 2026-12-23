# EP-Home-and-About

| Field | Value |
|---|---|
| Type | Platform epic (front end) |
| Status | Written 2026-12-12, approved for filing by Robert; stories ST-01–ST-06 in Backlog until he moves them to Ready |
| Release | [0.4.0](../releases/REL-0.4.0.md) |
| Branch | none: stories branch from and PR into `release/0.4.0` (RP-D22) |
| Agents | Front end |
| Key | `HA` |
| Design | **From 2026-12-14 the revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`) wins (HA-D15).** Before that: the finished design canvas "C1X site" (artifact `X4R6zGv2VLnn5R5VvpAGrG`, finalized 2026-12-11): boards `Home`, `HomePhone`, `Plans`, `PlansPhone`, `About`, `AboutPhone`. It is newer than `docs/design/` and wins where they differ (see HA-D7). [decisions.md](decisions.md); EP-Model-Viewer [MV-D10, MV-D12](../EP-Model-Viewer/decisions.md) |
| Builds on | EP-Model-Viewer (0.3.0): generated client, generic viewer, showcase cycling. The site shell and Drawings epics below. |

## Why
The first things a visitor sees are the home page, the list of plans and the About page. 0.3.0's home page still follows the first design: a plan switcher, a "what you take to the shop" strip and a "Built with C1X" strip nobody can fill yet. The finished design says what C1X is in one pass ("Plan it. Then build it."), shows a real model and real drawings, lists every plan as a card, and tells Robert's story. This epic puts that design on the site, with every number coming from the engine and every promise matching what the site can do that day.

## Goals
- **Home (`/`)**: the drafting-grid opener ("Build it to fit.", three steps, one button, the spinning model), the "Plan it. Then build it." explainer with two figures, the plan cards, and a short About teaser with the coffee card.
- **Plans (`/plans`)**: every plan the API lists as a card, filtered by area (HA-D16).
- **Plan cards**, one shared card: a 3D still, price pill, name, blurb and one link to the plan (CR-07). Every plan shown is live (HA-D12); there is no "in the shop" state.
- **About (`/about`)**: Robert's story and the support address (coffee card removed by CR-11).
- Everything works on a phone first (MV-D10): 375 × 812 with touch, then 1280 × 800.
- A new plan appearing in the catalog gets its card on Home and Plans with no front-end change.

## Non-goals
- Header, footer, the Plans menu, brand tokens, the www.cutonce.build switch, Legal, support and 404 pages: **EP-Site-Shell** (sibling epic).
- The plan page and its form, share link and Checks: the Plan page epic. The elevation figure itself: the Drawings part 1 epic.
- The "Show us your build" page: EP-Site-Shell ST-16 to ST-19 (0.7.0), which add the links on Home and About.
- Referral links (0.13; the tip jar is out of scope, HA-D17), SEO, analytics, link previews (0.11, 0.12).
- The real cutting diagram on Home (0.5, Cut layout): FIG_02 stays an example until then.
- Filtering or searching plans, categories on screen (there are three plans).

## Anti-goals
- A plan name, input key, price or tote-wall number written into the page code. Names, blurbs and statuses come from the plans list; numbers on a figure come from the engine.
- Any feature described as available that the site can't do yet.
- Fake reviews, fake builds or demo geometry (MV-D5).

## Boundaries with the sibling epics
| This epic | The sibling epic |
|---|---|
| Home, Plans and About page content, their titles and the plan cards | **EP-Site-Shell:** the header (including its transparent-over-the-opener look on Home and the Plans menu), the footer, tokens and fonts, Legal, support, 404 |
| The Home opener's model and its showcase cycling | Plan page epic: the page the cards link to. The cards use whatever address that epic gives plan pages (today `/tote-wall`), from one shared place |
| FIG_01 on Home (placed and captioned here) | Drawings part 1 epic: builds the elevation figure |
| Removing the "Built with C1X" strip and every Home/About link to `/share` | **EP-Site-Shell (its ST-09)** deletes the `/share` route and page (it becomes a 404 until 1.1). This epic only removes links |

Story IDs in those epics are not known yet; "Depends on" lines name the epic and are turned into story IDs when those epics are filed.

## Stories

| ID | Title | Agent | Size | Status |
|---|---|---|---|---|
| [ST-01](ST-01_Plan-cards.md) | Plan cards | Front end | M | Tracked on the board |
| [ST-02](ST-02_About-page.md) | About page and coffee card | Front end | S | Tracked on the board |
| [ST-03](ST-03_Plans-page.md) | Plans page | Front end | S | Tracked on the board |
| [ST-04](ST-04_Home-opener.md) | Home opener: "Build it to fit." with a wall you can resize | Front end | M | Tracked on the board |
| [ST-05](ST-05_Home-plan-it-build-it.md) | Home: "Plan it. Then build it." | Front end | M | Tracked on the board |
| [ST-06](ST-06_Home-plans-and-about.md) | Home: plan cards, About teaser, and the retired strips | Front end | S | Tracked on the board |
| [CR-07](CR-07_Plan-cards-to-the-revised-design.md) | Plan cards to the revised design (→ ST-01) | Front end | M | Tracked on the board |
| [CR-08](CR-08_No-tip-jar-until-the-link-exists.md) | No tip jar until the link exists (→ ST-02) | Front end | XS | Withdrawn (Robert, 2026-12-15: tip jar stays visible) |
| [CR-09](CR-09_Plan-cards-for-paid-plans.md) | Plan cards for paid plans: prices with cents and first-build badges (→ CR-07), for release 0.7.0 | Front end | S | Backlog |
| [CR-10](CR-10_About-story-in-Roberts-words.md) | About story in Robert's words (→ ST-02), for release 0.5.0 | Front end | XS | Backlog |
| [CR-11](CR-11_Remove-the-tip-jar.md) | Remove the tip jar (→ ST-02, ST-06, EP-Builds-and-Guide/ST-02, ST-03), for release 0.6.0 | Front end | S | Ready (Robert, 2026-12-22) |
| [CR-12](CR-12_New-project-discount.md) | "First build" becomes the New project discount (→ CR-09, EP-Plan-Engine CR-33), for release 0.7.0 | Front end | XS | Not filed yet |

Build order: EP-Plan-Engine/CR-17 → ST-01 → ST-03; ST-02 and ST-04 can run alongside; ST-05 once the elevation figure exists; ST-06 last. No golden cases: this epic has no calculations (figure numbers are checked against EP-Tote-Wall TW-GC-01).

## Open questions for Robert
Questions 1 to 3 were answered on Robert's behalf (his delegation, 2026-12-12) and recorded in decisions.md. Superseded 2026-12-14: no plans in the shop and no "Soon" tags (HA-D12, HA-D13). The card picture is decided: a 3D still (HA-D10).

About photo: decided (Robert, 2026-12-12): no photo yet, so the page ships with a labelled blank spot (HA-D11). Nothing is open for Robert in this epic.

## Release
Ships in 0.4.0 with EP-Site-Shell, the Plan page epic and Drawings part 1. This epic's files add themselves to REL-0.4.0's scope when they are filed; I have not edited the release record or `BUILD-ORDER.md`.

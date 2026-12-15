# EP-Builds-and-Guide

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Stories 1 to 5 written for 0.5.0 (2026-12-15, Robert's go-ahead: the wireframed site is built in 0.5.0, wired up later). Stories 6 to 8 are outlined. |
| Release | 0.5.0 (stories 1 to 5), 0.6.0 (stories 6 and 7), 0.7.0 (story 8, the PDF) |
| Branch | none: stories use their release branch (RP-D22) |
| Agents | Front end, Back end |
| Key | `BG` |
| Design | Revised site design (artifact 5rH5Xh56ivqDGAQ3xbSzvL): Build, StepPlayer, StoryStick pages; design system (garage mode, step player); platform design doc §5.8 |
| Builds on | Code already merged or written for 0.4.0 and 0.5.0 (next section). This epic adds pages and small engine extras on top of it; it replaces none of it. |

## Why
The build guide is the product: a person sizes a plan, then builds it from their phone in the garage, one step per screen, with a cut list and shopping summary drawn to their numbers. Printing is a backup, not the main path, though the server-built PDF still ships in 1.0 (Robert, 2026-12-14; story 8).

Robert, 2026-12-15: 0.5.0 includes the wireframed website, front end first, functionality wired in later. So the build page, steps, step player, progress, garage mode, print styles and the story stick sheet are 0.5.0, with any section whose data isn't sent yet drawn as a UAT-only sample (SS-D18). The exploded view is 0.6.0, the server PDF 0.7.0. Build records, short ids and any guide cache are after 1.0 (release plan item 85).

## What this epic builds on (don't rebuild)
Everything the guide shows already comes out of one call. The build page makes the **same configure call the plan page makes, from the same address**, and draws what comes back.

| Already there | Story that built or writes it | Used by the guide for |
|---|---|---|
| Configure response: parts, steps, summary, checks | EP-Plan-Engine ST-03, ST-05, ST-08, CR-16 | Everything on the page |
| The address holds the design (defaults left out, unknown keys dropped) | EP-Plan-Page/ST-04 | The build page's own address, the step player's progress key, the PDF request |
| Plan page at `/:planId`, 404 for anything not live | EP-Plan-Page/ST-01, EP-Plan-Engine/CR-20 | The build page answers 404 the same way |
| Share link panel | EP-Plan-Page/ST-06 | Share from the build page |
| Steps in phases with captions, checks, cautions, people, worked-on parts | EP-Plan-Engine/CR-21 (0.5) | Step text in the build page and the player |
| Part letters | EP-Plan-Engine/CR-22 (0.5) | Cut list and USES lines |
| Board layout and buy list in the configure response; sheets | EP-Cut-Optimizer/ST-01, ST-02 (0.5) | Cut list, cutting diagram, shopping summary |
| Step playback in the viewer ("Watch it build") | EP-Model-Viewer/CR-16 (0.5) | The step player's animation and highlighting |
| Generic parts viewer | EP-Model-Viewer/ST-02, ST-06, ST-07 | Every 3D view on the build page and in the player |
| Tip coffee card | EP-Home-and-About/ST-02 | The finish line's tip |

## Continuity rules for every story in this epic
1. **No second source of numbers.** The page draws only the configure response. No guide endpoint, no separate cut-list or step service, no plan-specific code in `web/` (foundational decision 1).
2. **The address is the build.** `/:planId/build?<the plan page's query>` opens the guide for that exact design. Nothing is saved on the server in 1.0.
3. **Extend, don't fork.** The step player drives the viewer's existing step playback (CR-16); the build page reuses the plan page's address reading and plans service.
4. **Locks come later, in one place.** Anything a paid plan must keep from an unpaid visitor (cut sizes, step text past the sample, story stick, PDF) is withheld by the server in 0.7 (release plan item 40), in the same catalog check CR-20 added. Stories before 0.7 add no lock of their own; they only make each section able to show a locked state.

## Stories
| # | Story | Agent | Size | Release | Extends | Release plan item |
|---|---|---|---|---|---|---|
| ST-01 | [Build page: overview, cut list and cutting diagram](ST-01_Build-page-overview-cut-list-and-cutting-diagram.md) | Front end | M | 0.5.0 | PP ST-01, ST-04; Cut-Optimizer ST-01, ST-02; replaces Home's FIG_02 | 15, 23, 26 |
| ST-02 | [Build page: steps, finish line and printing](ST-02_Build-page-steps-and-finish-line.md) | Front end | M | 0.5.0 | ST-01, PE CR-21, CR-22, MV CR-16, coffee card | 26, 36, 37, 78 |
| ST-03 | [Step player](ST-03_Step-player.md) | Front end | M | 0.5.0 | MV CR-16 playback | 25 |
| ST-04 | [Step progress and garage mode](ST-04_Step-progress-and-garage-mode.md) | Front end | S | 0.5.0 | ST-02, ST-03, SS CR-13 | 25, 34 |
| ST-05 | [Story stick sheet](ST-05_Story-stick-sheet.md) | Front end | M | 0.5.0 (marks live with PE CR-28 in 0.6.0) | ST-01 | 38 |
| ST-06 | Engine: a camera view per phase and exploded-view offsets per part (outline) | Back end | S | 0.6.0 | EP-Plan-Engine CR (→ CR-21) | 12, 27 |
| ST-07 | Exploded view in the viewer and on the plan page (outline) | Front end | M | 0.6.0 | EP-Model-Viewer CR (→ ST-02, CR-16); fills PP CR-10's exploded still | 27 |
| ST-08 | PDF of your size, built on the server (outline; split in two when written) | Back end | L | 0.7.0 | Configure pipeline; wires PP CR-13's PDF box | 35 |

Notes:
- **When the guide is live.** ST-01 Req 1: the build page, its links from the plan page and the step player are live for a plan once its configure response has step captions (PE CR-21) and a board layout (Cut-Optimizer ST-01). Before then they are UAT-only drafts. This replaces PP-D14's "no Plan → Build row until the guide exists" (PP-D15).
- **Progress key.** `c1x-steps:<plan id>@<version>?<the address query>` (ST-04). Not a build id: there are no build records in 1.0.
- **The story stick.** ST-05 draws whatever `storyStick` the engine sends; EP-Plan-Engine CR-28 (0.6.0) adds the tote wall's marks, so no tote-wall code lives in `web/`.
- **ST-08, the PDF.** `POST /api/v1/plans/{id}/pdf` with the same inputs as configure; QuestPDF's license gets checked before the first sale. It answers 404 for anything CR-20 doesn't release, so the 0.7 lock can sit in front of it without a rewrite. The email half waits on the email sender (open with Robert).
- **Merged in, not separate:** the tip card, the photo email link and the print stylesheet ride in ST-02.

## 0.6.0 work that belongs to other epics
These are on the release plan for 0.6.0 but aren't build-guide work. They need homes in their own epics when Robert approves them:
- Bevel cut along a board (item 28), wall inputs (item 32), moving parts data (item 31): EP-Plan-Engine change requests.
- Hardware look and round shapes for reference parts (item 30), moving parts in the viewer (item 31): EP-Model-Viewer change requests.
- Power tool and battery wall generator (item 29) and fold-down bench generator (item 33): one plan epic each, like EP-Tote-Wall. Both are wall-hung, so each needs its load limit and an anchoring step that can't be skipped (Robert, 2026-12-15).

## Withdrawn from the 2026-12-06 outline
| Was | Now | Why |
|---|---|---|
| `POST /api/v1/builds` with short ids, `GET /builds/{id}` | Not in 1.0 | Release plan item 85 moves build records after 1.0, with accounts. The address already holds the design (PP ST-04), so a link is the saved build. |
| `GET /builds/{id}/guide` and a guide cache | Dropped | It would rebuild what the configure response already holds once 0.5 lands (steps, letters, board layout). Two sources of the same numbers is what decision 1 rules out. |
| Plain v1 cut list and simple stock count in this epic | Done in 0.5 | EP-Cut-Optimizer/ST-01 and ST-02 put the layout and buy list in the configure response. |
| "Generate plans for my model" button | "Start building" link | No record to generate; the link carries the address. |
| Progress keyed by build id | Keyed by plan, version and address | Same reason; matches the revised design. |
| Step text: agent drafts, Robert edits (workflow to design) | Settled | CR-21: step text lives in each plan's generator; Robert edits it in the plan's change request. |

Still true from the old outline: phone first, big tap targets, screen kept awake, works on spotty Wi-Fi once loaded, and the snapshot rule below once build records arrive after 1.0.

## Kept for after 1.0 (build records)
- **Regenerate from the snapshot, not the catalog.** A saved build may use a tote that was later retired. Rebuilding a saved build must use the reference snapshot stored on it, or "regenerates identically forever" breaks.

## Questions for Robert
1. Build records after 1.0, with the address as the saved build until then? This follows the release plan's default (decision 7). Proposed: yes.
2. Story stick: write the engine change for plan-declared marks in 0.6, or move the story stick after 1.0? Proposed: keep it in 0.6, last in the list.

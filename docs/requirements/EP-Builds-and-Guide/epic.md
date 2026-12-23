# EP-Builds-and-Guide

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Stories 1 to 5 written for 0.5.0 (2026-12-15, Robert's go-ahead: the wireframed site is built in 0.5.0, wired up later). Stories 6 to 10 written 2026-12-15 for 0.6.0 and 0.7.0; 8 and 9 brought up to date and 12 and 13 written 2026-12-22 for 0.7.0, after the money work moved to 0.6.0. |
| Release | 0.5.0 (stories 1 to 5), 0.6.0 (stories 6, 7 and 10), 0.7.0 (stories 8, 9, 12 and 13, the PDF) |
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
| Board layout and buy list in the configure response; sheets | EP-Cut-Optimizer/ST-01 (0.5), ST-02 (0.6) | Cut list, cutting diagram, shopping summary |
| Step playback in the viewer ("Watch it build") | EP-Model-Viewer/CR-16 (0.5) | The step player's animation and highlighting |
| Generic parts viewer | EP-Model-Viewer/ST-02, ST-06, ST-07 | Every 3D view on the build page and in the player |
| Tip coffee card | EP-Home-and-About/ST-02 | The finish line's tip |

## Continuity rules for every story in this epic
1. **No second source of numbers.** The page draws only the configure response. No guide endpoint, no separate cut-list or step service, no plan-specific code in `web/` (foundational decision 1).
2. **The address is the build.** `/:planId/build?<the plan page's query>` opens the guide for that exact design. Nothing is saved on the server in 1.0.
3. **Extend, don't fork.** The step player drives the viewer's existing step playback (CR-16); the build page reuses the plan page's address reading and plans service.
4. **Locks live in one place.** Anything a paid plan must keep from an unpaid visitor (cut sizes, step text past the sample, story stick, PDF) is withheld by the server (EP-Paid-Plans ST-01, 0.6.0; release plan item 40), in the same catalog check CR-20 added. The PDF endpoint asks the same ownership question configure asks; no story adds a lock of its own, and earlier stories only make each section able to show a locked state.

## Stories
| # | Story | Agent | Size | Release | Extends | Release plan item |
|---|---|---|---|---|---|---|
| ST-01 | [Build page: overview, cut list and cutting diagram](ST-01_Build-page-overview-cut-list-and-cutting-diagram.md) | Front end | M | 0.5.0 (the diagram is a sample until ST-11) | PP ST-01, ST-04; Cut-Optimizer ST-01 | 15, 26 |
| ST-02 | [Build page: steps, finish line and printing](ST-02_Build-page-steps-and-finish-line.md) | Front end | M | 0.5.0 | ST-01, PE CR-21, CR-22, MV CR-16, coffee card | 26, 36, 37, 78 |
| ST-03 | [Step player](ST-03_Step-player.md) | Front end | M | 0.5.0 | MV CR-16 playback | 25 |
| ST-04 | [Step progress and garage mode](ST-04_Step-progress-and-garage-mode.md) | Front end | S | 0.5.0 | ST-02, ST-03, SS CR-13 | 25, 34 |
| ST-05 | [Story stick sheet](ST-05_Story-stick-sheet.md) | Front end | M | After 1.0 (Robert, 2026-12-15) | ST-01 | 38 |
| ST-06 | [Step views and exploded offsets](ST-06_Step-views-and-exploded-offsets.md) | Back end | S | 0.6.0 | EP-Plan-Engine ST-03, CR-21 | 12, 27 |
| ST-07 | [Exploded view and step camera views](ST-07_Exploded-view-and-step-camera.md) | Front end | M | 0.6.0 | EP-Model-Viewer ST-02, CR-16; ST-02, ST-03; fills PP CR-10's exploded still | 27 |
| ST-08 | [PDF of your size, built on the server](ST-08_PDF-of-your-size.md) | Back end | M | 0.7.0 | Configure pipeline, CR-20; EP-Paid-Plans ST-01, ST-09 (0.6.0) | 35, 43 |
| ST-09 | [Pictures in the PDF](ST-09_PDF-pictures.md) | Back end | M | 0.7.0 | ST-08, ST-06; EP-Plan-Engine CR-40 | 35 |
| ST-10 | [Wall-hung plans in the guide: anchoring steps and the notice](ST-10_Wall-hung-plans-in-the-guide.md) | Front end | S | 0.6.0 | ST-02, ST-03, ST-04; EP-Plan-Engine CR-32 | 32 |
| ST-11 | [Cutting diagram](ST-11_Cutting-diagram.md) | Front end | S | 0.6.0 | ST-01; Cut-Optimizer ST-01, ST-02; replaces Home's FIG_02 | 23, 53 |
| ST-12 | [Email the PDF](ST-12_Email-the-PDF.md) | Back end | S | 0.7.0 | ST-08, ST-09; EP-Paid-Plans ST-04, ST-07, ST-09 | 35 |
| ST-13 | [The plan page's PDF box goes live](ST-13_PDF-box-on-the-plan-page.md) | Front end | S | 0.7.0 | ST-08, ST-12; EP-Plan-Page CR-13 | 35 |
| CR-14 | [The cutting diagram draws sheets cut across first](CR-14_Draw-crosscut-first-sheets.md) (→ ST-11) | Front end | S | 0.6.0 | EP-Cut-Optimizer CR-03 | |
| CR-15 | [Cut notes in the cut list](CR-15_Cut-notes-in-the-cut-list.md) (→ ST-01) | Front end | XS | 0.6.0 | EP-Plan-Engine CR-39 | |
| [CR-16](CR-16_Draw-a-step-layout.md) | The step player draws a step's own parts, for release 0.6.0; from follow-up #485 | Front end | S |

Notes:
- **When the guide is live.** ST-01 Req 1: the build page, its links from the plan page and the step player are live for a plan once its configure response has step captions (PE CR-21) and a board layout (Cut-Optimizer ST-01). Before then they are UAT-only drafts. This replaces PP-D14's "no Plan → Build row until the guide exists" (PP-D15).
- **Progress key.** `c1x-steps:<plan id>@<version>?<the address query>` (ST-04). Not a build id: there are no build records in 1.0.
- **The story stick** (ST-05 and EP-Plan-Engine CR-28) moved after 1.0 (Robert, 2026-12-15: "i dont really think the tote wall requires it anyway"). ST-01's link to it stays undrawn until then.
- **The cutting diagram** moved to 0.6.0 (Robert, 2026-12-15): ST-01 draws a UAT-only sample in its place in 0.5.0 and ST-11 draws the real one, on the build page and Home.
- **ST-08, ST-09, ST-12 and ST-13, the PDF (0.7.0).** `POST /api/v1/plans/{id}/pdf` with the same inputs as configure; QuestPDF's license is checked before merge. It answers 404 for anything CR-20 doesn't release, asks EP-Paid-Plans ST-01's ownership question for a paid plan, and for the free plan needs a saved build of it, at any size (PA-D30), which is its email gate (PA-D19). ST-12 emails it from `donotreply@cutonce.build`; ST-13 turns the plan page's PDF box on. The PDF stays on the plan page only (board `EmailGate`).
- **Merged in, not separate:** the tip card, the photo email link and the print stylesheet ride in ST-02.

## 0.6.0 and 0.7.0 work in other epics (written 2026-12-15)
- Angled cuts, hardware and round parts, moving parts, wall inputs with the anchoring step and the wall-hung notice: EP-Plan-Engine CR-29 to CR-32. Prices with cents and the buy panel's facts: CR-33 (moved to 0.6.0 with the money work).
- Moving parts, bevels, round parts, hardware and context parts in the viewer: EP-Model-Viewer CR-17 and CR-18.
- Plans: EP-Power-Wall, EP-File-Cabinet-Workbench and EP-Cold-Frame (on sale in 0.6.0, PA-D12); EP-Fold-Down-Bench (0.8.0). Wall-hung plans carry anchoring steps and one generic notice, never a load rating (Robert, 2026-12-15).
- Money: EP-Paid-Plans (moved to 0.6.0, PA-D12) wires the buy panel and Get my plans back that 0.5.0 drew; the Corrections page is dropped (PA-D24). The PDF box is wired here, by ST-13 (0.7.0).

## Withdrawn from the 2026-12-06 outline
| Was | Now | Why |
|---|---|---|
| `POST /api/v1/builds` with short ids, `GET /builds/{id}` | Not in 1.0 | Release plan item 85 moves build records after 1.0, with accounts. The address already holds the design (PP ST-04), so a link is the saved build. |
| `GET /builds/{id}/guide` and a guide cache | Dropped | It would rebuild what the configure response already holds once 0.5 lands (steps, letters, board layout). Two sources of the same numbers is what decision 1 rules out. |
| Plain v1 cut list and simple stock count in this epic | Done in 0.5 and 0.6 | EP-Cut-Optimizer/ST-01 (0.5) and ST-02 (0.6) put the layout and buy list in the configure response. |
| "Generate plans for my model" button | "Start building" link | No record to generate; the link carries the address. |
| Progress keyed by build id | Keyed by plan, version and address | Same reason; matches the revised design. |
| Step text: agent drafts, Robert edits (workflow to design) | Settled | CR-21: step text lives in each plan's generator; Robert edits it in the plan's change request. |

Still true from the old outline: phone first, big tap targets, screen kept awake, works on spotty Wi-Fi once loaded, and the snapshot rule below once build records arrive after 1.0.

## Kept for after 1.0 (build records)
- **Regenerate from the snapshot, not the catalog.** A saved build may use a tote that was later retired. Rebuilding a saved build must use the reference snapshot stored on it, or "regenerates identically forever" breaks.

## Questions for Robert
1. Build records after 1.0, with the address as the saved build until then? This follows the release plan's default (decision 7). Proposed: yes.
2. Story stick: write the engine change for plan-declared marks in 0.6, or move the story stick after 1.0? Proposed: keep it in 0.6, last in the list.

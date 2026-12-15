# REL-0.4.0

| Field | Value |
|---|---|
| Version | 0.4.0 |
| Status | Planned |
| Branch | `release/0.4.0` |
| Previous release | 0.3.0 (rollback target: image `ghcr.io/r0bduff/c1x-app:0.3.0`) |
| Released | – |

## Scope
Plan page and site structure (Robert's release plan, 2026-12-12). Epics, each in its own folder:
- [EP-Site-Shell](../EP-Site-Shell/epic.md): header, Plans menu, footer, shared page look, Legal, Support and 404 pages, the move to www.cutonce.build, and the CI chore (duplicate Docker check, browser-test time limit).
- [EP-Plan-Page](../EP-Plan-Page/epic.md): the plan page: settings built from the plan's inputs, live model, address that holds the design, share link and limit box. ST-05 Checks was dropped (Robert, 2026-12-14, no Checks section), and CR-09 took out the Plan → Build steps and the shopping list and Save design wireframes (no "coming soon"). Replaces EP-Configurator's outline (PP-D1); its fractions story (ST-07) stays in [EP-Configurator](../EP-Configurator/epic.md). Builds on EP-Model-Viewer (0.3.0).
- [EP-Home-and-About](../EP-Home-and-About/epic.md): "Plan it / Build it", plan cards from PlanStatus, About (see its folder).
- [EP-Drawings](../EP-Drawings/epic.md) (Drawings part 1): views a plan declares, flat drawing from parts, the elevation figure.
- Engine changes these need, as change requests in [EP-Plan-Engine](../EP-Plan-Engine/epic.md) (CR-15 to CR-19, CR-24) and [EP-Tote-Wall](../EP-Tote-Wall/epic.md) (ST-06, CR-07, CR-08).
- ~~Home page showcase~~: moved to [0.3.0](REL-0.3.0.md) (Robert, 2026-12-08).
- 2026-12-14: Home, Plans and About rewritten to the revised site design, with change requests for work already built: EP-Home-and-About/CR-07 (plan cards), EP-Plan-Engine/CR-24 (only live plans listed), EP-Plan-Page/CR-09 (nothing says "coming soon"), EP-Site-Shell/CR-11 (Plans is a plain link). Filed on Robert's word ("File both", 2026-12-14).
- 2026-12-15 continuity review: every story above is built. Proposed fixes before 0.4.0 ships (filed only on Robert's yes): [EP-Site-Shell/CR-12](../EP-Site-Shell/CR-12_Privacy-names-the-traffic-stats.md) (the Privacy section must name the traffic stats; blocks the release), [DF-003](../defects/DF-003_Limit-and-board-check-messages-read-wrong.md) [DF-004](../defects/DF-004_Drawing-labels-show-plain-fractions.md) and [EP-Home-and-About/CR-08](../EP-Home-and-About/CR-08_No-tip-jar-until-the-link-exists.md) (no tip jar until the link exists). The release map for 0.5 to 1.0 is in [MAP-to-1.0](MAP-to-1.0.md).
- Scope may change by agreement before the branch goes to `In UAT`; record changes here.

## UAT builds
| Build | Commit | Deployed | Tested by | Result | Notes |
|---|---|---|---|---|---|
| 0.4.0-rc.1 | c8bf9c5 | 2026-12-12 | – | – | Version set only; no app changes yet. |

## Notes
- Before release: set the Legal page's effective date (one place, `web/src/app/pages/legal/legal.ts`) to the day 0.4.0 goes live (EP-Site-Shell/ST-06 requirement 2). It reads December 12, 2026 as a placeholder.
- 2026-12-12: PR #180 merged release/0.4.0 into `main` by mistake while it held only requirement docs and the version number. The publish gate refused it (no CHANGELOG 0.4.0 section), so nothing deployed and no v0.4.0 tag exists. Left in place; release/0.4.0 stays the open release.

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|

## Sign-off
–

## Release notes
(written before approval)

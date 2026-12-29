# REL-0.7.1

| Field | Value |
|---|---|
| Version | 0.7.1 |
| Status | Released |
| Branch | `release/0.7.1` |
| Previous release | 0.7.0 (rollback target: image `ghcr.io/r0bduff/c1x-app:0.7.0`) |
| Released | 2026-12-28, 494372e |

## Scope
Robert, 2026-12-27: the next release, for bug fixes as they are found, plus the revised cold frame. Shipped 2026-12-28 with what was ready:
- DF-013 and DF-014.
- About's drawing of the first tote wall, and the email headings' fallback font.
- Fuller release notes for 0.7.0 and 0.6.0, and a rewritten README.

Moved to 0.7.2 (not ready): the revised cold frame plan page and build steps, and the write-up of the changes built straight into 0.7.0 (PR 571, waiting for Robert's approval). When PR 571 merges, EP-Ink-Look/ST-03 (incl. AC5) must also say that the finished tote wall stands beside About's words, under the heading on a phone (HA-D21, PR 603).

## UAT builds
| Build | Commit | Deployed | Tested by | Result | Notes |
|---|---|---|---|---|---|
| 0.7.1-rc.7 | 9385b9c | 2026-12-28 | Robert; thread check of health, About and Support | Approved | No database migrations in this release |

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|
| DF-013 | Major | 0.7.0 (live) | Fixed in 0.7.1-rc.6 |
| DF-014 | Major | 0.7.0 (live) | Fixed in 0.7.1-rc.7 |

## Sign-off
Robert approves build `0.7.1-rc.7` on 2026-12-28 ("okay push 0.7.1 to prod").

## Release notes
- **Watch it build plays the whole build before you buy.** On a paid plan's page, every step that adds a part now plays from an empty floor, so you can see how it goes together. Measurements, cuts and written instructions still come with the plan.
- **"Report a problem" works on any computer.** It opens the Support form in a new tab with the plan, step and page address already written, instead of an email link that did nothing without a mail app.
- **About shows the real first tote wall.** The drawing is now the one in Robert's basement, with its walls and joists.

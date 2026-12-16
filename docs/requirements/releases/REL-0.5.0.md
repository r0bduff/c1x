# REL-0.5.0

| Field | Value |
|---|---|
| Version | 0.5.0 |
| Status | Approved |
| Branch | `release/0.5.0` |
| Previous release | 0.4.0 (rollback target: image `ghcr.io/r0bduff/c1x-app:0.4.0`) |
| Released | – |

## Scope
The wireframed website as working pages, and the back-end data that fills them (Robert, 2026-12-15; order and dependencies in [BUILD-ORDER](../BUILD-ORDER.md) rows 15a to 17, release map in [MAP-to-1.0](MAP-to-1.0.md)).
- [EP-Site-Shell](../EP-Site-Shell/epic.md): CR-13 (groundwork, built first), CR-14.
- [EP-Plan-Page](../EP-Plan-Page/epic.md): CR-10 to CR-14.
- [EP-Builds-and-Guide](../EP-Builds-and-Guide/epic.md): ST-01 to ST-04.
- [EP-Plan-Engine](../EP-Plan-Engine/epic.md): CR-20 to CR-23, CR-25, CR-26, CR-34.
- [EP-Tote-Wall](../EP-Tote-Wall/epic.md): CR-09, CR-10, CR-11.
- [EP-Model-Viewer](../EP-Model-Viewer/epic.md): CR-16.
- [EP-Cut-Optimizer](../EP-Cut-Optimizer/epic.md): ST-01.
- [EP-Home-and-About](../EP-Home-and-About/epic.md): CR-10.

Scope may change by agreement before the branch goes to `In UAT`; record changes here.

## Homelab steps
The homelab agent owns the live compose files, so these are theirs to do:
- Set `Plans__ShowUnreleased=true` on the UAT stack (EP-Plan-Engine/CR-20), so unreleased plans can be tested there. Do not set it on the live stack.

## UAT builds
| Build | Commit | Deployed | Tested by | Result | Notes |
|---|---|---|---|---|---|
| 0.5.0-rc.26 | 8535d19 | 2026-12-16 | Claude (whole-release review) | Pass, two fixes made | Every page at phone and desktop size, also viewed as production: no samples show and unfinished pages answer 404. Found DF-007. |
| 0.5.0-rc.29 | this commit | 2026-12-16 | Claude (smoke check, before the release PR merges) | – | The build that ships. |

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|
| [DF-006](../defects/DF-006_Typed-lumber-price-follows-other-board-lengths.md) | Major | review of EP-Plan-Page/CR-12 | Fixed in rc.25 |
| [DF-007](../defects/DF-007_Next-covers-a-caution-on-phones.md) | Major | rc.26 (whole-release review) | Fixed in rc.28 |

## Sign-off
Robert approved shipping 0.5.0 on 2026-12-16, ahead of the final build: "once all cards are reviewed if we have enough usage left in fine with you continuing with the 0.5 deployment". Build `0.5.0-rc.29` ships on that approval; Claude checked it, Robert did not test that build himself.

## Release notes
- **A full build guide for the tote wall.** Press Start building for your cut list, with a letter for every part, and 15 steps drawn at your size, with checks and cautions where they matter.
- **A step player for the shop.** One step per screen with the 3D model building as you go. It keeps the screen awake, remembers where you stopped, and has a dark Garage mode.
- **A shopping list with prices.** Every board, screw and tote, with links to Home Depot or Lowe's. Prices are our guesses: change any of them and the estimate follows.
- **Watch it build.** Press it under the model and the wall goes together step by step.
- **Pick a size to start from.** Four common sizes, and a one-tap fix when the wall is too tall or too wide for your space.
- **Three more totes.** HDX, Commander and Member's Mark, using the stores' listed sizes. Measure your own tote if it's a tight fit.
- **About, in Robert's own words,** and a Privacy page of its own.

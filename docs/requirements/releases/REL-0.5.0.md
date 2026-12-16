# REL-0.5.0

| Field | Value |
|---|---|
| Version | 0.5.0 |
| Status | Planned |
| Branch | `release/0.5.0` |
| Previous release | 0.4.0 (rollback target: image `ghcr.io/r0bduff/c1x-app:0.4.0`) |
| Released | – |

## Scope
The wireframed website as working pages, and the back-end data that fills them (Robert, 2026-12-15; order and dependencies in [BUILD-ORDER](../BUILD-ORDER.md) rows 15a to 17, release map in [MAP-to-1.0](MAP-to-1.0.md)).
- [EP-Site-Shell](../EP-Site-Shell/epic.md): CR-13 (groundwork, built first), CR-14.
- [EP-Plan-Page](../EP-Plan-Page/epic.md): CR-10 to CR-15.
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

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|

## Sign-off
–

## Release notes
(written before approval)

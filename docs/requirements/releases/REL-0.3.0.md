# REL-0.3.0

| Field | Value |
|---|---|
| Version | 0.3.0 |
| Status | Planned |
| Branch | `release/0.3.0` (create from `main` after 0.2.0 is released) |
| Previous release | 0.2.0 (rollback target: image `ghcr.io/r0bduff/c1x-app:0.2.0`) |
| Released | – |

## Scope
- First release through UAT. The branch is created right after 0.2.0 ships; its first build, `0.3.0-rc.1`, is 0.2.0 plus the version bump and exists to prove the pipeline: Gates RP-G1 (UAT live behind Access) and RP-G2 (QA smoke check passes).
- **Proof of concept: the back end and front end working together.** [EP-Tote-Wall](../EP-Tote-Wall/epic.md) (the plan and generator) and [EP-Model-Viewer](../EP-Model-Viewer/epic.md) (the generated client, the generic viewer, and the default tote wall drawn on the home page and `/tote-wall`), each story merged straight into this branch and tested in UAT as it lands (RP-D22).
- [EP-Release-Pipeline/CR-06](../EP-Release-Pipeline/CR-06_Merges-deploy-to-UAT-and-move-cards.md): merges deploy to UAT and move board cards. The first change on this branch.
- Not in this release: adjusting the build (EP-Configurator, release [0.4.0](REL-0.4.0.md)).
- [EP-Plan-Engine/CR-09](../EP-Plan-Engine/CR-09_Feet-summary-unit.md): feet as a summary unit (for the tote wall's "Boards" value). The rest of EP-Plan-Engine shipped in 0.1.0.
- Scope may change by agreement before the branch goes to `In UAT` for real testing; record changes here.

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

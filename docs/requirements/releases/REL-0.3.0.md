# REL-0.3.0

| Field | Value |
|---|---|
| Version | 0.3.0 |
| Status | Released |
| Branch | `release/0.3.0` (create from `main` after 0.2.0 is released) |
| Previous release | 0.2.0 (rollback target: image `ghcr.io/r0bduff/c1x-app:0.2.0`) |
| Released | 2026-12-10, `43ee100` |

## Scope
- First release through UAT. The branch is created right after 0.2.0 ships; its first build, `0.3.0-rc.1`, is 0.2.0 plus the version bump and exists to prove the pipeline: Gates RP-G1 (UAT live behind Access) and RP-G2 (QA smoke check passes).
- **Proof of concept: the back end and front end working together.** [EP-Tote-Wall](../EP-Tote-Wall/epic.md) (the plan and generator) and [EP-Model-Viewer](../EP-Model-Viewer/epic.md) (the generated client, the generic viewer, and the default tote wall drawn on the home page and `/tote-wall`), each story merged straight into this branch and tested in UAT as it lands (RP-D22).
- [EP-Release-Pipeline/CR-06](../EP-Release-Pipeline/CR-06_Merges-deploy-to-UAT-and-move-cards.md): merges deploy to UAT and move board cards. The first change on this branch.
- Not in this release: adjusting the build (EP-Configurator, release [0.4.0](REL-0.4.0.md)).
- [EP-Plan-Engine/CR-09](../EP-Plan-Engine/CR-09_Feet-summary-unit.md): feet as a summary unit (for the tote wall's "Boards" value). The rest of EP-Plan-Engine shipped in 0.1.0.
- **Added 2026-12-08** (EP-Tote-Wall review; Robert): the model looks alive and fits every tote.
  - [EP-Tote-Wall/ST-03](../EP-Tote-Wall/ST-03_Totes-cannot-bind.md) rail spacing that keeps every tote from binding; [ST-04](../EP-Tote-Wall/ST-04_UAT-checks-the-default-tote-wall.md) UAT checks the default tote wall on every rc; [ST-05](../EP-Tote-Wall/ST-05_Showcase-builds-and-tote-names.md) showcase builds and tote names.
  - [EP-Plan-Engine/CR-10](../EP-Plan-Engine/CR-10_Showcase-presets.md) showcase builds in the plan contract; [CR-11](../EP-Plan-Engine/CR-11_Overall-extent.md) the build's true overall size.
  - [EP-Model-Viewer/ST-06](../EP-Model-Viewer/ST-06_Frame-by-finished-outlines.md)–[ST-10](../EP-Model-Viewer/ST-10_Tap-a-tote-to-pull-it-out.md): framing from the true size, smooth changes that stay centred, the home page cycling builds (moved from 0.4.0), dimension lines on `/tote-wall`, tap a tote to slide it out.
- Scope may change by agreement before the branch goes to `In UAT` for real testing; record changes here.

## UAT builds
| Build | Commit | Deployed | Tested by | Result | Notes |
|---|---|---|---|---|---|

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|

## Sign-off
Robert approves build `0.3.0-rc.27` on 2026-12-09.

## Release notes
- **The tote wall plan is here.** Pick it and C1X works out the whole rack for 27-gallon totes: every board sized, placed and numbered. The default is 4 bays by 5 rows, 91½" wide and 84½" tall, all from 8 ft boards.
- **The 3D model is the real build.** The home page spins the actual tote wall and moves through four example builds, changing smoothly and staying centred.
- **See the rack on the tote wall page.** The default build is drawn with its height, width and depth marked; tap a tote to slide it out and see its size.
- **Totes look like real totes** in the model.
- **A new C1X icon** in your browser tab and on your phone's home screen.

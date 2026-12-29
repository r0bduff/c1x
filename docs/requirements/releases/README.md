# Releases

How C1X versions, tests and ships releases. Decisions behind it: [EP-Release-Pipeline/decisions.md](../EP-Release-Pipeline/decisions.md).

## Version numbers

`MAJOR.MINOR.PATCH`, in the 0.x range until **1.0.0**: the launch release, where every launch plan is live and the paid ones are on sale (Robert, 2026-12-14: all 14 plans in 1.0; the tote wall stays free). Work planned after 1.0 is listed in the epics that hold it ([EP-Builds-and-Guide](../EP-Builds-and-Guide/epic.md) build records, [EP-Cut-Optimizer](../EP-Cut-Optimizer/epic.md) full optimizer).

| Change | Bump | Example |
|---|---|---|
| Release ships one or more epics | MINOR | 0.3.0 → 0.4.0 |
| Release only fixes defects | PATCH | 0.3.0 → 0.3.1 |
| UAT build of a release | `-rc.<n>` | 0.4.0-rc.1, 0.4.0-rc.2 |

- The version lives only in `<VersionPrefix>` in `Directory.Build.props`, set on the release branch when it's created.
- Git tags `v0.4.0-rc.2` (each UAT deploy) and `v0.4.0` (release) are created by the workflows; never move or delete them.
- Every page in UAT shows `UAT · 0.4.0-rc.2 · <commit>`; production shows `v0.4.0` in the footer; `GET /api/v1/health` reports both.
- Numbers are assigned when a release is planned, not in advance.

## Release records

One file per release: `REL-<version>.md`. **Release status lives only there.**

| Status | Meaning | Who sets it |
|---|---|---|
| `Planned` | Scope agreed; release branch may exist; epics still being built. | Robert / requirements Claude |
| `In UAT` | A release candidate is deployed to UAT and being tested. | Robert |
| `Approved` | Robert signed off a specific rc; the release PR may merge. | Robert |
| `Released` | Merged to `main` and live. | Robert |
| `Cancelled` | Won't ship; scope moves to another release. | Robert |

Epics show their release in `epic.md`; an epic becomes `Released` when its release does.

### Release record template

```markdown
# REL-<version>

| Field | Value |
|---|---|
| Version | <version> |
| Status | Planned |
| Branch | `release/<version>` |
| Previous release | <version> (rollback target: image `ghcr.io/r0bduff/c1x-app:<version>`) |
| Released | – (date, commit) |

## Scope
- EP-<Name> (all stories)
- CR / DF fixes: …

## UAT builds
| Build | Commit | Deployed | Tested by | Result | Notes |
|---|---|---|---|---|---|

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|

## Sign-off
Robert approves build `<version>-rc.<n>` on <date>.

## Release notes
(User-facing: everything that changed, grouped as the ship-release skill says; copied into CHANGELOG.md.)
```

## Branch flow

From 0.3.0 (RP-D22, RP-D23): no epic branches; every story PR merges into the release branch and goes to UAT on its own.

```
main ──────────────────────────────────────────────●  v0.4.0
  └─ release/0.4.0 ──●────────●────────●──────────┘
        ▲            ▲rc.1    ▲rc.2    ▲rc.3 (approved)
        ├─ story/EP-A/ST-01 merged → rc.1, card → In UAT
        ├─ story/EP-B/ST-01 merged → rc.2
        └─ fix/DF-007 (found in rc.2) merged → rc.3
```

1. **Plan:** create `REL-<version>.md` (status `Planned`) and the branch `release/<version>` from `main`; set `VersionPrefix` on it. Mark the stories for it with the board's **Release** field.
2. **Fill:** each story or CR is built on `story/<EP-Name>/<ST-NN>` from the release branch, reviewed, and merged back into it by the review agent (Robert, 2026-12-07).
3. **Deploy:** each merge deploys the release branch to UAT as the next rc and moves its card to **In UAT** (CR-06; until then, run **Deploy to UAT** by hand). Within ~5 minutes `c1x-uat.duffhome.net` shows the new rc. Set the record to `In UAT` at the first rc and add each build to its table.
4. **Test and iterate:** Robert (and/or the QA agent) tests in UAT as stories land. Changes and defects become new cards through the same route (`fix/DF-NNN` for defects, with "Found in build"). Repeat until the release is what Robert wants.
5. **Approve:** when an rc passes, write the release notes, add the `CHANGELOG.md` section, and set the record to `Approved` naming that rc. The approved rc must be the branch head (redeploy if anything was added after it).
6. **Release:** merge `main` into the release branch first if `main` moved (then redeploy and retest). PR `release/<version>` → `main`; the release gate checks it; Robert merges. Publish tags `v<version>`, deploys and creates the GitHub Release.
7. **Confirm:** within ~5 minutes `https://c1x.duffhome.net/api/v1/health` reports the new version. Set the record to `Released`; the release's cards move to **Done** (CR-06).
8. **If production breaks, roll back first:** on the VM set `APP_IMAGE=ghcr.io/r0bduff/c1x-app:<previous version>` in `/opt/c1x/.env` and force an update (`sudo systemctl start c1x-update.service`). Safe because migrations are additive (PE-D18). Then fix through a patch release.

**Live defects** get a patch release (`release/0.4.1` from `main`) through the same steps. **Docs-only changes:** Requirement and ADR changes (`docs/requirements/`, `docs/adr/`) go through a PR into the open release branch (`main` if none is open), even when they plan a later release, so each release carries every doc change made while it was open (Robert, 2026-12-07; Story Stick's `update-requirements`). Other docs-only changes (`prototypes/`, other `*.md`) may still go straight to `main`. Docs-only merges don't deploy.

## Releases

| Version | Status | Scope |
|---|---|---|
| [0.3.1](REL-0.3.1.md) | Released | Build/review loop: parallel builders, tiered reviews, scoped checks (tooling only) |
| [0.7.2](REL-0.7.2.md) | Planned | The revised cold frame pages and build steps, and bug fixes |
| [0.7.1](REL-0.7.1.md) | Released | Watch it build plays the assembly before buying, Report a problem opens the Support form, the real first tote wall on About |
| [0.7.0](REL-0.7.0.md) | Released | The PDF: built on the server, downloaded or emailed from the plan page |
| [0.6.0](REL-0.6.0.md) | Released | Plan content, cutting diagram, exploded view, angled cuts and moving parts; the first three paid plans on sale with Stripe checkout, emailed links and saved builds |
| [0.5.0](REL-0.5.0.md) | Released | The wireframed site: plan page to the revised design, build page, step player; shopping list, part letters and board layout |
| [0.4.0](REL-0.4.0.md) | Released | Plan page you can adjust and share, new Home, Plans, About, Support and Legal pages, front drawing, www.cutonce.build |
| [0.3.0](REL-0.3.0.md) | Released | First UAT release; EP-Tote-Wall + EP-Model-Viewer (default tote wall from the backend) |
| [0.2.0](REL-0.2.0.md) | Released | EP-Release-Pipeline |
| [0.1.0](REL-0.1.0.md) | Released | Walking skeleton; EP-Plan-Engine |

# REL-0.3.1

| Field | Value |
|---|---|
| Version | 0.3.1 |
| Status | Released |
| Branch | `release/0.3.1` |
| Previous release | 0.3.0 (rollback target: image `ghcr.io/r0bduff/c1x-app:0.3.0`) |
| Released | 2026-12-10, `e886b22` |

## Scope
- Story Stick build/review loop efficiency ([#127](https://github.com/r0bduff/c1x/pull/127), Robert, 2026-12-10): parallel build workers, review tiers that set model, effort and review depth, CI instead of local re-runs in review, one whole-release review and smoke check in `ship-release`, security check scoped to the PR, checks scoped to what a branch changed (with an API client check so back-end API changes still run the web checks), follow-up note cards, and blocked-by only for real code dependencies.
- Tooling and process docs only (`.claude/`, `docs/story-stick/`): the site itself doesn't change. A patch release because the loop reads its skills from the open release branch, so these changes reach the loop through a release.

## UAT builds
| Build | Commit | Deployed | Tested by | Result | Notes |
|---|---|---|---|---|---|

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|

## Sign-off
Robert approves build `0.3.1-rc.2` on 2026-12-10 (by merging the release PR, #130).

## Release notes
- **Nothing changes on the site.** Behind the scenes, new features now get built and checked faster: several are worked on at once, and small changes get a lighter review.

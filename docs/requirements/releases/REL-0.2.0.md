# REL-0.2.0

| Field | Value |
|---|---|
| Version | 0.2.0 |
| Status | Released |
| Branch | none: ships the old way, `epic/EP-Release-Pipeline` → `main` (bootstrap exception, see the epic) |
| Previous release | 0.1.0 (rollback target: image `sha-<short>` of the `v0.1.0` commit; no version-tagged image exists for it) |
| Released | 2026-12-07: PR #28, merge commit `d21c7d9`, tag `v0.2.0`, image `0.2.0` |

## Scope
- [EP-Release-Pipeline](../EP-Release-Pipeline/epic.md) (all stories)

## UAT builds
None: this release creates UAT. Test locally per each story's acceptance criteria; Gates RP-G1 and RP-G2 run after release.

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|

## Sign-off
Robert, 2026-12-07 (merge of PR #28). ST-02 post-merge checks (AC1, AC2, AC4) still to run.

## Release notes
- Every build now has a version number, shown in the site footer.
- Groundwork for a private test environment where each release is checked before going live.

# REL-0.2.0

| Field | Value |
|---|---|
| Version | 0.2.0 |
| Status | Planned |
| Branch | none: ships the old way, `epic/EP-Release-Pipeline` → `main` (bootstrap exception, see the epic) |
| Previous release | 0.1.0 (rollback target: image `sha-<short>` of the `v0.1.0` commit; no version-tagged image exists for it) |
| Released | – |

## Scope
- [EP-Release-Pipeline](../EP-Release-Pipeline/epic.md) (all stories)

## UAT builds
None: this release creates UAT. Test locally per each story's acceptance criteria; Gates RP-G1 and RP-G2 run after release.

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|

## Sign-off
–

## Release notes
- Every build now has a version number, shown in the site footer.
- Groundwork for a private test environment where each release is checked before going live.

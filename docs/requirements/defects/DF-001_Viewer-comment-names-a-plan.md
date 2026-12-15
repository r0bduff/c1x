# DF-001: Release branch fails CI: viewer comment names a plan

| Field | Value |
|---|---|
| Status | Fixed |
| Severity | Blocker |
| Found in | EP-Model-Viewer/ST-09 (#55, PR #106) |
| Found in build | `release/0.3.0` at `d77451f`, no rc: *Deploy to UAT* run 48364981540 failed, so UAT stayed on 0.3.0-rc.18 |
| Fixed in build | `release/0.3.0` by PR #110 (`e44de12`); shipped in 0.3.0 |
| Found by | Review agent (Story Stick loop), 2026-12-09 |
| Card | #109 |
| Golden case that should have caught it | none needed: the existing check ST02_AC5 (`web/scripts/viewer-generic.test.mjs`) does catch it, but it wasn't in the loop's check list, so neither the build nor the review ran it before merging |

## Steps to reproduce
1. Check out `release/0.3.0` at `d77451f`.
2. Run `npm --prefix web run api:test`.

## Expected
All checks pass. EP-Model-Viewer/ST-02 AC5: nothing in the viewer's code, comments included, names a plan, a part id pattern, a stock id or a tote, so a new plan needs no viewer changes.

## Actual
`ST02_AC5 no plan, part id, stock id or tote in the viewer code` fails on `web/src/app/viewer/parts-scene.ts`, line 213: the comment says "(on /tote-wall)". The review of ST-09 reworded that comment while fixing a finding, then merged before the PR's own CI had run on the last commit. CI fails on the release branch, so *Deploy to UAT* failed and every PR into 0.3.0 fails the same check.

## Fix notes
- `parts-scene.ts:213`: "(on /tote-wall)" → "(in drag mode)". Comment only; no behaviour changes.
- `.claude/story-stick.json`: new check `web api checks` (`npm --prefix web run api:test`), so every loop build and review runs ST02_AC5 (and the API-types check) before opening or merging a PR. This is the test that would have caught it.
- Verified: `node --test web/scripts/viewer-generic.test.mjs` fails on `d77451f` (ST02_AC5 ✖) and passes with the fix (3 of 3).
- After merge: the deploy carries both ST-09 and this fix to UAT. Retest both: the check passes in CI and the deploy succeeds (DF-001), then ST-09's "Verified when" checks on `/tote-wall` at phone and desktop size (#55).

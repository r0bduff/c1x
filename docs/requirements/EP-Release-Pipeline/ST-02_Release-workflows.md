# ST-02: Release workflows and gate

| Field | Value |
|---|---|
| Epic | EP-Release-Pipeline |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-01 |
| Design refs | [decisions.md](decisions.md) RP-D1–RP-D13, RP-D15; [releases/README.md](../releases/README.md) |

## Intent
To give Robert a "Deploy to UAT" button and make `main` accept only releases that went through UAT, so he can test a whole release privately before it goes live, because today every push to `main` deploys untested code straight to the live site.

## Definition of done
This story is complete when Robert can deploy a `release/*` branch to UAT with one button, every UAT and production image carries its version, and a PR into `main` that skipped UAT or approval fails its required check.

## Verified when
1. Running "Deploy to UAT" on `release/0.3.0` creates tag `v0.3.0-rc.1` and pushes images `uat` and `0.3.0-rc.1`; running it again after a new commit gives `rc.2`.
2. Merging an approved release PR into `main` deploys, tags `v0.3.0` and creates a GitHub Release from the changelog.
3. A PR into `main` from an epic branch, or from a release branch whose head was never deployed to UAT, shows a failing release gate.

## Requirements
1. **`deploy-uat.yml`** ("Deploy to UAT"), started by hand (`workflow_dispatch`) using GitHub's branch picker:
   1. Fails unless the branch is `release/<version>` and `VersionPrefix` equals `<version>`, and unless tag `v<version>` does not exist yet (the version isn't released).
   2. Runs `ci.yml` first; stops if it fails.
   3. If the head commit already has a `v<version>-rc.*` tag, reuses it; otherwise creates `v<version>-rc.<n>` with n = 1 + the number of existing rc tags for that version.
   4. Builds the image with ST-01's build arguments and pushes tags `uat` and `<version>-rc.<n>`.
   5. Writes a job summary: version, commit, and "The VM picks this up within about 5 minutes; check `https://c1x-uat.duffhome.net/api/v1/health` shows `<version>-rc.<n>`."
2. **`publish.yml`** (push to `main`):
   1. Ignores pushes that only touch `docs/**`, `prototypes/**` or `**/*.md` (RP-D10).
   2. Reads `VersionPrefix`. If tag `v<version>` already exists on a different commit, fails with "Version <version> is already released. App changes reach main only through a release branch." and deploys nothing. If it exists on this commit (a re-run), rebuilds without re-tagging.
   3. Runs CI, builds with build arguments (version without suffix), pushes `main`, `<version>` and `sha-<short>`.
   4. Creates tag `v<version>` and a GitHub Release whose body is that version's `CHANGELOG.md` section.
3. **`release-gate.yml`**: a check on every PR into `main`. Passes when either the PR touches only the paths in 2.1, or all of the following hold for a `release/<version>` head branch, naming each failure in the job summary:
   - `VersionPrefix` equals `<version>`, and `v<version>` isn't tagged yet;
   - the head commit carries a `v<version>-rc.*` tag;
   - `CHANGELOG.md` has a `## [<version>]` section;
   - `docs/requirements/releases/REL-<version>.md` exists with status `Approved`.
4. **Bootstrap:**
   - Tag the commit currently deployed to production (the head of `main` when this story starts, unless Robert names another) as `v0.1.0`.
   - Create `CHANGELOG.md` with sections for 0.2.0 (this epic) and 0.1.0.
   - EP-Release-Pipeline itself releases as 0.2.0 through the old route (epic branch → `main`); the gate must let this PR through, e.g. by being added as a required check only after 0.2.0 ships.
5. **Settings Robert applies by hand** (written as a checklist in the ADR and the PR description): branch protection on `main` requiring the `release-gate` and CI checks and "branch up to date before merging"; tag protection for `v*`.
6. **ADR** in `docs/adr/` (create the folder if missing): "Release numbering, release branches and UAT", summarizing RP-D1–RP-D19.
7. **Testable logic, and when each check can run.** GitHub runs a manually started (`workflow_dispatch`) workflow only once its file is on the default branch, and `publish.yml` runs only on pushes to `main`. So:
   - Put the decision logic (branch/version checks, rc numbering, gate conditions, changelog section extraction) in a script under `.github/scripts/` that the workflows call, with tests that run locally and in CI against fixture inputs (tags, branch names, file contents).
   - Before merge: prove AC2, AC3 and AC5 with those script tests; on this epic's own PR the gate runs for real but only proves the `epic/*` failure case: it is expected to fail there, and is not a required check until after 0.2.0 ships (requirement 4).
   - After 0.2.0 reaches `main` (BUILD-ORDER row R6): run AC1, AC2 and AC4 for real, record the results under Implementation notes, and fix any failure with a `fix/` PR before Gate RP-G1.
8. Not in this story: the UAT stack on the VM (ST-03), the banner (ST-04).

## Assumptions
- ST-01 is done (build arguments and health info exist).
- The repo stays public, so Actions and GHCR remain free (CLAUDE.md §7).
- `GITHUB_TOKEN` with `contents: write` can push tags and create releases.

## Acceptance criteria
1. **ST-02.AC1** On a test branch `release/0.0.99` with a matching `VersionPrefix`, two deploys on two commits produce tags `v0.0.99-rc.1` and `v0.0.99-rc.2` and images `0.0.99-rc.1`, `0.0.99-rc.2` and `uat`; re-running on the second commit creates no new tag. (Test tags and images are deleted afterwards, the one exception to RP-D6.)
2. **ST-02.AC2** Deploy on a branch not named `release/*`, or with a mismatched `VersionPrefix`, fails before building.
3. **ST-02.AC3** The gate fails for a PR from `epic/*` that changes `src/`, passes for a docs-only PR, and for a release branch reports each unmet condition by name.
4. **ST-02.AC4** A push to `main` touching only `docs/` triggers no publish run.
5. **ST-02.AC5** Given an already-released version (its tag exists on another commit) and a change outside the docs paths, the publish check fails with the stated message before any build or push step (proven by the script test; not by pushing to `main`).
6. **ST-02.AC6** After this epic merges to `main`: tag `v0.2.0`, image `0.2.0` and a GitHub Release "0.2.0" with the changelog section exist, and tag `v0.1.0` marks the previous production commit.
7. **ST-02.AC7** The ADR and the branch-protection checklist exist.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
- **Logic in one script:** `.github/scripts/release.mjs` (Node, standard library only) holds every decision as a plain function: `checkDeploy`, `nextRc`, `checkPublish`, `changelogSection`, `checkGate`, `isDocsOnly`. Its command line (`deploy-check`, `rc`, `publish-check`, `changelog`, `gate`) gathers facts from git and files and writes step outputs and the job summary. `release.test.mjs` tests the rules with fixtures and runs the command line against a throwaway git repository with real commits and tags. CI runs it as the *Release scripts test* job (`node --test .github/scripts/`).
- **Workflows:** `deploy-uat.yml` (check → CI → build + push `uat` and `<version>-rc.<n>` → tag → summary; the tag comes last so a failed build leaves no tag, because the gate reads an rc tag as "deployed to UAT"), `publish.yml` (`paths-ignore` for `docs/**`, `prototypes/**`, `**/*.md`, so a docs-only push starts no run; check → CI → build + push `main`, `<version>`, `sha-<short>` → tag `v<version>` → GitHub Release), `release-gate.yml` (job `release-gate` on PRs into `main`). Both deploy workflows use a concurrency group so two runs can't race for a number or a tag.
- **rc numbering:** next rc = 1 + the highest existing rc for the version. That equals "1 + the number of existing rc tags" (Req 1.3) whenever no rc tag was deleted, and still can't collide with an existing tag if one was (the 0.0.99 cleanup).
- **Publish also refuses a version with no (or an empty) `CHANGELOG.md` section,** before building: the GitHub Release needs it, and failing late would leave a deployed image with no tag. A manual run on a branch other than `main` is refused too. A manual run on `main` after docs-only pushes rebuilds the released version (only docs changed since its tag), rather than failing.
- **Docs-only detection** lists both paths of a renamed file (`git diff --no-renames`), so moving app code into `docs/` isn't docs-only; `*.md` is case-sensitive, matching `paths-ignore`.
- **Gate re-runs:** a new rc tag or an approval made after the release PR was opened doesn't re-trigger the check; re-run it from the PR's Checks tab. The gate reads the PR head itself (not GitHub's merge preview), so the rc tag it checks is on exactly the commit that was tested.
- **Bootstrap:** `CHANGELOG.md` has sections for 0.2.0 and 0.1.0. The `v0.1.0` tag isn't pushed by the build agent (no tag pushes); the exact command is in the PR. It tags the commit of the last successful *Publish* run before 0.2.0 merges, which is what production runs.
- **ADR:** `docs/adr/0012-release-numbering-release-branches-and-uat.md`, numbered after the 11 seed decisions in CLAUDE.md §4 that are still to be split into 0001–0011. It holds the branch-protection and tag-protection checklist.
- **Proven before merge:** AC2, AC3, AC5 by the script tests (and AC1's numbering logic). **After 0.2.0 reaches `main`:** AC1, AC2 (for real), AC4, AC6 and the gate on a real release PR; results go here.

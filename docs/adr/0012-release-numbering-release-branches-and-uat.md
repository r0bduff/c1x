# ADR 0012: Release numbering, release branches and UAT

| Field | Value |
|---|---|
| Status | Accepted (2026-12-06, Gate RP-G0) |
| Requirements | [EP-Release-Pipeline](../requirements/EP-Release-Pipeline/epic.md), decisions RP-D1–RP-D19 in [decisions.md](../requirements/EP-Release-Pipeline/decisions.md) |
| Built in | EP-Release-Pipeline/ST-01 (version in the build), ST-02 (workflows and gate), ST-03 (UAT stack), ST-04 (banner) |
| Numbering | 0001–0011 are left for the seed decisions in CLAUDE.md §4, which are still to be split out |

## Context
Until release 0.2.0, every push to `main` built an image and the VM deployed it to the live site
within five minutes. Nothing was tested anywhere in between, builds had no name beyond a commit
hash, and nothing recorded what each deploy contained. With several epics about to land together
(EP-Tote-Wall and EP-Configurator), C1X needs a private place to test a whole release, a name for
every build so a defect or a sign-off points at exactly one, and a rule that only tested, approved
releases reach `main`.

## Decision

**Numbering (RP-D1–RP-D6).**
- Semantic versions, `0.MINOR.PATCH` until 1.0.0 (the first release in which the public can
  configure the tote wall, see it in 3D and follow its build guide). An epic release bumps MINOR;
  a defect-only release bumps PATCH.
- 0.1.0 is what was live before numbering began (tagged after the fact); this epic ships as 0.2.0;
  0.3.0 is the first release through UAT.
- UAT builds are release candidates `<version>-rc.<n>`; redeploying a commit reuses its number.
- The version is written in one place, `<VersionPrefix>` in `Directory.Build.props`, set when the
  release branch is created. The API reports it from `GET /api/v1/health`; the site reads it from there.
- Git tags `v<version>-rc.<n>` (each UAT deploy) and `v<version>` (release) are created by the
  workflows and never moved or deleted. Image tags match: `uat` and `<version>-rc.<n>` for UAT;
  `main`, `<version>` and `sha-<short>` for production.

**Branches and flow (RP-D7–RP-D10).**
- `release/<version>` is cut from `main` when a release is planned. Epic branches merge into it when
  their stories are done; defect fixes (`fix/DF-NNN`) too. Nothing else does.
- Defects found live get a patch release through the same route.
- A **release gate** check on every PR into `main` passes only for a docs-only change, or for a
  `release/<version>` branch whose `VersionPrefix` matches, whose version isn't released yet, whose
  head commit carries an rc tag, whose `CHANGELOG.md` has the section, and whose release record says
  `Approved`. Robert's merge is the human sign-off.
- Docs-only pushes (`docs/`, `prototypes/`, `*.md`) may go straight to `main` and don't deploy. Any
  other push to `main` whose version is already released fails before anything is built.

**Release tracking (RP-D11–RP-D13).** One record per release in `docs/requirements/releases/`
(`Planned` → `In UAT` → `Approved` → `Released`, or `Cancelled`); a short user-facing section per
release in `CHANGELOG.md`, copied into the GitHub Release.

**UAT (RP-D14–RP-D19).** `c1x-uat.duffhome.net`: a second, fully separate compose stack on the same
VM (own network, database volume and tunnel connector; image `uat`; `ASPNETCORE_ENVIRONMENT=UAT`;
seeded by migrations only, never production data), private behind Cloudflare Access (Robert by
email code, agents by service token). Deploys are a button (`Deploy to UAT`), one release at a time.
UAT shows its build in a banner on every page and serves the OpenAPI document. Resetting its
database is a documented command on the VM; the app has no reset endpoint.

## How it's built
- `Directory.Build.props` holds `VersionPrefix`; `deploy/Dockerfile` takes `VERSION`, `COMMIT` and
  `BUILT_AT` build arguments and bakes them into the API (ST-01).
- `.github/workflows/deploy-uat.yml` (the button), `publish.yml` (push to `main`) and
  `release-gate.yml` (the PR check) do only the git and Docker work. Every decision (branch and
  version checks, rc numbering, gate conditions, changelog extraction) is in
  `.github/scripts/release.mjs`, tested by `release.test.mjs` locally and in CI (ST-02). That
  matters because GitHub only runs a manual workflow once its file is on `main`, and `publish.yml`
  only runs on `main`: the logic is proven before the workflows can run for real.

## Consequences
- Every running build traces to exact code, and a rollback pins a version (`APP_IMAGE=…:0.3.0`).
- Shipping takes more steps: plan, merge epics, deploy to UAT, test, approve, release PR.
- A deploy to UAT or an approval made after the release PR is opened needs the gate re-run (a new
  tag doesn't re-trigger a PR check).
- Release 0.2.0 itself reaches `main` the old way (epic branch → `main`), because the button and
  the gate have to be on `main` before they can be used. The gate fails on that PR, as designed;
  it isn't required until after 0.2.0 ships.

## Settings Robert applies by hand (after 0.2.0 ships)
GitHub settings aren't in the repo, so these are a checklist. Apply them **after** the post-release
checks in ST-02 (the throwaway `release/0.0.99` run deletes its own test tags, which tag protection
would forbid).

**1. Rule for `main`** (Settings → Rules → Rulesets → New branch ruleset; target: default branch):
- [ ] Enforcement: Active.
- [ ] Require a pull request before merging.
- [ ] Require status checks to pass, with these checks: `release-gate` and `CI passed`. `CI passed`
      fails if any CI job fails, the app image build in `UAT stack starts` included. (Amended
      2026-12-15: the list used to name `Docker image builds`, which EP-Site-Shell/ST-10 removed as a
      duplicate, and jobs one by one, which can't be required because matrix and skipped jobs change
      their check names; see the note in `.github/workflows/ci.yml`.)
- [ ] Require branches to be up to date before merging.
- [ ] Block force pushes; restrict deletions.
- [ ] Bypass list: Repository admin, mode **Always**, so Robert (and the requirements agent working
      as him) can still push docs-only changes straight to `main` (RP-D10). Without a bypass, every
      docs change needs a PR. The bypass is a trust rule, not a technical one: if app code is ever
      pushed past it, `publish.yml` still refuses an already-released version.

**2. Tag protection for releases** (Settings → Rules → Rulesets → New tag ruleset; target `v*`):
- [ ] Enforcement: Active.
- [ ] Restrict updates; restrict deletions; block force pushes.
- [ ] Do **not** restrict creations: the workflows create the tags with `GITHUB_TOKEN`.
- [ ] No bypass list (tags are never moved or deleted, RP-D6).

**3. Check:** open a test PR from a scratch branch that changes a file in `src/`; the merge button is
blocked with `release-gate` failing ("not release/<version>"). Close it and delete the branch.

# ST-10: CI chore: duplicate Docker check and browser-test time limit

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story (chore) |
| Agent | Back end |
| Status | Tracked on the board |
| Depends on | none |
| Design refs | [decisions.md](decisions.md) SS-D11; epic.md Q5; `.github/workflows/ci.yml`; ADR 0012 "Settings Robert applies by hand" |

## Intent
To stop CI from building the same Docker image twice and to bring the browser-test time limit back down, so the user's checks run sooner and a stuck browser test is stopped in minutes instead of a quarter of an hour, because the build now takes only 4 to 7 minutes and the limit was raised only as a stopgap.

## Definition of done
This story is complete when CI has one job that builds the app image, the browser-test job stops after 10 minutes, and the required-checks list in GitHub no longer asks for the removed job.

## Verified when
1. A pull request's checks no longer list "Docker image builds", and "UAT stack starts" still builds the image and passes.
2. The browser-test jobs (phone and desktop) pass as before.
3. The `main` ruleset's required checks no longer include "Docker image builds", and the release PR into `main` can still merge.

## Requirements
1. In `.github/workflows/ci.yml`, remove the `docker` job (name "Docker image builds"). The `uat-stack` job already builds `deploy/Dockerfile` (with build arguments), loads the image and runs it, which covers what the removed job proved. Search the other workflows and scripts for a mention of the removed job and update them.
2. In the same file, set the browser-test job's `timeout-minutes` from 15 to **10** and remove its "shortcut" comment (it said to lower the limit once CR-13 landed, and it did). Recent successful runs of that job took 4 to 7 minutes (CI runs of 2026-12-09 to 2026-12-10). Robert may pick another number (epic.md Q5); the 0.4.0 stories add browser tests, so the PR says how long the phone and desktop jobs took on its own run.
3. The per-test limits in the browser test files do not change.
4. **Robert's step, with this story's PR:** remove `Docker image builds` from the required status checks of the `main` ruleset (ADR 0012's list). Do this **before** the release PR into `main` is opened, or that PR waits for a check that no longer runs. Requirements Claude updates ADR 0012's list in the requirements PR.
5. Not in this story: other CI changes, the other jobs' limits, the per-test limits, and any app change.

## Assumptions
- `UAT stack starts` keeps building the image with `deploy/Dockerfile` (EP-Release-Pipeline ST-03).

## Acceptance criteria
1. **ST-10.AC1** Given `ci.yml` after this story, when read, then it has no job named "Docker image builds", and no other file in `.github/` or `.claude/` refers to it.
2. **ST-10.AC2** Given a pull request that touches `web/`, when CI runs on it, then `UAT stack starts` builds the image and passes, and "Browser tests (phone)" and "Browser tests (desktop)" pass (the run's checks are quoted in the PR).
3. **ST-10.AC3** Given `ci.yml`, when read, then the browser-test job's `timeout-minutes` is 10 and the stopgap comment is gone.
4. **ST-10.AC4** Given the PR's own CI run, when the browser-test jobs finish, then each took less than 10 minutes (durations in the PR).
5. **ST-10.AC5** Given the `main` ruleset, when its required checks are read, then "Docker image builds" is not among them (Robert's check, noted in the PR or the release record).

## Questions
(none: Q5 answered 2026-12-12, SS-D11: the duplicate is `Docker image builds`, and the limit is 10 minutes.)

## Implementation notes
**Built** (only `.github/workflows/ci.yml` changed):
- Removed the `docker` job ("Docker image builds"). `uat-stack` ("UAT stack starts") already builds `deploy/Dockerfile` with build arguments, loads and runs it.
- Set the browser-test job's `timeout-minutes` from 15 to 10 and removed its stopgap comment. Per-test limits untouched.
- Searched `.github/` and `.claude/` for "Docker image builds": no other mention (the only hit was the removed job).

**Decisions left open:** none.

**Not done by the agent:** Requirement 4 is Robert's step: remove "Docker image builds" from the `main` ruleset's required checks before the release PR into `main` is opened (AC5).

**Proof:**
- ST-10.AC1: grep of `.github/` and `.claude/` finds no "Docker image builds".
- ST-10.AC3: `ci.yml` reads `timeout-minutes: 10` with no comment on the e2e job.
- ST-10.AC2 and AC4: this PR's own CI run; the PR lists the checks and the phone and desktop durations.
- ST-10.AC5: Robert's check.

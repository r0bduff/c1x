# EP-Release-Pipeline

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Released in [0.2.0](../releases/REL-0.2.0.md) on 2026-12-07 (PR #28); CR-06 open for 0.3.0 |
| Release | [0.2.0](../releases/REL-0.2.0.md) |
| Branch | none now: `epic/EP-Release-Pipeline` shipped in 0.2.0; CR-06 branches from `release/0.3.0` (RP-D22) |
| Agents | Back end (ST-01, ST-02, ST-03, ST-05), Front end (ST-04); homelab agent for the VM side of ST-03 |
| Key | `RP` |
| Handoffs | [build agents](handoffs/build-agents.md), [homelab agent](handoffs/homelab-agent.md) |
| Design | [decisions.md](decisions.md), [releases/README.md](../releases/README.md) |

## Why
Every push to `main` goes straight to the live site, and nothing gets tested anywhere in between. Before epics start landing together, C1X needs a private place to test a release (UAT), a numbering scheme so every build has a name, a record of what each release contains and how it was tested, and a QA agent that can reach UAT when Robert can't.

## Goals
- Every build that leaves CI has a version: production `0.3.0`, UAT `0.3.0-rc.2`, visible on the site and in `/api/v1/health`.
- A "Deploy to UAT" button that builds a release branch for `c1x-uat.duffhome.net`, private behind Cloudflare Access.
- `main` only accepts releases that were deployed to UAT and approved.
- Releases are tracked in `docs/requirements/releases/` and summarized in `CHANGELOG.md` and GitHub Releases.
- The QA agent is defined in the repo, can reach UAT with a service token, and has a smoke test to run.

## Non-goals
- Automatic UAT deploys, multiple UAT environments, preview environments per PR.
- A UAT database reset endpoint (RP-D19).
- QA test suites for plans (each plan epic adds its own UAT checks later).
- Running the QA agent in the cloud.

## Anti-goals
- Production data in UAT, or any route from the UAT stack to the production database.
- A UAT secret in the repo, a workflow log or GitHub.
- A path to `main` for app code that skips UAT.

## Stories

| ID | Title | Agent | Status |
|---|---|---|---|
| [ST-01](ST-01_Version-and-build-info.md) | Version and build info | Back end | Done |
| [ST-02](ST-02_Release-workflows.md) | Release workflows and gate | Back end | Done |
| [ST-03](ST-03_UAT-stack-and-homelab-handoff.md) | UAT stack and homelab handoff | Back end (+ homelab agent) | Done |
| [ST-04](ST-04_Environment-banner.md) | UAT banner and production version | Front end | Done |
| [ST-05](ST-05_QA-agent-access.md) | QA agent definition and UAT access | Back end | Done |
| [CR-06](CR-06_Merges-deploy-to-UAT-and-move-cards.md) | Merges deploy to UAT and move board cards (→ ST-02) | Back end | Draft: release 0.3.0; needs RP-D23 confirmed and the board set up |

## Gates
- **RP-G1 (after release 0.2.0):** the homelab agent has done Phase A ([handoffs/homelab-agent.md](handoffs/homelab-agent.md): hostname, Access policy, service token, secrets) at any time before; Robert creates `release/0.3.0` and clicks *Deploy to UAT*; the homelab agent then does Phase B (`deploy/HANDOFF-uat.md`, from ST-03: brings the stack up); Robert signs in with his email code and sees the UAT banner with `0.3.0-rc.N`.
- **RP-G2 (after RP-G1):** Robert sets the three QA environment variables and runs the QA agent's smoke check against UAT; it passes.

## Release
Ships as **0.2.0**, the last release to reach `main` the old way (epic branch → `main`), because the UAT button and release gate it builds must be on `main` before they can be used. From 0.3.0 on, every release goes through a release branch and UAT, and stories merge straight into the release branch with no epic branches (RP-D22). CR-06 ships in 0.3.0 as the first change on `release/0.3.0`.

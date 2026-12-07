# Handoff: EP-Release-Pipeline for the build agents

For: the **back-end** agent (ST-01, ST-02, ST-03, ST-05) and the **front-end** agent (ST-04).
From: Robert, 2026-12-07. Status: all five stories `Ready`; every decision in [decisions.md](../decisions.md) is Decided.

## What you're building and why
Today every push to `main` deploys straight to the live site, untested. This epic adds:
- a version on every build (`0.2.0` live, `0.3.0-rc.2` in UAT), shown in `/api/v1/health` and on the site;
- a **Deploy to UAT** button that builds a `release/*` branch for a private copy of the site at `c1x-uat.duffhome.net`;
- a release gate so `main` only accepts releases that were deployed to UAT and approved;
- a QA agent that can reach UAT with a Cloudflare Access service token.

It ships as **release 0.2.0**, the last release to reach `main` the old way (epic branch → `main`).

**What's live now is 0.1.0:** the walking skeleton plus all of EP-Plan-Engine (PRs #14 and #17). Your ST-02 bootstrap tags it.

## Before you start
1. Read [CLAUDE.md](../../../../CLAUDE.md), the [agent rules](../../README.md#agent-rules), the [epic](../epic.md), the [decisions](../decisions.md) and [releases/README.md](../../releases/README.md).
2. Whichever agent starts first creates `epic/EP-Release-Pipeline` from `main` and pushes it.
3. Story branches are `story/EP-Release-Pipeline/ST-NN`, cut from the epic branch. Each story PR goes into the epic branch, titled `EP-Release-Pipeline/ST-NN: <title>`.
4. Follow the agent rules on status: set the story `In Progress`, then `In Review`, in `epic.md` on the epic branch. If something is unclear, add a question and set the story to `Blocked`. Don't guess.

## Order

```
ST-01 (back end) ──┬─> ST-02 (back end)
                   ├─> ST-03 (back end) ──> ST-05 (back end)
                   └─> ST-04 (front end)

All five merged ──> Robert releases 0.2.0 (BUILD-ORDER R6)
```

- **Back end:** ST-01 → ST-02 → ST-03 → ST-05.
- **Front end:** ST-04, as soon as ST-01 is merged into the epic branch. It can run alongside the back-end work.

## Per story: what matters most

### ST-01 Version and build info (back end) · [story](../ST-01_Version-and-build-info.md)
- `<VersionPrefix>0.2.0</VersionPrefix>` in `Directory.Build.props` is the **only** place the version is written.
- Dockerfile build arguments are `VERSION`, `COMMIT` and `BUILT_AT`. Without them the build still works and reports `0.2.0-local`.
- Health returns `{status, version, commit, builtAt, environment}`, with no database call. Update the existing health tests rather than adding parallel ones.
- Serve OpenAPI in `Development` **and** `UAT`.

### ST-02 Release workflows and gate (back end) · [story](../ST-02_Release-workflows.md)
- Three workflows: `deploy-uat.yml` (manual button), changes to `publish.yml` (skip docs-only pushes, refuse an already-released version, tag, create a GitHub Release), and `release-gate.yml` (a check on PRs into `main`).
- **Important:** GitHub only lists a manual workflow once its file is on `main`, and `publish.yml` only runs on `main`. Put the logic in `.github/scripts/` with tests that run locally and in CI. Prove what you can before merge; AC1, AC2 and AC4 run for real after 0.2.0 lands (requirement 7).
- Bootstrap: tag the current production commit `v0.1.0`, and create `CHANGELOG.md` with sections for 0.1.0 and 0.2.0.
- The gate must not block this epic's own PR into `main`. Robert turns on branch protection *after* 0.2.0 ships, using the checklist you write in the ADR and the PR description.
- **Don't change repo settings or branch protection yourself.** Write the checklist; Robert applies it.

### ST-03 UAT stack and homelab handoff (back end) · [story](../ST-03_UAT-stack-and-homelab-handoff.md)
- `deploy/docker-compose.uat.yml` (`name: c1x-uat`): its own app, Postgres, volume, network and `cloudflared`; no host ports; app 512 MB, database 256 MB. Also add `deploy/.env.uat.example`.
- `deploy/HANDOFF-uat.md` is **Phase B** of the homelab work. Robert hands Phase A out early from [homelab-agent.md](homelab-agent.md). Use the same names: `/opt/c1x-uat`, tunnel `c1x-uat`, `UAT_TUNNEL_TOKEN`, `UAT_POSTGRES_PASSWORD`, service token `c1x-qa-agent`. Phase B covers bringing the stack up, the update timer, the reset script with its guard, and the checks.
- No secret values in any committed file.

### ST-04 UAT banner and production version (front end) · [story](../ST-04_Environment-banner.md)
- Call health once on app start.
- Outside production, show a banner `UAT · 0.3.0-rc.2 · a1b2c3d` above the header, with built-at in the tooltip.
- In production, show `v0.2.0` in the footer's small text.
- If the call fails, show nothing and never block the page.
- Use the brand tokens; the banner must look clearly unlike production.

### ST-05 QA agent definition and UAT access (back end) · [story](../ST-05_QA-agent-access.md)
- `.claude/agents/qa.md`: the subagent definition. Give it the tools it needs and nothing more, plus the rules: never edit code or requirements, never print secrets, open one PR into the release branch.
- `tests/Plans.Uat.Tests`: reads `C1X_UAT_URL`, `C1X_UAT_CF_ACCESS_CLIENT_ID`, `C1X_UAT_CF_ACCESS_CLIENT_SECRET` and `C1X_EXPECTED_VERSION`, and sends the Access headers. Exclude it from the normal `dotnet test` run and CI.
- `docs/qa/README.md`: written for Robert, a beginner at this. Cover setting Windows user environment variables, running the checks by hand, and starting the agent.

## When all five are merged into the epic branch
1. Set the epic to `Complete` and open one PR from `epic/EP-Release-Pipeline` into `main`, titled `Release 0.2.0: EP-Release-Pipeline`. List every story and the ST-02 checks still to run after merge.
2. Robert merges it. `publish.yml` should tag `v0.2.0`, push image `0.2.0` and create the GitHub Release.
3. Back-end agent: run the ST-02 checks that wait for `main` (AC1, AC2, AC4), using a throwaway `release/0.0.99` and deleting its tags and images afterwards. Record the results in ST-02's Implementation notes, and fix anything broken through a `fix/` PR.
4. Robert updates [REL-0.2.0](../../releases/REL-0.2.0.md) to `Released`, applies the branch-protection checklist, and continues at BUILD-ORDER R7 (Gate RP-G1).

## Out of scope
- VM, tunnel and Cloudflare changes: the homelab agent does these.
- A database reset endpoint: deliberately none (RP-D19).
- Plan-specific UAT tests.
- Anything in EP-Tote-Wall.

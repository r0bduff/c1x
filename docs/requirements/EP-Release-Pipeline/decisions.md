# EP-Release-Pipeline decisions

Sources: Robert and the code agent's UAT proposal (2026-12-06), Robert's answers the same day (release branches, release numbers on UAT, release tracking, QA agent access, separate UAT stack).
Status: RP-D1 to RP-D21 **Decided** by Robert on 2026-12-06 (Gate RP-G0 passed); changes now go through a CR. RP-D22 decided and RP-D23 proposed on 2026-12-07 (stories into release branches; GitHub board as the tracker); RP-D23 decided on 2026-12-09.

## Release numbering

| ID | Decision | Why | Status |
|---|---|---|---|
| RP-D1 | **Semantic versions `MAJOR.MINOR.PATCH`**, below 1.0 while the site isn't public-ready (`0.MINOR.PATCH`). A release that ships one or more epics bumps **MINOR** (0.2.0 → 0.3.0). A release that only fixes defects bumps **PATCH** (0.3.0 → 0.3.1). | Widely understood, sorts correctly, and the 0.x range says "not finished yet". | Decided |
| RP-D2 | **1.0.0** is the first release in which a member of the public can configure the tote wall on the site, see the 3D model and follow its build guide: the release that ships EP-Builds-and-Guide (with EP-Tote-Wall and EP-Configurator already live). | A clear, user-centred line, not a date. | Decided |
| RP-D3 | **What's live today is 0.1.0** (walking skeleton plus all of EP-Plan-Engine, merged in PRs #14 and #17), tagged after the fact. EP-Release-Pipeline ships as **0.2.0**. **0.3.0** is the first release through UAT: `release/0.3.0` is created right after 0.2.0, its first UAT build proves the pipeline (Gate RP-G1), and it then collects EP-Tote-Wall and EP-Configurator, which release together. Later numbers are assigned when a release is planned, never in advance. | Gives every live build a number from now on without pretending history was numbered. | Decided |
| RP-D4 | **UAT builds are release candidates:** `<version>-rc.<n>`, e.g. `0.3.0-rc.2`, n counting from 1 per release. Redeploying a commit that already has an rc number reuses it. The commit is shown alongside, not inside, the version (`0.3.0-rc.2 · a1b2c3d`). | Every UAT build Robert tests has its own name, so a defect can say exactly where it was found. | Decided |
| RP-D5 | **One place holds the version:** `<VersionPrefix>` in `Directory.Build.props`. It is set when a release branch is created and never edited elsewhere. The Angular app reads the version from the API, not from its own file. | One source can't disagree with itself. | Decided |
| RP-D6 | **Git tags** mark every build that left CI: `v0.3.0-rc.2` on each UAT deploy, `v0.3.0` on `main` when released. Tags are never moved or deleted (sole exception: the throwaway `release/0.0.99` test tags and images in ST-02.AC1). Image tags match: `0.3.0-rc.2` and `uat` for UAT; `0.3.0`, `main` and `sha-<short>` for production. | Any running build traces back to exact code; rollbacks pin a version, not a hash. | Decided |

## Branches and flow

| ID | Decision | Why | Status |
|---|---|---|---|
| RP-D7 | **Release branches:** `release/<version>` is created from `main` when a release is planned. Epic branches merge into it when their stories are Done; nothing else does except defect fixes. | Robert, 2026-12-06: everything is checked into release branches. Lets epics that ship together (Tote-Wall + Configurator) be tested together. | Decided; epic branches dropped from 0.3.0 by RP-D22 |
| RP-D8 | **Defects found in UAT** are fixed on `fix/DF-NNN` from the release branch, PR back into it, then redeployed as the next rc. **Defects found live** get a patch release: `release/0.3.1` from `main`, same UAT route. Nothing reaches `main` except through a release branch. | One path to production, always through UAT. | Decided |
| RP-D9 | **Release gate (automated):** a PR into `main` passes only if it comes from `release/*`; the branch is up to date with `main`; `VersionPrefix` matches the branch name; its head commit carries an rc tag (it was deployed to UAT); `CHANGELOG.md` has a section for the version; and the release record says `Approved`. Branch protection on `main` requires this check. | What was tested is exactly what ships. Robert's merge is the human sign-off. | Decided |
| RP-D22 | **From 0.3.0, stories go straight into the release branch; no epic branches.** Each story or CR is marked for a release; its branch `story/<EP-Name>/<ST-NN>` is cut from `release/<version>` and its PR goes back into it. Robert merges; that merge goes to UAT as the next rc (RP-D23) and the card moves to **In UAT**. Robert tests and iterates in UAT (fixes are new cards through the same route); when he's happy the release merges to `main` and its cards move to **Done**. An epic is a parent card on the board, not a branch. Amends RP-D7 (epic branches) and RP-D8 (UAT defects use the same story route, `fix/DF-NNN`). | Robert, 2026-12-07: "Stories get marked for a release. I merge the PR into the release branch … the UAT deploy runs, and the card goes to In UAT." Each story reaches UAT as soon as it's done, so testing starts early and an epic isn't held until all its stories finish. | Decided (Robert, 2026-12-07) |
| RP-D23 | **A merge into a release branch deploys it to UAT automatically** as the next rc, then moves the cards for the PRs in that build to **In UAT**; the Deploy to UAT button stays for redeploys. Releasing moves the release's cards to **Done** and closes them. Only one release branch is normally open; if a patch release is open at the same time, its merges wait for the button. Amends RP-D15. Built by [CR-06](CR-06_Merges-deploy-to-UAT-and-move-cards.md). | Follows from RP-D22: "each merge becomes a new UAT build". GitHub's built-in board automation can't do this, because a merge into a non-default branch doesn't close or move issues. | Decided (Robert, 2026-12-09: "It formalizes what we've already been doing") |
| RP-D10 | **Docs-only pushes don't deploy.** Changes only under `docs/`, `prototypes/` or to `*.md` files may go straight to `main` and do not build, tag or deploy. Any other change to `main` must carry a version that isn't released yet, or the publish run fails without deploying. | Robert keeps pushing requirements straight to `main`; app changes can't sneak past a release. | Decided |

## Release tracking

| ID | Decision | Why | Status |
|---|---|---|---|
| RP-D11 | **A release record per release:** `docs/requirements/releases/REL-<version>.md`, with status, scope (epics, CRs, defect fixes), each UAT build tested and its result, defects found, Robert's sign-off and the release date. Status lives only there. | Robert, 2026-12-06: releases must be tracked. Same "status lives in one place" rule as epics. | Decided |
| RP-D12 | **`CHANGELOG.md`** at the repo root: one short user-facing section per released version, newest first, written on the release branch before release. The publish run copies the section into a GitHub Release. | A readable history for users and the portfolio; the record holds the process detail. | Decided |
| RP-D13 | **Release statuses:** `Planned` → `In UAT` → `Approved` → `Released`, or `Cancelled`. Epics get a release field; an epic is `Released` when its release is. | Matches how the work actually moves. | Decided |

## UAT environment

| ID | Decision | Why | Status |
|---|---|---|---|
| RP-D14 | **UAT at `c1x-uat.duffhome.net`**, a second stack on the same VM: image tag `uat`, `ASPNETCORE_ENVIRONMENT=UAT`, its own database seeded by migrations only, never production data. | Agreed in the proposal; costs nothing extra to host. | Decided |
| RP-D15 | **Deploy is a button:** a manually started GitHub Actions run on a `release/*` branch. One release is in UAT at a time; a new deploy replaces it. The VM's existing 5-minute update picks it up. | Auto-deploy would let two branches overwrite each other. | Decided; amended by RP-D23 (auto-deploy on merge, one release branch at a time) |
| RP-D16 | **UAT is fully separate from production:** its own compose project, network, database volume and tunnel connector. Nothing in the UAT stack can reach the production database, even by mistake. | Robert agreed (2026-12-06). | Decided |
| RP-D17 | **UAT is private:** Cloudflare Access in front of the whole hostname. Robert signs in with an emailed one-time code; agents use a Cloudflare Access **service token** (client id + secret sent as headers). | Unreleased work stays private though the repo is public; agents can't do email codes. | Decided |
| RP-D18 | **UAT shows its build** on every page (a UAT banner with version and commit) and in `GET /api/v1/health`. Production shows only its version, small, in the footer. UAT also serves the OpenAPI document. | Robert, 2026-12-06: UAT must show its release number. Testers and agents need the API description. | Decided |
| RP-D19 | **Resetting the UAT database** is a documented command on the VM, run by Robert. The app gets no reset endpoint. | A reset endpoint is one misconfiguration away from wiping production. | Decided |

## QA agent

| ID | Decision | Why | Status |
|---|---|---|---|
| RP-D20 | **The QA agent is a Claude Code subagent** defined in the repo (`.claude/agents/qa.md`), run from Robert's machine. It reads requirements, golden cases and the release record; tests the build in UAT; records results in the release record; logs defects as `DF-NNN` files. It changes no code, requirements, decisions or expected values, and opens a PR into the release branch for its writes. | Robert, 2026-12-06: needs a QA agent with access to everything set up here. A repo-defined agent is versioned and reviewable like everything else. | Decided |
| RP-D21 | **QA agent secrets live only on Robert's machine**, as user environment variables `C1X_UAT_URL`, `C1X_UAT_CF_ACCESS_CLIENT_ID`, `C1X_UAT_CF_ACCESS_CLIENT_SECRET`. Never in the repo, GitHub or a log. The QA agent has no access to production beyond what any visitor has. | Least privilege; the repo is public. | Decided |

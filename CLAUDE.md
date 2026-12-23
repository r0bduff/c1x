# C1X (Cut Once) — Parametric Woodworking Plan Configurator

**Brand:** Cut Once, short form **C1X**. Named after the tender that ferries out to Robert's dad's boat, *Measure Twice* (M2X). Design system: see `docs/design/` (start with `README.md`, then `SPEC.md`); from 0.5.0, pages are built from the revised boards in `docs/design/revised/` and the design system in `docs/design/system/` (SS-D19). Saw-blade "Cut Once" logo top-left in the site header, C1X banner in the footer and as the favicon. Orange #F47A3C on off-white #FBFBF8, charcoal plan folders, pill-rounded controls, a drafting-grid home opener. Always use the tokens in `docs/design/brand/c1x-tokens.css` (copied to `web/src/styles/`).

Live at **www.cutonce.build** (UAT: `c1x-uat.duffhome.net`). Every page carries the Umami stats tag (agent rule 11). A user picks a plan (v1: a 27-gallon tote storage wall), adjusts parameters within limits, sees a live 3D model, and downloads a cut list / shopping list / instructions. Goals: simple, straightforward adjustment and design. Later: more plans, PDF export, possible monetization.

---

## 1. How we work together (READ FIRST)

Robert is a Lead Business Analyst with a CS degree, strongest in C# and database design, newer to APIs, endpoints, and front-end (Angular). His team uses C# + Angular. **Requirements are his specialty, and they drive this project:** Robert writes the requirements, Claude Code agents build to them, and Robert monitors, reviews, and learns how the pieces fit. He's most interested in the back end and may pair-write code there with an agent when he wants to.

### Roles
- **Robert:** product owner and BA. Brings context, discusses features against the design artifacts (`docs/design/`), approves requirements, reviews PRs, logs defects, decides when an epic ships.
- **Requirements Claude:** turns those discussions into epics, stories, change requests, golden cases and decision logs (§1a). Challenges gaps and edge cases; an agent can't ask mid-build, so ambiguity is resolved before handoff.
- **Back-end agent:** `Plans.Core`, `Plans.Data`, `Plans.Api`, xUnit tests. Golden cases are loaded into tests as the acceptance check.
- **Front-end agent:** `web/` (Angular), built against `docs/design/SPEC.md`, the mockups and the brand tokens.
- **QA agent:** `.claude/agents/qa.md` (EP-Release-Pipeline/ST-05). Checks a release candidate in UAT against its stories' acceptance criteria and golden cases when Robert can't, records results in the release record and logs defects. Never edits code or requirements.
- **When pairing on the back end:** say which project/folder/file code belongs in and why; explain the *why* in reviews; hint in escalating steps (concept → docs pointer → pseudocode → code) unless Robert asks for the code.
- **Always:** concise and practical. Robert values accuracy over agreeableness — push back when something is wrong, including Robert's ideas.

### 1a. Requirements system (`docs/requirements/`)

```
docs/requirements/
├─ README.md                      # templates, status definitions, ID conventions
├─ defects/
│  └─ DF-001_Short-name.md        # one site-wide defect log
└─ EP-Tote-Wall/                  # one folder per epic
   ├─ epic.md                     # scope, goals/non-goals, story list, release status
   ├─ ST-01_Name-of-story.md
   ├─ ST-02_Name-of-story.md
   ├─ CR-03_Change-request.md
   ├─ golden-cases.json           # inputs → exact expected outputs, each case has an ID
   └─ decisions.md                # why things are the way they are
```

- **Epic** (`EP-<Name>`): a folder; the unit of release. The feature goes live only when every story in it is done.
- **Story** (`ST-NN_<Name>`): the unit of handoff. Tagged for one agent (back end or front end); delivered as one PR. Acceptance criteria are numbered inside it (`ST-02.AC3`) and reference golden-case IDs.
- **Change request** (`CR-NN_<Name>`): a story that modifies earlier work. Names the story it changes (`→ ST-02`) and what's different, so the agent modifies existing code rather than starting fresh.
- **Numbering:** stories and change requests share one sequence per epic. Outside its epic, qualify the ID: `EP-Tote-Wall/ST-01`.
- **Defect** (`DF-NNN_<Name>`): site-wide sequence in `defects/`. Records found-in (`EP-…/ST-…`), severity, repro steps, expected vs actual, and the golden case that should have caught it. Every fix adds a golden case that would have caught it.
- **Board:** the GitHub Project board is the reference point for status, for Robert and every agent (Backlog → Ready → In Progress → In Review → In UAT → Done). Specs stay in `docs/requirements/`; cards link to them.
- **Branching (from 0.3.0, RP-D22):** no epic branches. Each story is marked for a release; its branch comes off `release/<version>` and its PR goes back in. Once CR-06 ships, each merge deploys to UAT (`c1x-uat.duffhome.net`) as the next rc and the card moves to In UAT; until then, press *Deploy to UAT* after merging. Robert tests and iterates there; when happy, the release merges to `main` (which deploys the live site) and its cards move to Done. Defects found in UAT are fixed on `fix/DF-NNN` into the release branch; live defects get a patch release. App code never reaches `main` any other way. Requirement and ADR changes go through a PR into the open release too (Robert, 2026-12-07); other docs-only changes may go straight to `main`.
- **Releases:** versions `0.MINOR.PATCH` until 1.0, UAT builds `-rc.<n>`; one record per release in `docs/requirements/releases/` (start with its README).
- **Epic types:** *platform epics* build shared machinery (EP-Plan-Engine, EP-Release-Pipeline, EP-Model-Viewer, EP-Configurator, EP-Builds-and-Guide, EP-Cut-Optimizer); *plan epics* build one plan (EP-Tote-Wall). A plan's later changes are CRs or a new epic.
- **What to build next:** `docs/requirements/BUILD-ORDER.md`. Conventions, templates and agent rules: `docs/requirements/README.md`. Platform design: `docs/superpowers/specs/2026-12-06-plan-engine-design.md`.

### Per-story workflow
1. **Context + discussion** — Robert provides context; we discuss against the design artifacts.
2. **Write the story** — acceptance criteria, golden cases, decisions logged, opened as a requirements PR into the open release. The approver's approval or yes on that PR is the approval (the approver is Robert today, or whoever Robert names, a person or an agent): it merges and its cards go straight to Ready in their planned release (Robert, 2026-12-22). Every card carries a release.
3. **Build** — the tagged agent claims the card, builds on a branch off the release branch and opens a PR into it (In Review).
4. **Review** — a fresh agent checks the PR against the ACs; CI green, golden-case tests pass. Story Stick (`docs/story-stick/`) runs build and review as a loop.
5. **Merge and test** — the review agent merges into the release branch (Robert, 2026-12-07); it deploys to UAT (In UAT). Robert tests there. When the release is right, it merges to `main` (Done).
6. **ADR** if a significant architectural decision was made (`docs/adr/`).

---

## 2. Stack

| Layer | Choice |
|---|---|
| API | ASP.NET Core Web API (current LTS .NET), **controller-based** (mirrors enterprise codebases) |
| Data | EF Core + PostgreSQL (Npgsql) |
| Tests | xUnit |
| Front-end | Angular (current), TypeScript, reactive forms, three.js for 3D |
| API docs/client | Built-in OpenAPI document; generated TypeScript client for Angular (NSwag or openapi-typescript) |
| PDF (later) | QuestPDF (community license OK at this scale; re-check terms before monetizing) |
| Hosting | Docker Compose on a dedicated Proxmox VM, exposed only via its own Cloudflare Tunnel |
| CI/CD | GitHub Actions builds/tests/publishes images to GHCR; the VM **pulls** updates (nothing inbound) |
| Editor | VS Code |

---

## 3. Solution layout

```
c1x/                     # repo name
├─ CLAUDE.md
├─ Plans.sln
├─ src/
│  ├─ Plans.Core/        # Domain: plan generators, Part model, units, validation. NO web/EF dependencies.
│  ├─ Plans.Data/        # EF Core DbContext, entities (catalog: totes, lumber), migrations
│  └─ Plans.Api/         # Controllers, DTOs, DI wiring, serves the built Angular app from wwwroot
├─ tests/
│  └─ Plans.Core.Tests/  # xUnit tests for the engine (golden cases, validation, rounding)
├─ web/                  # Angular app (built output copied into Plans.Api/wwwroot at image build)
├─ deploy/
│  ├─ Dockerfile         # multi-stage: build Angular + publish .NET → single runtime image
│  └─ docker-compose.yml # app + db + cloudflared (reference; homelab owns the live copy)
├─ docs/
│  ├─ adr/               # Architecture Decision Records
│  └─ requirements/      # epics, stories, change requests, defects (see §1a)
└─ .github/workflows/    # CI (PRs) and publish (main)
```

**Dependency direction:** `Api → Core`, `Api → Data`, `Data → Core` (if needed). `Core` depends on nothing. If Core ever needs to reference ASP.NET or EF, the code is in the wrong layer.

---

## 4. Foundational decisions (seed ADRs — first task: split these into `docs/adr/0001-*.md` etc.)

1. **Single Part model drives everything.** Each generator outputs a list of `Part`s (id, name, stock type, length/width/thickness, position, rotation, assembly step). The 3D viewer, cut list, shopping list, PDF, and instructions are all derived from it. The viewer is generic: a new plan needs **zero front-end changes**.
2. **Plans are versioned C# classes behind an interface** (e.g. `IPlanGenerator`), each declaring its parameter schema (name, type, min, max, default, unit) and generating parts. IDs like `tote-wall@1`. A saved/purchased config always regenerates identically.
3. **Units:** internal = decimal inches (`decimal`, not `double`). Format to fractions only at display, nearest 1/16". One tested formatting/rounding utility.
4. **Coordinates (match three.js):** Y up. Origin = floor at the back-left corner. X runs along the wall to the right; Z points out from the wall into the room. No axis conversion anywhere.
5. **Reference data in DB, rules in code.** Tote models, actual lumber dimensions (2x4 = 1.5" × 3.5"), stock lengths, later prices → tables. How to build things → C#.
6. **Stateless configure; config lives in the URL.** `POST /api/v1/plans/{id}/configure` computes and returns, stores nothing. Page URL carries params (`/tote-wall?bays=5&rows=5`) → shareable links without accounts.
7. **Validation returns results, not exceptions.** Engine returns errors (blocking) and warnings (advisory) as data. Server is authoritative; the form uses schema min/max for UX.
8. **Versioned API + OpenAPI + generated TS client** so C# and TypeScript types can't drift.
9. **Core has no web/EF dependencies** (testable, reusable by a future PDF worker).
10. **PDF export is its own endpoint** — the natural future paywall seam.
11. **Hosting:** containerized, stateless app, config via environment variables; dedicated VM, its own Cloudflare Tunnel (cloudflared in the compose stack), Proxmox firewall blocks the VM from the LAN; deploy by pull. Hosting is swappable (cloud later) without code changes.

**Amended by the plan engine design** (`docs/superpowers/specs/2026-12-06-plan-engine-design.md` §7, which wins where they differ): #1 parts gain part numbers, role, axis-aligned orientation (no free rotation), cuts, display hints and step links; #6 generated plans are also saved as build records with short ids; #10 the interactive guide is the product; the PDF is built on the server and ships in 1.0 as the print pack (Robert, 2026-12-14).

**Deferred on purpose:** accounts/auth and saved build records (after 1.0), the full cut optimizer (after 1.0; simple board and sheet layouts come in 0.5.0), obstacles (ducts/posts), metric display. Payments (Stripe, 0.7.0) and the 13 paid plans are planned for 1.0.

---

## 5. Core model sketch (shapes only — stories define the details)

Built and in `Plans.Core`: see EP-Plan-Engine ST-03 (result model), ST-04 (inputs) and ST-05 (plan contract). The code and those stories are the source of truth.

---

## 6. Plan #1: Tote Wall (`tote-wall@1`)

Grew out of Robert's real basement build (tote measurements below); redesigned 2026-12-06 as a **free-standing** rack (`prototypes/tote-wall-model/`). The full design and golden cases live in `docs/requirements/EP-Tote-Wall/`; they win over this summary.

A 2x4 rack for 27-gal totes (Greenmade, Costco) that slide in on ripped rails; free-standing with a back brace (default) or screwed to the wall. Default build TW-GC-01: 4 bays × 5 rows, 91½" wide, 84½" tall, all from 8 ft boards. Design, formulas, limits and golden cases: `docs/requirements/EP-Tote-Wall/` (`decisions.md`, `golden-cases.json`). Read them only for a tote wall story.

---

## 7. Deployment contract (shared with homelab infra)

One app image on GHCR, port 8080, health `GET /api/v1/health`, Postgres never published, no self-hosted runners, GitHub spending limit $0. Full contract (tags, UAT stack, env, workflows): [`docs/deployment.md`](docs/deployment.md). Read it only when a story touches Docker, CI/CD or hosting.

---

## 8. Milestones

- **M0 — Walking skeleton:** done (solution, health endpoint, Angular placeholder, Docker, CI/publish, live site).
- **From here, work is organised as epics.** The ordered list is `docs/requirements/BUILD-ORDER.md`: EP-Plan-Engine and EP-Release-Pipeline → EP-Tote-Wall + EP-Model-Viewer (0.3.0) → plan page, site frame and new Home (0.4.0) → cut lists, build steps and the server lock (0.5.0) → build guide (0.6.0) → payments (0.7.0) → paid plans (0.5.0–0.9.0, hidden until launch) → launch content and 1.0.0 with all 14 plans → after 1.0 (build records, bundles, full cut optimizer).

---

## 9. Context for Claude
- Robert also plans a personal portfolio/about-me site; this project will be a featured demo. Write ADRs and requirements docs cleanly — they're portfolio material showing requirements → tested code.
- Robert runs Proxmox at home and already uses Cloudflare Tunnels; a separate homelab agent handles infrastructure.

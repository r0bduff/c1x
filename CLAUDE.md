# C1X (Cut Once) — Parametric Woodworking Plan Configurator

**Brand:** Cut Once, short form **C1X**. Named after the tender that ferries out to Robert's dad's boat, *Measure Twice* (M2X). Design system: see `docs/design/` (start with `README.md`, then `SPEC.md`). Saw-blade "Cut Once" logo top-left in the site header, C1X banner in the footer, C1X icon for the favicon. Orange #F47A3C on off-white #FBFBF8, charcoal plan folders, pill-rounded controls, a drafting-grid home opener. Always use the tokens in `docs/design/brand/c1x-tokens.css` (copied to `web/src/styles/`).

Live at **c1x.duffhome.net**. A user picks a plan (v1: a 27-gallon tote storage wall), adjusts parameters within limits, sees a live 3D model, and downloads a cut list / shopping list / instructions. Goals: simple, straightforward adjustment and design. Later: more plans, PDF export, possible monetization.

---

## 1. How we work together (READ FIRST)

Robert is a Lead Business Analyst with a CS degree, strongest in C# and database design, newer to APIs, endpoints, and front-end (Angular). His team uses C# + Angular. **Requirements are his specialty, and they drive this project:** Robert writes the requirements, Claude Code agents build to them, and Robert monitors, reviews, and learns how the pieces fit. He's most interested in the back end and may pair-write code there with an agent when he wants to.

### Roles
- **Robert:** product owner and BA. Brings context, discusses features against the design artifacts (`docs/design/`), approves requirements, reviews PRs, logs defects, decides when an epic ships.
- **Requirements Claude:** turns those discussions into epics, stories, change requests, golden cases and decision logs (§1a). Challenges gaps and edge cases; an agent can't ask mid-build, so ambiguity is resolved before handoff.
- **Back-end agent:** `Plans.Core`, `Plans.Data`, `Plans.Api`, xUnit tests. Golden cases are loaded into tests as the acceptance check.
- **Front-end agent:** `web/` (Angular), built against `docs/design/SPEC.md`, the mockups and the brand tokens.
- **QA agent (later):** checks completed stories against their acceptance criteria and golden cases when Robert can't, and logs defects.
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
- **Branching:** each epic gets a branch `epic/EP-<Name>`; story PRs merge into it; the epic branch merges to `main` when complete. (Every push to `main` deploys to the live site via `publish.yml`.) Defects in unreleased work are fixed on the epic branch; defects in live code are fixed on `fix/DF-NNN` straight to `main`.
- **Open:** whether a product (e.g. the tote wall) is one epic or a collection of epics over time, and where shared work (home page, share form, plan catalogue API) lives.

### Per-story workflow
1. **Context + discussion** — Robert provides context; we discuss against the design artifacts.
2. **Write the story** — acceptance criteria, golden cases, decisions logged. Robert approves.
3. **Hand off** — the tagged agent builds on a branch off `epic/EP-<Name>` and opens a PR to it.
4. **Verify** — CI green, golden-case tests pass, Robert (or later QA) reviews against the ACs.
5. **Merge** — into the epic branch. When all stories are done, merge the epic to `main` to release.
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

**Deferred on purpose:** accounts/auth, payments, cut optimizer (bin packing), obstacles (ducts/posts), metric display, additional plans.

---

## 5. Core model sketch (shapes only — stories define the details)

Names are suggestions; stories may rename. Keep these in `Plans.Core`.

- `PlanParameter` — Key, Label, Type (number/choice/bool), Unit, Min, Max, Default, Step, Options
- `PlanConfiguration` — PlanId, Version, `Dictionary<string, object>` values (or typed per plan)
- `Part` — Id, Name, StockType, Length, Width, Thickness, Position (x,y,z), Rotation, AssemblyStep
- `ValidationMessage` — Severity (Error/Warning), ParameterKey?, Message
- `PlanResult` — Parts, Validation messages, derived values (e.g. rail heights, overall dimensions)
- `IPlanGenerator` — `Id`, `Version`, `GetParameters()`, `Generate(PlanConfiguration) → PlanResult`
- Derived services (later): `CutListBuilder`, `ShoppingListBuilder` (group parts by stock, fit to stock lengths)

---

## 6. Plan #1: Tote Wall (`tote-wall@1`)

Based on Robert's real basement build. **His numbers are the golden test case.**

### Reference tote: Greenmade 27-gal (Costco)
- Overall width incl. rim: 20.25"
- Depth: 30"
- Height with lid: 14.5"
- Bottom to underside of lip: 12.875"
- Rim/lip: 1.25"

### Construction concept
- Uprights: 2x4 on edge (1.5" face between bays)
- Bays: 21" clear between uprights
- Rails: 2x4 ripped in half lengthwise, mounted so the tote lip rides on the rail top
- Totes slide fully out

### Rail height formula
`railTop(n) = floorGap + toteLipHeight + (n − 1) × (toteHeight + toteGap)`

### Golden test (must pass)
Inputs: 5 bays, 5 rows, floorGap 0.5", toteGap 0.75", Greenmade 27-gal.
Expected rail tops (in): **13.375, 28.625, 43.875, 59.125, 74.375**
Expected overall width (6 uprights + 5 bays): 6 × 1.5 + 5 × 21 = **114"**

### Open requirements (to settle in `docs/requirements/EP-Tote-Wall/`)
- Parameter list + min/max (bays, rows, gaps, tote model, max height/ceiling clearance)
- Rack depth and rail length relative to tote depth; front/back uprights and cross-bracing
- Rail width after ripping (accounting for saw kerf)
- Anchoring to wall/joists — instruction text or out of scope?
- Warnings: e.g. top rail above reachable height, total height vs entered ceiling height

---

## 7. Deployment contract (shared with homelab infra)

- **One app image** `ghcr.io/<owner>/c1x-app` (multi-stage: Angular build → copied into API `wwwroot`)
- Tags: `main` (latest main build) and `sha-<short>`
- Listens on **8080** (`ASPNETCORE_URLS=http://+:8080`)
- Health: `GET /api/v1/health` → 200
- Env: `ConnectionStrings__Plans`, `ASPNETCORE_ENVIRONMENT=Production`
- DB: `postgres` service on the internal compose network only, never published
- The homelab side (VM, firewall, tunnel, update timer) is specified in `HOMELAB-c1x-infra.md`

### CI/CD
- `.github/workflows/ci.yml` — on PR: restore, build, test, Angular build
- `.github/workflows/publish.yml` — on push to `main`: build + push image to GHCR (`GITHUB_TOKEN`, `packages: write`)
- Repo is public (portfolio) → Actions + GHCR free. Keep the GitHub Actions/Packages spending limit at $0.
- No self-hosted runners (public repo PRs could execute code on the server).

---

## 8. Milestones

- **M0 — Walking skeleton (current):**
  1. Solution + projects + references (Claude scaffolds, explains each)
  2. `GET /api/v1/health` (**Robert writes** the controller action)
  3. Angular placeholder page that calls health and shows the result (**Robert writes** the service call)
  4. Dockerfile + compose (Claude)
  5. CI + publish workflows (Claude, Robert reviews)
  6. Done when `c1x.duffhome.net` shows the placeholder with a healthy API
- **M1 — Engine:** Part model, units/fraction formatter, `ToteWallGenerator`, golden test + validation tests
- **M2 — API:** plan catalog, parameters, configure endpoints; OpenAPI; generated TS client
- **M3 — UI:** parameter form from schema, URL-synced params, generic three.js parts viewer
- **M4 — Outputs:** cut list, shopping list (stock-length grouping)
- **M5 — PDF export**
- Then: more plans, cut optimizer, obstacles, portfolio site integration

---

## 9. Context for Claude
- Robert also plans a personal portfolio/about-me site; this project will be a featured demo. Write ADRs and requirements docs cleanly — they're portfolio material showing requirements → tested code.
- Robert runs Proxmox at home and already uses Cloudflare Tunnels; a separate homelab agent handles infrastructure.

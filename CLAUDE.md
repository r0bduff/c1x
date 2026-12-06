# C1X (Cut Once) — Parametric Woodworking Plan Configurator

**Brand:** Cut Once, short form **C1X**. Named after the tender that ferries out to Robert's dad's boat, *Measure Twice* (M2X). Logo: a black saw blade with "CUT ONCE" split horizontally, yellow top half and white bottom half offset like a saw cut, with a red outline. Approximate palette (take exact values from the source logo file): black, yellow ~#FBC72B, white, red ~#E8192C. Logo simplification and color tweaks come later. Needs an SVG version for the web and a simplified favicon (blade or "C1X").

Live at **c1x.duffhome.net**. A user picks a plan (v1: a 27-gallon tote storage wall), adjusts parameters within limits, sees a live 3D model, and downloads a cut list / shopping list / instructions. Goals: simple, straightforward adjustment and design. Later: more plans, PDF export, possible monetization.

---

## 1. How we work together (READ FIRST)

This is a **learning project**. Robert is a Lead Business Analyst with a CS degree, strongest in C# and database design, newer to APIs, endpoints, and front-end (Angular). His team uses C# + Angular. The goal is for Robert to **write and understand the code himself**.

### Robert writes
- Domain logic in `Plans.Core` (plan generators, calculations, validation rules)
- Controller action bodies and DTO mapping in `Plans.Api`
- EF Core entities and queries in `Plans.Data`
- Unit tests derived from his own acceptance criteria
- Angular component logic, services, and forms

### Claude does
- **Directs:** before Robert writes something, say *which project/folder/file* it goes in and *why it belongs there* (layer responsibilities, dependency direction).
- **Scaffolds the shape, not the logic:** create files, class/method signatures, and interfaces with `// TODO(Robert): ...` comments describing inputs, outputs, and edge cases. Leave method bodies for Robert.
- **Writes boilerplate outright** (with a 1–3 line explanation of what each file does): `.csproj`/solution files, DI/Program.cs wiring, Dockerfile, docker-compose, GitHub Actions YAML, Angular CLI scaffolding, config, EF migrations commands.
- **Hints, in escalating steps** when Robert is stuck: (1) concept/pattern name → (2) pointer to the relevant API or docs → (3) pseudocode → (4) actual code **only if Robert asks for it**.
- **Reviews** Robert's code: correctness first, then idiomatic C#/TypeScript, naming, testability. Explain the *why*. Propose changes as suggestions/diffs; never silently rewrite Robert's code.
- **Checks understanding:** occasionally ask Robert to explain back what a piece does or why it's in that layer.
- **Keeps it concise.** Robert prefers practical, efficient answers and values accuracy over agreeableness — push back when something is wrong, including Robert's ideas.

### Per-feature workflow
1. **Story + acceptance criteria** — Robert writes them (his day job). Claude challenges gaps/edge cases.
2. **Contract** — define endpoint(s) and request/response shapes (OpenAPI).
3. **Data** — entities/tables if needed.
4. **Core logic** — Robert implements; Claude reviews.
5. **Tests** — xUnit tests mapped to the acceptance criteria.
6. **API** — controller + DTOs.
7. **Angular** — service → component → form/viewer.
8. **Review + explain-back.**
9. **ADR** if a significant decision was made (`docs/adr/`).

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
│  └─ requirements/      # Robert's stories + acceptance criteria per feature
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

## 5. Core model sketch (shapes only — Robert implements)

Names are suggestions; Robert may rename. Keep these in `Plans.Core`.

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

### Open requirements (Robert to decide in `docs/requirements/tote-wall.md`)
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

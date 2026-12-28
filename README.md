<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/design/brand/logos/cut-once-logo-on-dark.svg">
    <img src="docs/design/brand/logos/cut-once-logo.svg" alt="Cut Once" width="360">
  </picture>
</p>

<p align="center"><strong>Woodworking plans you can resize, with a live 3D preview.</strong><br>
<a href="https://www.cutonce.build">www.cutonce.build</a></p>

# C1X (Cut Once)

C1X is a parametric woodworking plan configurator. You pick a plan, set it to your space, watch a
3D model follow your numbers, and leave with everything you need to build it: a shopping list, a cut
list and step-by-step instructions drawn for your size. The first plan, a free-standing 2x4 storage
wall for 27-gallon totes, is free at any size.

## What you can do

**Size it**
- Set bays, rows, gap, mounting and tote (Greenmade, HDX, Project Source Commander, Member's Mark,
  or your own measurements), or start from a common size.
- Give a maximum height or width. Sizes read like a tape measure, and you can type fractions.
- Get told what won't work, and why, before you buy any wood.
- Copy the page's address to share your exact build.

**See it**
- A live 3D model with its measurements, which you can turn and zoom.
- An exploded view, a lettered "how it goes together" drawing and **Watch it build**.

**Buy and cut**
- A shopping list split into lumber and hardware, with Home Depot or Lowe's links and price
  estimates you can change.
- A cut list with a letter for every part, and a diagram of how to cut each board or sheet.

**Build it**
- A checklist of what to have on hand, then one drawn step at a time: what gets added, which way it
  goes in, and where to measure, cut and screw.
- Ticked steps are remembered, and the guide prints.

**Keep it**
- A PDF of your size, downloaded or emailed.
- My plans lists your builds and how far along each one is. An emailed link opens them on another
  device, with no account or password.

### Built, not on sale yet

These are in the code and tested in the private test environment, and switched off on the live site
until launch:

- **Power tool shelf**, **file cabinet workbench** and **cold frame raised bed**, the first paid plans.
- **Buying:** a cart and Stripe checkout for several plans at once, unlocked by an emailed link.
- **Show us your build:** send photos of a finished build and get a 50% off code.
- **New project discount:** half off a plan that hasn't been built yet.

## Where it stands

The live site runs the latest release. Each release is planned, built and tested in a private test
environment (UAT) before it goes live. What each one changed is in the [CHANGELOG](CHANGELOG.md),
the details are in the [release records](docs/requirements/releases/), and what's next is in
[BUILD-ORDER.md](docs/requirements/BUILD-ORDER.md). The goal for 1.0 is 14 plans.

## How it works

- **One part list drives everything.** Each plan is a versioned C# generator (for example
  `tote-wall@2`) that turns your settings into a list of parts (name, stock, size, position) and the
  steps that assemble them. The 3D model, cut list, shopping list, PDF and build guide all come from
  that answer.
- **The server owns the math.** Sizes are `decimal` inches, shown as fractions to the nearest 1/16"
  only at display. Validation comes back as errors and warnings, not exceptions.
- **Your settings live in the URL.** Configuring stores nothing, so a link shares an exact build.
  A build is saved only when you give your email.
- **Reference data in the database, rules in code.** Tote models and real lumber sizes (a 2x4 is
  1½" × 3½") are tables; how to build things is C#.

The reasoning is in the foundational decisions in [CLAUDE.md](CLAUDE.md) (section 4), the
[ADRs](docs/adr/) and the [plan engine design](docs/superpowers/specs/2026-12-06-plan-engine-design.md).

## Stack

| Layer | Choice |
|---|---|
| API | ASP.NET Core Web API on .NET 10, controller-based, with an OpenAPI document |
| Data | EF Core + PostgreSQL |
| Front end | Angular, TypeScript, three.js for 3D |
| Tests | xUnit (engine, API, data, UAT smoke checks), Angular unit tests, Playwright browser tests at phone and desktop size |
| Hosting | One Docker image on a homelab Proxmox VM, reached only through a Cloudflare Tunnel |
| CI/CD | GitHub Actions builds, tests and publishes the image to GHCR; the server pulls updates |

## Repository layout

```
src/
  Plans.Core/        Plan engine: generators, part model, units, validation. No web or database code.
  Plans.Data/        EF Core context, reference data (totes, lumber), migrations
  Plans.Api/         Controllers and DTOs; also serves the built Angular app
tests/
  Plans.Core.Tests/  Engine tests, including the golden cases from the requirements
  Plans.Api.Tests/   Endpoint tests
  Plans.Data.Tests/  Database tests (run against a real Postgres in Docker)
  Plans.Uat.Tests/   Smoke checks run against the UAT site (not part of the solution build)
web/                 Angular app
deploy/              Dockerfile and Compose files (local, UAT, production reference)
docs/                Requirements, ADRs, design system, deployment, QA, agent workflow
.claude/             Story Stick: the agents' skills, the build/review loop and its settings
.github/             CI, the release gate, Deploy to UAT and Publish workflows
```

Dependencies point one way: `Api → Core`, `Api → Data`, `Data → Core`. `Plans.Core` depends on nothing.

## Running it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download), [Node.js](https://nodejs.org/)
and [Docker](https://www.docker.com/). First copy `deploy/.env.example` to `deploy/.env`; its
local password already matches the API's development settings.

**Whole site in Docker** (built from source, on http://localhost:8080):

```bash
cd deploy
docker compose -f docker-compose.yml -f docker-compose.local.yml up --build app db
```

**For development:** run only the database in Docker, then the API and the Angular dev server.

```bash
cd deploy
docker compose -f docker-compose.yml -f docker-compose.local.yml up -d db
cd ..
dotnet run --project src/Plans.Api     # API on http://localhost:5142; creates and seeds its tables
npm --prefix web ci
npm --prefix web start                 # site on http://localhost:4200, /api proxied to the API
```

**Build and test** (the same checks the build agents run before opening a PR):

```bash
dotnet restore Plans.sln
dotnet build Plans.sln --no-restore -c Release
dotnet test Plans.sln --no-build -c Release   # database tests skip locally if Docker isn't running
npm --prefix web ci
npm --prefix web run build
cd web && npx ng test --watch=false
```

Health check: `GET /api/v1/health`.

## How work gets done

Requirements drive the code. The product owner writes and approves them, and Claude Code agents
build to them through a workflow called **Story Stick**, built here first and kept as a kit for
future projects.

1. **Write it.** The owner and a requirements agent turn an idea or bug into a story with numbered
   acceptance criteria and golden cases (exact inputs and expected outputs that tests load).
2. **Approve it.** The owner reads the requirements pull request. Once approved, it merges and its
   card is Ready on the GitHub Project board.
3. **Build it.** A builder agent takes the card and opens a pull request into the release branch.
4. **Review it.** A different agent checks it against the acceptance criteria, then merges it once
   CI passes, or sends it back.
5. **Test it.** Each merge deploys to UAT as a new release candidate. The owner tests it there, and
   problems go back on the board as defects.
6. **Ship it.** The owner approves a candidate and merges the release into `main`, which publishes
   it to the live site.

```mermaid
flowchart LR
  write([1. Write]) --> approve([2. Approve]) --> build[3. Build] --> review[4. Review] --> test([5. Test in UAT]) --> ship([6. Ship])
  review -. sent back .-> build
  test -. defect .-> build
  classDef you fill:#e1f5ee,stroke:#0f6e56,color:#1a1a1a
  classDef agent fill:#eeedfe,stroke:#534ab7,color:#1a1a1a
  class write,approve,test,ship you
  class build,review agent
```

Green steps are the owner's, purple ones are the agents'. Every skill, script and workflow behind
them is drawn in [workflow.html](docs/story-stick/workflow.html) (download and open it in a browser)
and described in [workflow.md](docs/story-stick/workflow.md).

## Docs

| Read | For |
|---|---|
| [docs/requirements/](docs/requirements/README.md) | Epics, stories, IDs, statuses, templates and agent rules |
| [BUILD-ORDER.md](docs/requirements/BUILD-ORDER.md) | What gets built next |
| [docs/requirements/releases/](docs/requirements/releases/README.md) | How releases work, and one record per release |
| [docs/story-stick/workflow.html](docs/story-stick/workflow.html) | The agent workflow as a picture: lanes, the loop, the skills |
| [docs/story-stick/workflow.md](docs/story-stick/workflow.md) | The build/review agent loop and the board, in words, with setup |
| [docs/adr/](docs/adr/) | Architecture decision records |
| [docs/design/](docs/design/README.md) | Brand, design spec, tokens and mockups |
| [docs/deployment.md](docs/deployment.md) | Image, environments, CI/CD and the homelab contract |
| [docs/qa/](docs/qa/README.md) | Checking a release in UAT |
| [CLAUDE.md](CLAUDE.md) | Project brief and working rules for Claude Code agents |
| [CHANGELOG.md](CHANGELOG.md) | What changed in each release |

## License

Copyright © 2026 r0bduff. All rights reserved.

This repository is public so the work can be seen. No license is granted: you may not use, copy,
modify or distribute the code, plans or brand assets without written permission.

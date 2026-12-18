<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/design/brand/logos/cut-once-logo-on-dark.svg">
    <img src="docs/design/brand/logos/cut-once-logo.svg" alt="Cut Once" width="360">
  </picture>
</p>

<p align="center"><strong>Woodworking plans you can resize, with a live 3D preview.</strong><br>
<a href="https://www.cutonce.build">www.cutonce.build</a></p>

# C1X (Cut Once)

C1X is a parametric woodworking plan configurator. You pick a plan, adjust it within safe limits
(how wide, how tall, how many bays), watch a 3D model update as you go, and take away a cut list,
a shopping list and step-by-step build instructions. The first plan is a free-standing 2x4 storage
wall for 27-gallon totes, free at any size. Paid plans (a power tool and battery wall, a file cabinet
workbench, a cold frame raised bed and more) are being built now and stay hidden until 1.0.

## Where it stands

The live site runs the latest release. Each release is planned, built and tested in a private test
environment (UAT) before it reaches the live site; what each one contains, and what's being tested
now, is in the [release records](docs/requirements/releases/) and the [CHANGELOG](CHANGELOG.md).
What gets built next, and in what order, is in [BUILD-ORDER.md](docs/requirements/BUILD-ORDER.md).

## How it works

- **One part list drives everything.** Each plan is a versioned C# generator (for example
  `tote-wall@1`) that turns your settings into a list of parts: name, stock, size, position, and the
  assembly step it belongs to. The 3D viewer, cut list, shopping list and build guide are all made
  from that list, so a new plan needs no front-end changes.
- **The server owns the math.** Sizes are stored as `decimal` inches and shown as fractions to the
  nearest 1/16" only at display. Validation comes back as errors and warnings, not exceptions.
- **Your build lives in the URL.** Configuring is stateless: the API computes the plan and returns
  it, and the page URL carries your settings, so a link shares an exact build without an account.
- **Reference data in the database, rules in code.** Tote models and real lumber sizes (a 2x4 is
  1½" × 3½") are tables; how to build things is C#.

The full reasoning is in the foundational decisions in [CLAUDE.md](CLAUDE.md) (section 4, being
split into [ADRs](docs/adr/)) and the [plan engine design](docs/superpowers/specs/2026-12-06-plan-engine-design.md).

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
prototypes/          Design prototypes used to work out a plan before it is specified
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

Requirements drive the code. The product owner works out each feature with a requirements agent
into an **epic** of **stories**, each with numbered acceptance criteria and **golden cases** (exact
inputs and expected outputs that the tests load directly). Each story becomes a card on a GitHub
Project board, and the product owner approves it by moving it to Ready.

From there an agent workflow called **Story Stick** takes over. It's built here first and kept as
a kit for future projects:

```mermaid
flowchart LR
  subgraph Owner
    idea([Feature, bug or<br/>requirements folder])
    yes([Approve: card to Ready])
    test([Test the rc in UAT])
    ship([Approve an rc,<br/>merge the release PR])
  end
  subgraph Agents["Claude Code agents"]
    plan[plan · create-story · defect]
    build[build<br/><i>2 builders in parallel</i>]
    review[review<br/><i>ACs, code, security</i>]
    rel[ship-release]
  end
  subgraph GitHub
    board[(Project board)]
    pr[PR into<br/>release/x.y.z]
    uat[Deploy to UAT<br/>next rc]
    pub[Publish<br/>tag vX.Y.Z]
  end
  idea --> plan --> board
  yes --> board
  board -- Ready --> build --> pr --> review
  review -- sent back --> build
  review -- PASS + green CI: merge --> uat --> test
  test -- problem: defect card --> board
  test --> ship --> rel --> pub --> live([www.cutonce.build])
  classDef you fill:#e1f5ee,stroke:#0f6e56
  classDef agent fill:#eeedfe,stroke:#534ab7
  classDef gh fill:#fff8c5,stroke:#9a6700
  class idea,yes,test,ship you
  class plan,build,review,rel agent
  class board,pr,uat,pub gh
```

Every merge into the open `release/<version>` branch deploys to UAT as the next release candidate,
so each story can be tested as soon as it lands. A QA agent can check a candidate against its
stories and golden cases. When the product owner is happy with a release, it merges to `main`,
which deploys the live site. Defects get their own IDs and a golden case that would have caught them.

**The full picture**, with every step, where each thing lands and what each skill, script and
workflow does: [docs/story-stick/workflow.html](docs/story-stick/workflow.html) (open it in a browser;
GitHub shows its source).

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

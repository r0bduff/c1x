# Requirements

How C1X work is specified and handed to build agents. Robert owns these documents; Claude drafts them with him; back-end and front-end Claude Code agents build from them.

**Start here if you are a build agent:** read [`BUILD-ORDER.md`](BUILD-ORDER.md), then the [Agent rules](#agent-rules) below.

## Layout

```
docs/requirements/
├─ README.md            # this file: conventions, templates, statuses, agent rules
├─ BUILD-ORDER.md       # what to build, in what order
├─ defects/             # site-wide defect log (DF-NNN)
├─ releases/            # one record per release (REL-<version>), numbering and release flow
└─ EP-<Name>/           # one folder per epic
   ├─ epic.md           # scope, goals/non-goals, story list, release status
   ├─ ST-NN_<Name>.md   # stories
   ├─ CR-NN_<Name>.md   # change requests
   ├─ golden-cases.json # inputs → exact expected outputs (if the epic has computations)
   └─ decisions.md      # why things are the way they are
```

Background design for the platform: [`docs/superpowers/specs/2026-12-06-plan-engine-design.md`](../superpowers/specs/2026-12-06-plan-engine-design.md). Project rules: [`CLAUDE.md`](../../CLAUDE.md).

## Epic types

- **Platform epics** build shared machinery used by every plan: `EP-Plan-Engine`, `EP-Release-Pipeline`, `EP-Configurator`, `EP-Builds-and-Guide`, `EP-Cut-Optimizer`.
- **Plan epics** build one plan: `EP-Tote-Wall`, later `EP-Lumber-Cart`, etc. A plan's first release is its own epic; later changes to it are change requests or a new epic.

## IDs

| Thing | Format | Example | Scope of the number |
|---|---|---|---|
| Epic | `EP-<Name>` | `EP-Plan-Engine` | – |
| Story | `ST-NN_<Name>` | `ST-02_Units-and-snapping` | per epic; shared sequence with CRs |
| Change request | `CR-NN_<Name>` | `CR-09_Taller-max-rows` | per epic; shared sequence with stories |
| Acceptance criterion | `<story>.AC<n>` | `ST-02.AC3` | per story |
| Golden case | `<epic key>-GC-NN` | `TW-GC-01`, `PE-GC-07` | per epic |
| Decision | `<epic key>-D<n>` | `TW-D4` | per epic |
| Defect | `DF-NNN_<Name>` | `DF-001_Rail-height-off` | site-wide |
| Release | `REL-<version>` | `REL-0.3.0` | site-wide; version rules in [releases/](releases/README.md) |

Outside its own epic, qualify an ID: `EP-Tote-Wall/ST-01`, `EP-Tote-Wall/TW-GC-01`.
Epic keys: `PE` = Plan-Engine, `RP` = Release-Pipeline, `TW` = Tote-Wall, `CF` = Configurator, `BG` = Builds-and-Guide, `CO` = Cut-Optimizer.

## Statuses

**Where status lives: only in the epic's `epic.md` story table.** Story files, change requests and `BUILD-ORDER.md` don't carry a status, so there is one answer to "what state is this in?" for Robert and every agent.

Status changes are committed **directly on the epic branch** (on `main` for an epic that has no branch yet), never on a story branch. Story branches never touch `epic.md`, so two stories built in parallel can't conflict over the table, and the epic branch always shows the current picture.

**Stories and change requests**

| Status | Meaning | Who sets it |
|---|---|---|
| `Draft` | Being written; not buildable. | Robert / requirements Claude |
| `Ready` | Approved; an agent may start once its dependencies are `Done`. | Robert |
| `Blocked` | Can't start or continue; the story says why and on what. | anyone |
| `In Progress` | An agent is building it on a story branch. | build agent |
| `In Review` | PR open against the epic branch; awaiting Robert (or QA). | build agent |
| `Done` | PR merged into the epic branch. | Robert |

**Epics:** `Planned` (stories not all written) → `Ready` → `Active` (work under way) → `Complete` (all stories Done, epic branch ready) → `Released` (its release is live). Each epic names its release in `epic.md`.

**Releases:** `Planned` → `In UAT` → `Approved` → `Released`, or `Cancelled`; tracked only in the release record ([releases/](releases/README.md)).

**Defects:** `Open` → `In Progress` → `Fixed` (merged) → `Verified` (checked in UAT or live) · or `Won't Fix` with a reason.

## Branches

- Each release: `release/<version>` from `main` when the release is planned. **App code reaches `main` only through a release branch**, after UAT ([releases/](releases/README.md)).
- Each epic: `epic/EP-<Name>`, created from `main` (or from its release branch, if that exists) when the epic goes `Active`. When the epic is `Complete`, PR it into its release branch.
- Each story: `story/<EP-Name>/<ST-NN>` from the epic branch; PR into the epic branch.
- Defect found in UAT: `fix/DF-NNN` from the release branch, PR back into it. Defect found live: a patch release (`release/0.x.1`).
- **Keep branches current:** after anything merges to `main`, merge `main` into every open release branch, and each release branch into its active epic branches.
- **Story branches start from the latest epic branch**, so a story always builds on the stories merged before it.
- Docs-only changes (`docs/`, `prototypes/`, `*.md`) may go straight to `main`; they don't deploy.

## Releasing

Planning, UAT, approval, release and rollback are in [releases/README.md](releases/README.md#branch-flow). Every release has a record `releases/REL-<version>.md`.

## Golden cases

A golden case is a worked example with known-correct answers: exact inputs and exact expected outputs. They live in `golden-cases.json` per epic and **are loaded directly by xUnit tests**; a build that disagrees with a golden case fails. Each case has `id`, `description`, `status` (`confirmed` = Robert signed off, `proposed` = awaiting sign-off), inputs and expected values. Agents never edit expected values; if one looks wrong, stop and raise it (see Agent rules).

## Agent rules

1. **Pick up** the first story in `BUILD-ORDER.md` whose status in its `epic.md` is `Ready` and whose dependencies are all `Done`. Set it to `In Progress` in `epic.md` with a commit on the epic branch, then create the story branch from there.
2. **Read before coding:** `CLAUDE.md`, the epic's `epic.md` and `decisions.md`, the story, its golden cases, and the design doc sections the story cites.
3. **Build only what the story says.** Anything outside its scope is a new story or CR, not part of this PR. Respect the layer rules: `Plans.Core` references nothing; Core never touches EF or ASP.NET.
4. **Never guess on a requirement.** If something is ambiguous or seems wrong, add it under the story's `## Questions` heading, set the story to `Blocked` in `epic.md` (on the epic branch), and stop. A sensible implementation detail the story leaves open is yours to decide; note it under `## Implementation notes`.
5. **Tests prove the acceptance criteria.** Name or tag each test with the AC it proves (e.g. `ST02_AC3_SnapsToNearestQuarter`). Golden cases are loaded from the JSON file, not copied into test code.
6. **Definition of done (every story):** builds with no warnings; `dotnet test` and (if touched) `npm run build` / `ng test` pass; every AC has a test or, for UI, a stated manual check; story file updated with implementation notes; `epic.md` set to `In Review` on the epic branch; PR into the epic branch titled `<EP-Name>/<ST-NN>: <title>` listing each AC and how it's proven.
7. **Do not change** requirement text, golden-case expected values or decisions. Only the story's row in `epic.md` and the story's `## Questions` and `## Implementation notes` are yours to edit. After Robert merges a story PR, set it to `Done` in `epic.md` on the epic branch.
8. **Stay out of `web/`** unless the story is a front-end story.

## Story template

Stories are written **intent first**: why the story exists, how we'll know it's done, then the detail an agent builds from.

```markdown
# ST-NN: <Title>

| Field | Value |
|---|---|
| Epic | EP-<Name> |
| Type | Story · Change request (→ ST-xx) · Analysis |
| Agent | Back end · Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-xx, … (or none) |
| Design refs | design doc §x.y, decisions, SPEC.md "…" |

## Intent
To <what this story builds>, so the user can <what it lets them do>, because <why that matters>.

## Definition of done
This story is complete when the user can <…> / the system can <…>.

## Verified when
1. <quick high-level check>
2. <quick high-level check>
3. <quick high-level check>

## Requirements
1. <functional requirement>
2. …

## Assumptions
- <another story is complete>
- <a system is working or in place>
- <a decision already made>

## Acceptance criteria
1. **ST-NN.AC1** Given …, when …, then ….
2. **ST-NN.AC2** …

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
(filled in by the build agent)
```

- **Intent** is one sentence in the "To … so the user can … because …" shape. When the "user" is another part of the system (e.g. a later story or the configurator), say so.
- **Definition of done** is one outcome statement, not a checklist.
- **Verified when** is three quick checks Robert (or the QA agent) can do without reading code.
- **Requirements** are numbered functional requirements. The last item may say what is *not* in this story.
- **Assumptions** name what must already be true: stories done, systems running, decisions made. If an assumption turns out false, the agent stops and asks.
- **Acceptance criteria** are numbered tests; each becomes at least one automated test named after its ID (e.g. `ST02_AC3_…`).

A **change request** uses the same template with Type `Change request (→ ST-xx)` and an extra `## What changes` section after Intent listing what the earlier story said and what it says now.

## Defect template

```markdown
# DF-NNN: <Title>

| Field | Value |
|---|---|
| Status | Open |
| Severity | Blocker · Major · Minor |
| Found in | EP-<Name>/ST-NN (or "live") |
| Found in build | <version>, e.g. `0.3.0-rc.2 · a1b2c3d` (from the UAT banner or `/api/v1/health`) |
| Fixed in build | – (filled when fixed) |
| Found by | Robert · QA agent |
| Golden case that should have caught it | <id> or "none — add one" |

## Steps to reproduce
## Expected
## Actual
## Fix notes
```

# Requirements

How C1X work is specified and handed to build agents. Robert owns these documents; Claude drafts them with him; back-end and front-end Claude Code agents build from them.

**Start here if you are a build agent:** read [`BUILD-ORDER.md`](BUILD-ORDER.md), then the [Agent rules](#agent-rules) below.
Product-wide rules (plans, prices, store links, paid plans) are in [`PRODUCT-RULES.md`](PRODUCT-RULES.md); a story that touches one links the rule.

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

- **Platform epics** build shared machinery used by every plan: `EP-Plan-Engine`, `EP-Release-Pipeline`, `EP-Model-Viewer`, `EP-Configurator`, `EP-Builds-and-Guide`, `EP-Cut-Optimizer`, `EP-Ink-Look`, `EP-Drawn-Plans`.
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
Epic keys: `PE` = Plan-Engine, `RP` = Release-Pipeline, `TW` = Tote-Wall, `CF` = Configurator, `FR` = Cold-Frame, `BG` = Builds-and-Guide, `CO` = Cut-Optimizer, `MV` = Model-Viewer, `PP` = Plan-Page, `DR` = Drawings, `SS` = Site-Shell, `HA` = Home-and-About, `PA` = Paid-Plans, `PW` = Power-Wall, `FB` = Fold-Down-Bench, `FC` = File-Cabinet-Workbench, `IL` = Ink-Look, `DP` = Drawn-Plans.

## Statuses

**Where status lives: on the GitHub Project board** (Robert, 2026-12-07). It is the reference point for Robert and every agent; read it there, never from chat or memory. Each story, CR, defect and epic is a card (an issue); its full spec stays in this folder and the card links to it. Story files and `BUILD-ORDER.md` carry no status.

*Until the board is set up, the `epic.md` story tables still hold status, as before. Once every open story has a card, those columns are removed.*

**Board columns (stories, CRs, defects)**

| Column | Meaning | Who moves it there |
|---|---|---|
| Backlog | Captured (a follow-up, an idea), not yet in an approved requirements PR. | requirements Claude |
| Ready | Approved and marked for a release; an agent may start once nothing blocks it. The approver's approval or yes on a requirements PR is the approval, so its cards go straight to Ready in their planned release (Robert, 2026-12-22). | requirements Claude, on the approver's approval or yes on the requirements PR |
| In Progress | An agent is building it on a story branch. | build agent |
| In Review | PR open into the release branch; a fresh agent reviews it and merges it (Robert, 2026-12-07). | build agent |
| In UAT | Merged into the release branch and deployed to UAT as an rc. | the deploy workflow (CR-06); the review agent until CR-06 ships |
| Done | Its release is live on `main`. | the publish workflow (CR-06); Story Stick's `ship-release finish` until CR-06 ships |

**Fields:** Card type (Epic / Story / CR / Defect; GitHub reserves the name "Type"), Release (`0.3.0`, …), Agent (Back end / Front end), Size (XS–XL), Model (Sonnet / Opus), Claimed by (the agent session building it). Epics are parent cards; stories and CRs are their sub-issues. Dependencies use GitHub's "blocked by" links.

**Questions and blocks:** there is no blocked column. An agent that can't go on comments the question on the card, adds the `question` label and stops; the card stays where it is. Robert answers on the card and removes the label.

**Epics:** a parent card; done when all its children are Done. Each epic names its release in `epic.md`.

**Releases:** `Planned` → `In UAT` → `Approved` → `Released`, or `Cancelled`; tracked only in the release record ([releases/](releases/README.md)).

**Defects:** `Open` → `In Progress` → `Fixed` (merged) → `Verified` (checked in UAT or live) · or `Won't Fix` with a reason.

## Branches

From 0.3.0 (RP-D22). No epic branches.

- Each release: `release/<version>` from `main` when the release is planned. **App code reaches `main` only through a release branch**, after UAT ([releases/](releases/README.md)).
- Each story or CR: `story/<EP-Name>/<ST-NN>` cut from the latest `release/<version>` it is marked for; PR back into it. The review agent merges it after review passes (Robert, 2026-12-07); once CR-06 ships, the merge deploys to UAT as the next rc and the card moves to In UAT (RP-D23); until then, press *Deploy to UAT*.
- Defect found in UAT: a defect card, `fix/DF-NNN` from the release branch, PR back into it, same route. Defect found live: a patch release (`release/0.x.1`).
- **Keep branches current:** after anything merges to `main`, merge `main` into every open release branch.
- Requirement and ADR changes (`docs/requirements/`, `docs/adr/`) go through a PR into the open release branch (`main` if none is open), even when they plan a later release, so each release carries every doc change made while it was open (Robert, 2026-12-07; Story Stick's `update-requirements`). Other docs-only changes (`prototypes/`, other `*.md`) may still go straight to `main`. Docs-only merges don't deploy.

## Releasing

Planning, UAT, approval, release and rollback are in [releases/README.md](releases/README.md#branch-flow). Every release has a record `releases/REL-<version>.md`.

## Golden cases

A golden case is a worked example with known-correct answers: exact inputs and exact expected outputs. They live in `golden-cases.json` per epic and **are loaded directly by xUnit tests**; a build that disagrees with a golden case fails. Each case has `id`, `description`, `status` (`confirmed` = Robert signed off, `proposed` = awaiting sign-off), inputs and expected values. Agents never edit expected values; if one looks wrong, stop and raise it (see Agent rules). Once a plan version is released, its recorded results are never edited either: a change to what it tells someone to cut, buy or do ships as a new version (EP-Plan-Engine CR-42).

## Agent rules

1. **Pick up** the first card in **Ready** on the board that nothing blocks (BUILD-ORDER order breaks ties). Move it to **In Progress**, then create the story branch from its release branch.
2. **Read before coding:** `CLAUDE.md`, the epic's `epic.md` and `decisions.md`, the story, its golden cases, and the design doc sections the story cites. Read nothing else unless the story needs it: no other epics, no whole-repo sweeps.
3. **Build only what the story says.** Anything outside its scope is a new story or CR, not part of this PR. Respect the layer rules: `Plans.Core` references nothing; Core never touches EF or ASP.NET.
4. **Build the approved requirement as written** (Robert, 2026-12-22). **The approver** (Robert today, or whoever Robert names, a person or an agent) approves a story on its requirements PR, so a build never questions it: wording that reads oddly, a design you'd do differently, an AC that seems unneeded all get built exactly as written and noted under **Dev Notes** in the PR, to be settled in UAT. Stop and ask (comment on the card, add the `question` label: `record-decision`) **only** at a genuine fork:
    - **Contradiction:** two requirements can't both be true, in this story or against another card, a decision or a golden case.
    - **Missing requirement:** the build needs a fact no requirement, the code or the conventions give, and a wrong guess changes data, URLs, money or security.
    - **Technical blocker:** it can't be built in this codebase as written (a blocker card not merged, a missing dependency, an assumption that turned out false).
    - **Checks still red** after three fixes.

    Anything else the story leaves open is yours to decide: take the plainest reading of its words and note it under `## Implementation notes`.
5. **Tests prove the acceptance criteria.** Name or tag each test with the AC it proves (e.g. `ST02_AC3_SnapsToNearestQuarter`). Golden cases are loaded from the JSON file, not copied into test code.
6. **Definition of done (every story):** builds with no warnings; `dotnet test` and (if touched) `npm run build` / `ng test` pass; every AC has a test or, for UI, a stated manual check; story file updated with implementation notes; PR into the release branch titled `<EP-Name>/<ST-NN>: <title>`, with a `Card: #<issue>` line and each AC and how it's proven; card moved to **In Review**.
7. **Do not change** requirement text, golden-case expected values or decisions. Only the story's `## Implementation notes` and its card (status, comments) are yours to edit. Agents never move a card to In UAT or Done (except the review agent until CR-06 ships), and only the review agent merges, and only story and fix PRs into the release branch, never into `main` (Robert, 2026-12-07).
8. **Stay out of `web/`** unless the story is a front-end story, or it names a specific `web/` file to add (e.g. a test fixture).
9. **Front-end stories are phone-first** (see [Phones first](#phones-first)): build and check the phone layout first, then desktop; prove every AC at both sizes.
10. **Build the story directly; keep usage lean.** The story is already the approved design and plan, so:
    - Skip brainstorming, design-doc and plan-writing workflows (e.g. the superpowers brainstorming / writing-plans skills). Go from the story to tests and code.
    - Work in this one session. Don't spawn subagents per task or per-task reviewers; one self-review against the ACs before the PR is enough. A subagent is fine for one large read-only search.
    - One story per session; end the session when the PR is open.
    - Keep command output short: `dotnet test --verbosity quiet`, `npm test -- --watch=false`; show failures, not full logs.
    - Don't poll CI or wait in loops; the PR checks report back.
    - If the story can't be built as written (one of rule 4's forks), ask; don't iterate on guesses.
11. **Every page carries the traffic-stats tag** (Robert, 2026-12-12). The two Umami `<script>` tags for `stats.cutonce.build` (`script.js` and `recorder.js`) sit in the `<head>` of `web/src/index.html`, and a web unit test guards it. Never remove it. Any new HTML page served outside the Angular app gets the same tags.

## Money code

The review step checks every rule here on any change that touches checkout, the Stripe webhook, the lock, device keys, emailed links, saved builds, the support form or email (EP-Paid-Plans/ST-06). A broken rule is a must-fix.

1. **The price comes only from the catalog.** Nothing the browser sends sets or changes it.
2. **Webhook signatures are verified** before the body is acted on.
3. **Purchases are keyed by the Stripe session id**, so a repeated event or claim records nothing twice.
4. **Nothing private leaks:** no card data, device key, link token, checkout session id, secret or email address in logs, addresses, traffic stats or error messages. Two addresses hold one by design: the emailed link `/unlock/{token}`, which the page takes out of the address bar at once (PA-D14, PA-D15), and Stripe's return address, which holds the session id until the purchase is claimed (ST-02). The stats tag must never send either.
5. **Keys and tokens are stored hashed.**
6. **Secrets come only from the environment.**
7. **Every paid endpoint goes through the one lock** (PA-D1).
8. **A device sees only what PA-D18 allows.**
9. **Every endpoint that takes an email answers the same** whether or not the address is known.
10. **Rate limits** on checkout, claim, confirm, plans back, save build and support.
11. **Tests cover each rule** the change touches.

## Phones first

Robert, 2026-12-07: C1X will be used on phones more than desktops. So for every front-end story:

- **Two sizes, phone first.** Phone = **375 × 812** with touch (and nothing breaks down to 360 wide); desktop = **1280 × 800**. The one breakpoint stays 900px (SPEC). A story that doesn't say how it looks and behaves on a phone isn't `Ready`.
- **Touch, not hover.** Everything works with a finger: 44px minimum targets, no hover-only controls or information, vertical swipes always scroll the page (the 3D viewer turns with a sideways drag only, `touch-action: pan-y`).
- **Automated browser tests at both sizes.** From EP-Model-Viewer ST-05 on, each front-end story adds browser tests (Playwright, against the app with recorded API responses) that run at the phone size with touch and at the desktop size, in CI. Unit tests alone don't prove a layout.
- **Screenshots in the PR** at both sizes for every screen the story touches.
- **Performance on a phone:** the 3D model is drawn within **3 s** of the page opening on a mid-range phone in UAT, and the page never blocks while it loads.
- **UAT sign-off includes Robert's own phone.** The QA agent checks both sizes in UAT; Robert checks the release on his phone before approving it (recorded in the release record).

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
- **Assumptions** name what must already be true: stories done, systems running, decisions made. If an assumption turns out false, the agent stops and asks (rule 4, technical blocker).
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

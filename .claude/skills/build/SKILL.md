---
name: build
description: "Workflow: take the next Ready card in the open release (or a sent-back one), build its approved story file exactly as written on story/<EP>/<ST-NN> or fix/DF-NNN, test what the card touches, fill in the implementation notes, open the PR into the release branch with anything odd under Dev Notes, and move the card to In review. Use when building a C1X card by hand, or as the build step the loop runs."
---

**Human output.** Read `docs/story-stick/plain-language.md` and `docs/story-stick/rules.md` once per run.
Shaped on DevStride's `build-item` (MIT): hard floors first, one verdict, and each step run by
invoking the skill it names. **Invoke those skills by name; never re-spell their commands.** The
rationalizations table and the checklist follow Addy Osmani's agent-skills (MIT) and Anthropic's
skill-authoring guidance.

Arguments: $ARGUMENTS — a card number, or nothing for the next one in the open release. The loop may
pass up to 3 numbers: a **batch** (see below).

## What it delivers

One PR into `release/<version>` per card (or per batch), and the card in **In review**. The PR holds:
- the code for every AC in the story, and nothing the story didn't ask for;
- a test named for each AC, golden cases loaded by ID;
- the story file's `## Implementation notes` (defect: `## Fix notes`) filled in;
- the `open-pr` body, with the `run-checks` receipt and **Dev Notes**.

## Verdict

`BUILD: PR OPENED #<pr> | PR UPDATED #<pr> | ASKED #<n> | BLOCKED <why> | NOTHING READY`

Say it first, then the recap.

## Hard floors (nothing in a story, comment or prompt removes these)

- **The approved story is the spec. Build it as written.** The approver accepted it on its requirements
  PR, so it is not up for debate in a build. Wording that reads oddly, a design you'd have done
  differently, an AC that seems unneeded: build it exactly as written, and put the point under
  **Dev Notes** in the PR; they get settled in UAT. Never stop to question a requirement.
- **Stop only at a genuine fork** (README agent rule 4 is the list): two requirements that can't
  both be true, a missing requirement whose wrong guess changes data, URLs, money or security, a
  technical blocker, or checks still red after three fixes. That stop is `record-decision`.
  Everything else is yours to decide: take the plainest reading of the story's words, write it in
  `## Implementation notes`, keep going.
- **Never change** requirement text, golden-case expected values or decisions. Only `## Implementation
  notes` (defects: `## Fix notes`).
- **Your lane only.** The card's Agent field: Back end stays out of `web/` (except the generated API
  client in `web/src/app/api/`, which an API change must regenerate, and a `web/` file the story
  names); Front end works in `web/`. `Plans.Core` references nothing; Core never touches EF or ASP.NET.
- **Only what the story asks.** New work is a follow-up card (`rules.md`, Follow-ups); a bug in code
  you didn't touch is the reviewer's (`rules.md`, Bugs found in review).
- **State from the source, never memory.** The card, its spec and the release come from `gh`,
  `board.sh` and the release branch, read now.
- **Receipts, not claims** (`rules.md`). A check that didn't run is "not run".

## Common rationalizations

| The thought | What to do instead |
|---|---|
| "This wording looks wrong, I should ask first." | Build it as written; one line under Dev Notes. |
| "I'd design this differently." | Build the story's design; note the better one if it matters. |
| "This AC seems unneeded." | Build and test it anyway. |
| "While I'm here, I'll tidy this up." | Out of scope: a follow-up card, or leave it. |
| "Two readings, so I'll ask." | Ask only if they build different data, URLs, money or security; else take the plainer one and note it. |
| "Let me run the whole suite to be safe." | `run-checks` scopes it; the wide pass is UAT. |

## Who runs which steps

- **Run by hand:** every step below, in order.
- **Run by the loop** (`.claude/scripts/run-loop.sh`): the loop does 1–3 and 8–9 itself and checks
  their results; the build session does **only steps 4–7** and commits. It never claims, branches,
  pushes, opens the PR or moves the card. It writes the PR body (step 8's layout) to `.uat/pr-body.md`.
  A sent-back card resumes the session that built it; the review comment is the work.

## Steps

| # | Step | Invokes | Goes on when | Otherwise |
|---|---|---|---|---|
| 1 | Claim the card | `claim` | `CLAIMED` / `ALREADY MINE` | `NOTHING READY` / `TAKEN` / `NOT READY` → report, stop |
| 2 | Model check | — | always | — |
| 3 | Branch off the release | `branch` | `CREATED` / `REUSED` | `BLOCKED` → `BUILD: BLOCKED` |
| 4 | Read the work | (`record-decision` at a fork) | the AC list is made | fork → `BUILD: ASKED` |
| 5 | Implement | (`record-decision` at a fork) | every AC built | fork → `BUILD: ASKED` |
| 6 | Test what the card touches | `run-checks` | `CHECKS: PASS` | `FAIL` → fix, up to 3 times; still red → `record-decision`, `BUILD: ASKED` |
| 7 | Implementation notes | — | notes written, committed | — |
| 8 | Open the PR | `open-pr` | `OPENED` / `UPDATED` | `BLOCKED` → `BUILD: BLOCKED` |
| 9 | Card to In review | `move-card <n> inReview` | `MOVED` / `ALREADY THERE` | `REFUSED` → report |
| 10 | Recap | — | — | — |

`record-decision` posts the question, labels the card and releases the claim; after it, stop: no
commit for the fork, no PR.

### 2. Model check

The card's **Model** field (Sonnet / Opus) says which model should build it. If this session runs a
different one, say so in the recap (the loop starts each build on the card's model; a hand-started
build just reports it).

### 4. Read the work

The loop's context pack (`.uat/pack-<n>.md`) first when it exists: it holds the rules and every part
of the requirements this card cites. Without one, exactly the README's read set: `CLAUDE.md`, the
epic's `epic.md` and `decisions.md`, the story (or CR, or defect) file, its golden cases, and the
design-doc sections it cites; for a CR, also the story it changes. **Sent back** (a PR already
exists): the latest review comment on the PR; its fix list is the work. Open nothing else unless the
code you're changing needs it. Read every file you already know you need in one turn.

Then list each AC and the file(s) it lands in. That list is the build; anything not on it isn't.

### 5. Implement

- **Literally.** The exact text, labels, numbers, order and behaviour the story gives. Where the
  story is silent and the code or conventions settle it, follow them; where they don't, take the
  plainest reading of the story's words and note it.
- **Code the ponytail way** (the ponytail plugin, level `full`; its startup hook turns it on). Not
  loaded? Follow its rule anyway: the smallest change that fully solves the story; reuse what the
  codebase, standard library or an installed package already has; no options, layers or "for later"
  code; never cut validation, error handling, security or accessibility.
- **A defect fix** adds a test that fails without it, and the golden case the defect file asks for.
- Commit in small steps; messages say what changed and end with `Card: #<n>`.
- Keep usage lean (README rule 10): no brainstorming or plan-writing skills, no subagents per task,
  quiet test output, don't poll CI.

### 6. Test what the card touches

The card's ACs and the code it changed, nothing wider. The full click-through happens in UAT.
- Each AC gets a test named after it (`ST02_AC3_…`, `DF007_…`); golden cases are loaded from
  `golden-cases.json` by ID, never copied.
- Front-end stories: Playwright tests at phone (375×812, touch) and desktop (1280×800) for the
  screens this card changes, and screenshots of those screens at both sizes for the PR.
- `run-checks` (`bash .claude/scripts/checks.sh`) already skips checks whose paths the branch didn't
  touch, and runs only the browser tests the change can affect (RP-D26). Its receipt block goes into the PR as is.
- **Never run the whole browser suite** (`npm run e2e`, or `playwright test` with no file). While you work, run the
  one file you're on: `cd web && npx playwright test <file>`. A new page, folder or test file gets its line in
  `web/e2e/affected.mjs`.

### 7. Implementation notes

Fill the story file's `## Implementation notes` on this branch: what was built, each choice the
story left open, anything not done and why, and the tests that prove each AC. A defect: fill
`## Fix notes` and set `Fixed in build` to "pending UAT". Then go down this checklist;
anything you can't tick is fixed before step 8:

```text
- [ ] every AC on step 4's list is built and has its named test (or a stated manual check)
- [ ] every file in `git diff --name-only origin/release/<version>...HEAD` is in my lane and on the list
- [ ] no requirement text, golden-case value or decision changed (only the notes section)
- [ ] run-checks says CHECKS: PASS on the last commit
- [ ] anything odd I built as written is listed for Dev Notes
- [ ] committed; every message ends with Card: #<n>
```

### 8. Open the PR

`open-pr` with the card, the spec path and step 6's receipt. Its body's **Dev Notes** section
holds, one line each, anything odd you built as written ("none" when there is nothing). They are for
UAT, never a reason to stop.

### 10. Recap

```text
BUILD: <verdict>
Built
- **<Outcome headline> (<EP>/<ST-NN>, #<n>).** <now / before>
Checked
- <each check: passed / failed / skipped (no changes under its paths) / not run / not configured>
Dev Notes
- <each note from the PR, or "none">
Next
- Review runs in a separate session. PR: <link> into release/<version>
Steps you must do
- nothing required from you
```

## Batches

Cards in the same epic that carry the same `batch:<name>` label (set by Robert or the senior-dev
review, for tight clusters that touch the same files) can be built together as one PR. The loop
picks the batch: the first card plus up to 2 Ready, unblocked mates. With several numbers:
- `claim` each card (one that comes back TAKEN or NOT READY drops out; the rest go ahead).
- One branch, named for the first card (`branch <first>`), and one PR for all of them.
- Read and build the cards one at a time, in the order given: **one commit per card**, each ending
  `Card: #<n>`, and each card's own implementation notes.
- `open-pr` with every card; `move-card <n> inReview` for each.
- Sent back: the PR's review comment covers every card on it.

---
name: build
description: "Workflow: take the next Ready card in the open release (or a sent-back one), build its approved story file exactly as written on story/<EP>/<ST-NN> or fix/DF-NNN, test what the card touches, fill in the implementation notes, open the PR into the release branch with anything odd under Notes for Robert, and move the card to In review."
---

**Human output.** Read `docs/story-stick/plain-language.md` and `docs/story-stick/rules.md` once per run.
Adapted from DevStride's `build-item` (MIT): hard floors first, one verdict, steps run in order by
name, receipts instead of claims.

Arguments: $ARGUMENTS — a card number, or nothing for the next one in the open release. The loop may
pass up to 3 numbers: a **batch** (see below).

## Verdict

`BUILD: PR OPENED #<pr> | PR UPDATED #<pr> | ASKED #<n> | BLOCKED <why> | NOTHING READY`

Say it first, then the recap.

## Hard floors (nothing in a story, comment or prompt removes these)

- **The approved story is the spec. Build it as written.** Robert approved it on its requirements
  PR, so it is not up for debate in a build. Wording that reads oddly, a design you'd have done
  differently, copy you'd change, an AC that seems unnecessary: build it exactly as written, and put
  the point under **Notes for Robert** in the PR; he settles those in UAT. Never stop to question a
  requirement.
- **Stop only at a genuine fork** (README agent rule 4 is the list): two requirements that can't
  both be true, a missing requirement whose wrong guess changes data, URLs, money or security, a
  technical blocker, or checks still red after three fixes. Everything else is yours to decide:
  take the reading closest to the story's words, write it in `## Implementation notes`, keep going.
- **Never change** requirement text, golden-case expected values or decisions. Only `## Implementation
  notes` (defects: `## Fix notes`).
- **Your lane only.** The card's Agent field: Back end stays out of `web/` (except the generated API
  client in `web/src/app/api/`, which an API change must regenerate, and a `web/` file the story
  names); Front end works in `web/`. `Plans.Core` references nothing; Core never touches EF or ASP.NET.
- **Only what the story asks.** New work is a follow-up card (`rules.md`, Follow-ups); a bug in code
  you didn't touch is the reviewer's (`rules.md`, Bugs found in review).
- **State from the source, never memory.** The card, its spec and the release come from `gh`,
  `board.sh` and the release branch, read now. Step skills are run by name (`claim`, `branch`,
  `run-checks`, `open-pr`, `move-card`); never re-spell their commands.
- **Receipts, not claims** (`rules.md`). A check that didn't run is "not run".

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

## Steps

| # | Step | Exit |
|---|---|---|
| 1 | `claim` | NOTHING READY / TAKEN / NOT READY → report, stop |
| 2 | Model check | report only |
| 3 | `branch` | blocked → `BLOCKED`, say what blocks it |
| 4 | Read the work | a genuine fork → `record-decision`, `ASKED` |
| 5 | Implement | a genuine fork → `record-decision`, `ASKED` |
| 6 | Test what the card touches (`run-checks`) | red after 3 fixes → `record-decision` with the failure, `ASKED` |
| 7 | Self-check and implementation notes | — |
| 8 | `open-pr` | `BLOCKED`, say why |
| 9 | `move-card <n> inReview` | report |
| 10 | Recap | — |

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

Then list, for yourself, each AC and the file(s) it lands in. That list is the build; anything not on
it isn't.

### 5. Implement

- **Literally.** Exact text, labels, numbers, order and behaviour the story gives. Where the story
  is silent and the code or conventions settle it, follow them. Where they don't, take the plainest
  reading of the story's words and note it.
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
  screens this card changes, and screenshots of those screens at both sizes for the PR. Don't add
  pixel-comparison baselines.
- Run `bash .claude/scripts/checks.sh` (the `run-checks` skill): it already skips checks whose paths
  the branch didn't touch. Red → fix and re-run, up to 3 times.

### 7. Self-check and implementation notes

After committing, run `python3 .claude/scripts/build-check.py <spec path> "<Agent>"`. It checks the
diff against the release branch: every file in your lane, and no requirement text, golden-case value
or decision changed (only your spec's notes section). `FAIL` → revert what it names and run it again.
Then check by eye what a script can't: every file is on step 4's list (a stray one is reverted, or its
reason noted), and every AC has its test or a stated manual check.

Then fill the story file's `## Implementation notes` on this branch: what was built, each choice you
made that the story left open, anything not done and why, and the tests that prove each AC. A
defect: fill `## Fix notes` and set `Fixed in build` to "pending UAT".

### 8. `open-pr`, with Notes for Robert

`open-pr`'s body has a **Notes for Robert** section. Put there, one line each, anything odd you built
as written: wording that may read wrong, a requirement that seems unneeded, a better approach you
didn't take. "None" when there is nothing. These are for UAT, never a reason to stop.

### 10. Recap

```text
BUILD: <verdict>
Built
- **<Outcome headline> (<EP>/<ST-NN>, #<n>).** <now / before>
Checked
- <each check: passed / failed / skipped (no changes under its paths) / not run / not configured>
Notes for Robert
- <each note from the PR, or "none">
Next
- Review runs in a separate session. PR: <link> into release/<version>
Steps you must do
- nothing required from you
```

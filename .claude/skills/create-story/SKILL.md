---
name: create-story
model: opus
effort: medium
description: "Write one story or change request as a C1X requirement file (EP-<Name>/ST-NN or CR-NN) in plain language with numbered acceptance criteria, open it as a requirements PR for the approver (README, Agent rules) to read, and on their approval or yes merge it and file its card straight to Ready in its planned release. Also used by plan and defect."
---

**Human output.** Read `docs/story-stick/plain-language.md` and `docs/story-stick/rules.md` once per run and
apply them to every message and to the file itself.

Arguments: $ARGUMENTS — free text describing the work. Optional: `--epic EP-<Name>`,
`--cr ST-NN` (a change request to that story), `--ready` (the approver already approved it),
`--no-pr` (called by `plan`, which lands all its files in one PR). Agents' follow-ups don't come
here: they're note cards (`docs/story-stick/rules.md`, Follow-ups) until Robert asks for a story.

## Goal

The **story file is the spec**. The card on the board only links to it. Write a file a build agent
with **no memory of this conversation** can build from, and that Robert (or the QA agent) can check
in UAT without asking what "done" means.

## Steps

### 0. Enough to act on?

Need: what someone should be able to do (or what changes), and why. A fragment like "fix the tabs"
→ ask. At most three numbered questions, each saying why it matters. Never guess.

### 1. Read before writing

`docs/requirements/README.md` (templates, IDs, phone-first rules), `BUILD-ORDER.md`, and for the
epic: `epic.md`, `decisions.md`, its existing stories and `golden-cases.json`. Read them **on the open
release branch** (`git fetch origin && git show origin/release/<version>:<path>`), since that's where
the newest requirements are. No release open → `main`.

### 2. Placement, asked up front

- **Epic.** Which `EP-<Name>` folder. Suggest the best fit; a new epic is `plan`'s job.
- **Story or change request.** Changing something an earlier story built → CR naming that story
  (`→ ST-02`) and a `## What changes` section.
- **Number.** Stories and CRs share one sequence per epic: one above the highest `ST-NN` / `CR-NN`
  file in the folder.
- **Card fields.** Release (always set: the release the plan puts it in, else the open release,
  `board.sh release`), Agent (Back end / Front end), Model (Sonnet, or Opus for hard or large work),
  Size (XS / S / M / L / XL; L or bigger → suggest splitting; Size also sets build effort and review
  depth, so an XS/S web-only change gets the light review). Column **Ready** once the approver approves or says yes to
  the requirements PR (Robert, 2026-12-22); never Backlog with no release.
- **Depends on** (becomes the card's "blocked by", which stops the loop building it until the blocker
  is merged). List a story only for a **real code dependency**: this one calls, extends or tests code
  that story adds. Not for touching the same page, files or area: those build side by side, and
  review updates the branch if they conflict. Not for reading order or "feels related". A true chain
  (A → B → C) still builds one at a time; that's correct. Say in one line why each dependency is real.

### 3. Draft the file

Use the **Story template** from `docs/requirements/README.md` exactly (Intent "To … so the user can
… because …", Definition of done, Verified when (3 checks), Requirements, Assumptions, Acceptance
criteria numbered `ST-NN.AC<n>`, Questions, Implementation notes). Filename
`ST-NN_<Short-Name>.md` (or `CR-NN_…`), title case words joined by `-`.

**Quality bar:** every AC is a concrete test (Given/when/then), references golden-case IDs where the
epic has them, and is checkable at both phone (375×812, touch) and desktop (1280×800) for a
front-end story. A front-end story that doesn't say how it behaves on a phone isn't Ready. Never
invent golden-case values; if one is needed and Robert hasn't given it, add it to Questions.

### 4. Open the requirements PR and ask once

Unless `--no-pr`: run `update-requirements` with the new file (and the epic's `epic.md` story list
row). It opens one PR into the open release (or `main`) without merging. Show the approver the PR link and
the card fields, and ask one question: **"Approve this?"** Their approval or yes on the PR is the approval
to build (Robert, 2026-12-22). They may edit. **Nothing goes on the board before it.**

### 5. Land the file

On that approval, `update-requirements` merges the PR (don't ask twice).

### 6. File the card

`file-issue` with: title `EP-<Name>/ST-NN: <title>`, the file path, Card type (Story or CR), Release,
Agent, Model, Size, column **Ready**, parent = the epic's card, blockers from **Depends on** (card numbers,
looked up with `gh issue list --search "in:title EP-<Name>/ST-NN"`). Use only the number it returns.

### 7. Start the loop

Filed Ready in the open release → `bash .claude/scripts/run-loop.sh start`. Ready in a later
release → it waits for that release to open (`cut-release`).

### 8. Report

```text
Filed
- **<Title> (#<n>)**: <path>, <column>, release <version or "not set">, <Agent>, <Model>, size <S>.
Steps the agent does
- <the loop is building it now | the loop picks it up once it is Ready>
Steps you must do
- nothing required from you
```

## Floors

- Never edit a requirement file on `main` or a release branch; files land only through
  `update-requirements` (a hook enforces this).
- Never put code names in the Intent or Definition of done.
- Never file a card before the approver's approval or yes on its requirements PR; once it's given, file it Ready in
  its release without asking again.

---
name: review
description: "Workflow: in a fresh session, review the next In review PR against its story's acceptance criteria at the depth its tier calls for, fix or send it back, wait for CI, merge it into the release branch and move the card to In UAT. UAT deploys follow in batches; the whole-release review runs once in ship-release."
---

**Human output.** Read `docs/story-stick/plain-language.md` and `docs/story-stick/rules.md` once per run.
Adapted from DevStride's review gate (MIT): review first, merge once, people keep their decisions.

Arguments: $ARGUMENTS — `<pr> <tier>`, or nothing for the oldest card in In review at tier `full`.

**Run this in a different session from the one that built it** (a fresh session, not a forked
subagent: `/code-review` and `security-check` start subagents of their own).

## Tiers

The loop picks the tier and the model before the session starts (`review_tier` in
`.claude/scripts/run-loop.sh`). Spend only what the tier allows.

| Tier | When | Model | Code review |
|---|---|---|---|
| `light` | Size XS/S, diff only in `web/` or docs | sonnet | none: read the diff yourself |
| `standard` | everything else | sonnet | `/code-review medium` |
| `full` | Opus card, Size L/XL, or `src/Plans.Api/`, config, workflows, deploy, `.claude/` touched | opus | `/code-review high` |

Every tier checks the acceptance criteria, and `security-check` still runs whenever review-code's
triggers match. No tier runs local builds, UAT deploys or smoke checks: CI proves the build, the loop
deploys UAT in batches, and `ship-release` runs the whole-release review and smoke check once.

## Steps

| # | Step | On result |
|---|---|---|
| 1 | Pick the PR | none in In review → report and stop |
| 2 | `review-code <pr> <tier>` | SENT BACK → `move-card <n> inProgress "<fix list>"`, stop. QUESTION → stop |
| 3 | CI on the head commit | FAIL → see below |
| 4 | Follow-ups | a follow-up card (`rules.md`, Follow-ups) for each should-fix not fixed |
| 5 | Merge into the release branch | conflict or base moved → see below |
| 6 | `move-card <n> uat` | LEFT TO CR-06 is fine |
| 7 | Recap | — |

### 1. Pick the PR

With no argument: `board.sh list inReview <open release>`, oldest first. Find its PR by the
`Card: #<n>` line (`gh pr list --state open --base release/<version> --json number,body,headRefName`).
Its base must be the open release branch; otherwise stop and say so.

### 3. CI

`gh pr checks <pr> --watch --fail-fast`: one blocking command, no polling loops. Passed on the head
commit is the receipt (quote the check names). Failed → if your own fix in step 2 broke it, fix and
push once more; otherwise `move-card <n> inProgress` with the failing check and its error lines, stop.

### 5. Merge into the release branch

The review agent merges story and fix PRs into the release branch (Robert's decision, 2026-12-07);
Robert merges only the release PR into `main`. Only with review PASS or FIXED and CI green on the
final commit.
- `gh pr merge <pr> --squash --delete-branch`. Keep the `Card: #<n>` line in the squash body
  (CR-06 reads merged PR bodies).
- Conflict, or the release branch moved: update the branch from the release branch, push, wait for
  CI again (step 3), then merge. Still conflicting → `move-card <n> inProgress` with what conflicts.
- Never merge into `main`.

### 7. Recap

```text
MERGED into release/<version> (UAT deploys with the next batch)
- **<Outcome headline> (<EP>/<ST-NN>, #<n>).** <now / before>
Review (<tier>)
- <ACs met k of k; code review findings and what happened to each; security check: passed / findings / not needed; follow-ups filed: #...>
CI
- <each check: passed / failed>
Steps you must do
1. Once the loop reports the new rc, open <uat.url> on phone and desktop and try each "Verified when" check.
2. Problem → run defect with what's wrong (it goes into this release), or revert-story #<n> to pull it out.
```

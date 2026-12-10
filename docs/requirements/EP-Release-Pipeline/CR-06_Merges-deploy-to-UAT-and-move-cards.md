# CR-06: Merges deploy to UAT and move board cards

| Field | Value |
|---|---|
| Epic | EP-Release-Pipeline |
| Type | Change request → ST-02 (release workflows) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.3.0 (first change merged into `release/0.3.0`, so the flow works for every story after it) |
| Depends on | Release 0.2.0 live (ST-02's workflows on `main`); the GitHub Project board exists with its columns and Release field; Robert has added the `PROJECT_TOKEN` secret |
| Design refs | [decisions.md](decisions.md) RP-D22, RP-D23, RP-D15, RP-D4, RP-D6, RP-D10; [releases/README.md](../releases/README.md) |

## Intent
To put every merged story into UAT without a button press and keep the board in step, so Robert merges a PR and a few minutes later tests it in UAT with its card already in **In UAT**, because from 0.3.0 stories go straight into the release branch and are tested there one by one (RP-D22).

## What changes from ST-02
- ST-02's *Deploy to UAT* was manual only. Now a push to `release/*` also starts it; the button stays for redeploys.
- New: after a successful UAT deploy, the cards for that build move to **In UAT**.
- New: when a release is published to `main`, its cards move to **Done** and their issues close.

## Definition of done
This change is complete when merging a story PR into `release/<version>` deploys the next rc to UAT and moves that story's card to In UAT with no manual step, and releasing moves the release's cards to Done.

## Verified when
1. Robert merges a story PR into `release/0.3.0`; within ~10 minutes UAT shows the next `0.3.0-rc.N` and the story's card is in **In UAT**.
2. A docs-only merge into the release branch does not deploy and moves nothing.
3. After 0.3.0 is released, every 0.3.0 card is in **Done** and its issue is closed.

## Requirements
1. **Trigger.** The UAT deploy workflow also runs on `push` to `release/**`, with the same docs-only skip as RP-D10. Runs for the same branch queue (`concurrency` per branch, no cancel), so two quick merges give two rcs in order.
2. **One release at a time.** On a push, deploy only if this branch is the newest open `release/*` branch (highest version). Otherwise skip with a notice in the run summary: "release/0.3.1 is open alongside release/0.4.0; use the Deploy to UAT button." The button deploys any release branch, as today.
3. **Which cards.** Each story PR names its card in its body with a line `Card: #<issue>` (the build skill writes it; GitHub's `Closes #n` doesn't link for PRs into non-default branches). After a successful deploy, collect every PR merged into the branch between the previous rc tag and this one, read their `Card:` lines, and move those issues to **In UAT**. A PR with no `Card:` line is listed in the run summary, not an error.
4. **Release.** When publish tags `v<version>` on `main`, move every board item whose **Release** field equals `<version>` and whose status is **In UAT** to **Done**, and close its issue with a comment "Released in v<version>". Items for that release in any other column are listed in the run summary (they didn't ship) and left alone.
5. **Board access.** Use a repo secret `PROJECT_TOKEN` (Robert creates it: a token with the `project` and `repo` scopes, since the board is owned by his account). Board settings live in `.github/board.json` (project owner, project number, Status field name and the names of the In UAT and Done options, Release field name). No ids hard-coded in workflow files.
6. **Board errors never block a deploy or a release.** If a card can't be moved, the deploy or release still succeeds; the run summary says which cards and why.
7. **Testable logic.** Card lookup (`Card:` parsing, PR range between tags, release filtering) lives in `.github/scripts/` with tests, as ST-02 req 7.
8. Not in this change: creating issues or the board, moving cards to In Progress or In Review (the build and review skills do that), branch protection changes.

## Assumptions
- The board has columns Backlog, Ready, In Progress, In Review, In UAT, Done and a single-select **Release** field.
- Every story PR from 0.3.0 on is opened by the build skill, which writes the `Card:` line.

## Acceptance criteria
1. **CR-06.AC1** Script test: given PR bodies with `Card: #12`, `card: #13` and none, the parser returns 12 and 13 and reports the third PR as unlinked.
2. **CR-06.AC2** Script test: given tags `v0.3.0-rc.3` and `v0.3.0-rc.4` and a merge history, only PRs merged between them are selected.
3. **CR-06.AC3** Script test: with `release/0.3.1` and `release/0.4.0` open, a push to `release/0.3.1` skips with the notice and a push to `release/0.4.0` deploys.
4. **CR-06.AC4** Script test: release filtering moves only items with Release = `0.3.0` and status In UAT; others are listed.
5. **CR-06.AC5** A docs-only push to a release branch skips the deploy (same rule as ST-02).
6. **CR-06.AC6** With `PROJECT_TOKEN` missing, a deploy still succeeds and its summary says the board was not updated.
7. **CR-06.AC7** Post-merge check by Robert on `release/0.3.0`: merge the next story PR; UAT shows the new rc and the card is in In UAT without a button press.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes

**What was built**
- `deploy-uat.yml` also runs on a push to `release/**`, with the same `paths-ignore` list as `publish.yml` (docs-only pushes skip). Its first job runs `push-check`, which skips the deploy with the Req 2 notice when a newer release branch is open; the button always deploys. After the rc tag is pushed, a last step runs `uat-cards`.
- `publish.yml` gets a last step, `release-cards`.
- `.github/scripts/release.mjs` gains the rules (`checkPush`, `cardsFromPrs`, `previousRcTag`, `prNumbersFromSubjects`, `splitReleaseItems`) and the commands `push-check`, `uat-cards`, `release-cards`. The new `.github/scripts/board.mjs` is the only file that talks to GitHub's board (through `gh`). `.github/board.json` holds the names (also the marker Story Stick reads to know CR-06 is live).
- `docs/deployment.md` mentions the new triggers and `PROJECT_TOKEN`.

**Choices the story left open**
- *Which PRs are "in a build":* the commits on the branch's first-parent line between the previous rc tag and this one, read from their subjects (a squash merge ends `(#n)`, a merge commit reads `Merge pull request #n`). The first rc of a version starts from `origin/main`. A commit with no PR number (a direct push) is ignored. This also covers runs GitHub drops while another is waiting: the next run's range includes their PRs.
- *Concurrency:* one group per branch (`deploy-uat-<ref>`), as Req 1 says, so a button run on a patch branch is not held up by the main release, and the other way round.
- *One token:* `PROJECT_TOKEN` does all the board work (reading PR bodies, moving cards, closing issues), so the jobs gain no extra permissions.
- *Release re-runs:* `release-cards` also runs when `publish.yml` is re-run (`rebuild`). Cards already Done are listed as "Already Done", not as "didn't ship", so a retry after a board failure is clean.
- *Only issues count:* pull requests and draft items on the board are ignored.
- *Board errors:* any failure (no token, GitHub refuses, missing `board.json`) is written to the run summary and the script exits 0; the step is also `continue-on-error`. A card that can't be moved is listed with the reason and the rest still move.

**Not done / to know**
- The GitHub calls (`board.mjs`) have no automated test; they can't run without a real board. I ran each against the live board with my own login: list issues, find a card's item, read a PR body, and a no-op status set on this card. The first real proof is AC7: the next story merged into `release/0.3.0`.
- `PROJECT_TOKEN` must exist as a repo secret for cards to move; until it does, deploys still work and the summary says so (AC6).

**Tests (`node --test .github/scripts/`, 38 pass)**
- AC1 `CR06_AC1_…` cards from PR bodies; AC2 `CR06_AC2_…` previous rc, PR numbers from subjects, and a real git history between two rc tags; AC3 `CR06_AC3_…` rule and the `push-check` command; AC4 `CR06_AC4_…` release filtering; AC5 `CR06_AC5_…` the push trigger's ignore list equals `publish.yml`'s; AC6 `CR06_AC6_…` no token, plus another board failure, both pass with the notice.
- AC7 is Robert's post-merge check in UAT.

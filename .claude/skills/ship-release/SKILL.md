---
name: ship-release
description: "Workflow: when Robert asks, check the open release is complete and tested in UAT, write its release notes and CHANGELOG section, record Robert's approval of a specific rc in the REL record, and open the release PR into main for him to merge; after he merges, confirm production is live, mark the release Released and close it out."
model: sonnet
effort: high
---

**Human output.** Read `docs/story-stick/plain-language.md` and `docs/story-stick/rules.md` once per run.
C1X's own rules: `docs/requirements/releases/README.md` ("Branch flow" steps 5–7).

Arguments: $ARGUMENTS — nothing to prepare the release PR, or `finish` after Robert merged it.

## Verdict

`SHIP: PR OPEN #<pr> | NOT READY <what> | LIVE <version> | NOT LIVE <why> | NOTHING OPEN`

## Prepare (no argument)

1. **Which release.** `board.sh release`. None → `NOTHING OPEN`.
2. **Everything in UAT?** Every card with Release = this version must be **In UAT**.
   - Not merged yet (Backlog, Ready, In progress, In review, or labelled `question`): list them and
     ask Robert whether to move them to the next release (`board.sh set <n> Release <next>`; they
     aren't in the branch, so nothing to undo).
   - Anything left → `NOT READY`, each with its column, and stop.
   **The one big check** (RP-D26), as soon as every card is In UAT and before Robert starts testing:
   - Open step 8's release PR now, as a **draft**. A PR into `main` runs every browser test on GitHub. Its
     `release-gate` check stays red until step 7; that is expected.
   - On Robert's PC, with the loop paused: `cd web && npm run e2e`, once. It draws on the graphics card and holds the
     3-second limits.
   - A failure is a `defect` card in this release. Its own PR runs only the tests it affects.
3. **No requirements left over.** `git fetch --prune origin`. `NOT READY` if: an open PR into the
   release branch from `req/` or `qa/`; a remote `req/*` branch with commits not in the release; or
   uncommitted changes under `docs/requirements` or `docs/adr`. List each with what to do
   (merge it, run `update-requirements`, or Robert discards it). These ship with this release
   whatever release they plan for.
4. **Main moved?** `git merge-base --is-ancestor origin/main origin/release/<version>` fails → PR
   `Merge main into release/<version>`, `run-checks`, merge, `deploy-uat`, `smoke-check`, and ask
   Robert to re-check UAT. Stop until he confirms.
5. **Tested what ships.** Latest rc: `git tag --list "v<version>-rc.*" --sort=-v:refname | head -1`.
   It must be on the branch head, or everything after it must be docs-only
   (`git diff --name-only <rc> origin/release/<version>` lists only `docs/`, `prototypes/` or `*.md`).
   Otherwise `deploy-uat` the head first. Then `smoke-check` the latest rc (story reviews don't
   smoke-check; this is the one run per release).
   **Whole-release review** (the deep check story reviews skip), once per release head:
   `/ponytail-review` (or `/code-review high`) on the diff `origin/main...origin/release/<version>`, and
   `security-check origin/main` if any story touched APIs, auth, config or deploy. Must-fix findings
   become `defect` cards in this release and the release is `NOT READY` until they're fixed; the rest
   go in step 6's message. Re-run only on what changed since the last run, unless Robert asks.
6. **Ask which rc Robert approves.** Show the latest rc, what's in it (the cards), and any defects in
   the REL record that aren't Fixed or Verified. Ask: **"Approve <version>-rc.<n> for release?"**
   Not yet → stop.
7. **Write the release files** on branch `req/release-<version>` from the release branch, one PR
   into it:
   - `REL-<version>.md`: Status `Approved`; Sign-off "Robert approves build `<version>-rc.<n>` on
     <date>"; **Release notes**, user-facing and complete: read every PR merged into the
     release branch, not only the story cards, so nothing built straight in is missed. One summary
     sentence, then `###` groups by what a person uses (a plan, a page, My plans, fixes), one bold
     line per change in plain words, no code names. Anything switched off on the live site goes last,
     under `### Built, not on sale yet`. A patch release with a few fixes is just the lines.
   - `CHANGELOG.md`: a `## [<version>]` section with the same notes, above the previous version.
   - The releases README table row: status Approved.
   Show the notes with the diff in step 6's message if you can; otherwise show them now and ask once.
   Merge after Robert's yes (`--merge --delete-branch`). Both files are docs, so UAT doesn't redeploy.
8. **Finish the release PR** `release/<version>` → `main` (step 2's draft: fill it in and mark it ready), title
   `Release <version>`:
   ```markdown
   Ships <version> (approved in UAT as <version>-rc.<n>).

   ## What's new
   <the release notes>

   ## Cards
   - #a <title>
   - #b <title>
   ```
   No `Closes` lines (CR-06 closes cards; before CR-06, `finish` does). C1X's **release-gate** check
   runs on it (VersionPrefix, rc tag on head, CHANGELOG section, REL Approved); if it fails, report
   exactly what it says.
9. Recap with Robert's step: **merge it with "Create a merge commit"**, then `ship-release finish`.

## Finish (`finish`)

1. **Merged?** `gh pr view <release PR> --json state,mergeCommit`. Not merged → say so and stop.
2. **Published?** `gh run list --workflow publish.yml --commit <merge sha> --json conclusion,status`
   shows `success` (publish tags `v<version>` and creates the GitHub Release; never tag yourself).
3. **Live?** `GET https://www.cutonce.build/api/v1/health` reports `<version>`; the VM pulls within
   ~5 minutes, so poll up to 10. Otherwise → `NOT LIVE`, what was checked; stop.
4. **Record.** `REL-<version>.md`: Status `Released`, Released "<date>, <short sha>"; README table row
   Released. Through `update-requirements` into `main` **after** step 6 deletes the branch (no
   release is open then), or into the next open release branch if one exists.
5. **Cards.** `board.sh list uat <version>`: for each card still In UAT, `move-card <n> done`
   (it decides whether CR-06 is live: `board.json` **and** the `PROJECT_TOKEN` secret), then
   `gh issue close <n> --comment "Released in v<version>"`. `LEFT TO CR-06` on a card that is still
   In UAT, or any `board.sh` error (no board access), → `CARDS NOT MOVED`, list them; never report
   the release closed out with cards left In UAT.
6. **Close the branch.** Merge `main` into any other open release branch (PR, checks, merge). Then
   `git push origin --delete release/<version>`.

## Recap

```text
Released <version>
- <every included card, one plain line each>
Delivery
- live at https://www.cutonce.build (health reports <version>); publish run <link>; tag v<version>
Remaining
- <none | cards not closed | next release: <version>, <k> cards>
Steps you must do
- <nothing required from you | plan the next release>
```

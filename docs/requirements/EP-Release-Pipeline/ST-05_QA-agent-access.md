# ST-05: QA agent definition and UAT access

| Field | Value |
|---|---|
| Epic | EP-Release-Pipeline |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-01, ST-03 |
| Design refs | [decisions.md](decisions.md) RP-D17, RP-D20, RP-D21; [releases/README.md](../releases/README.md); requirements README "Agent rules" |

## Intent
To define the QA agent in the repo and give it a working way into UAT, so Robert can have an agent check a release candidate against its requirements when he can't, because a QA agent with no access, or no clear rules about what it may change, is useless or dangerous.

## Definition of done
This story is complete when Robert can start the QA agent from Claude Code, and it can read the release record, reach UAT through the service token, run the smoke check, record the result and log defects, without being able to change code or requirements.

## Verified when
1. Asking Claude Code to "use the qa agent to check release 0.3.0" starts the agent defined in `.claude/agents/qa.md`.
2. With the three environment variables set, the agent's smoke check reaches UAT and confirms the deployed version matches the release record's latest rc.
3. With the variables missing, it stops and tells Robert exactly which one is missing, without printing any secret.

## Requirements
1. **`.claude/agents/qa.md`**, a Claude Code subagent:
   - Front matter: `name: qa`, a description saying when to use it ("checks a release candidate in UAT against its requirements"), and only the tools it needs (read, search, shell for running tests and `gh`, write for defect files and the release record).
   - Instructions:
     - Inputs: a release version.
     - Read: the release record, the epics in its scope, their stories' acceptance criteria and their golden cases.
     - Confirm the UAT build matches the release record's latest rc.
     - Run the UAT checks (item 2), then check each "Verified when" item it can test through the API or browser.
     - Record results in the release record's UAT builds table.
     - Log each problem as `DF-NNN` using the defect template, with "Found in build" filled.
     - Open one PR into the release branch with its writes.
   - Rules: never edit code, requirements, decisions or golden-case values; never print or write secrets; never touch production beyond what any visitor can do; stop and ask Robert when an expected result is unclear.
2. **UAT checks** `tests/Plans.Uat.Tests` (xUnit), excluded from the normal `dotnet test` run and CI (separate category or project not in the default filter):
   - Read `C1X_UAT_URL`, `C1X_UAT_CF_ACCESS_CLIENT_ID`, `C1X_UAT_CF_ACCESS_CLIENT_SECRET`; send the id and secret as `CF-Access-Client-Id` / `CF-Access-Client-Secret` headers.
   - Fail with a clear message naming any missing variable.
   - Smoke checks: health returns 200, `environment` `UAT` and the version given as a test parameter (`C1X_EXPECTED_VERSION`); `GET /api/v1/plans` returns 200.
   - Structure it so plan epics can add golden-case checks against UAT later, reusing the golden-case JSON loader.
3. **`docs/qa/README.md`** for Robert:
   - What the QA agent is and how to start it.
   - How to set the three variables as Windows user environment variables (and that they come from the homelab handoff, ST-03).
   - How to run the UAT checks by hand.
   - What the agent may and may not change.
4. Not in this story: plan-specific UAT checks, browser (Playwright) tests, running the agent in the cloud.

## Assumptions
- ST-01 is done (health reports version and environment).
- ST-03's handoff note exists; the real token and UAT site arrive at Gate RP-G1, so AC5 is verified at Gate RP-G2.
- Claude Code loads project subagents from `.claude/agents/`.

## Acceptance criteria
1. **ST-05.AC1** `.claude/agents/qa.md` exists with the front matter and rules in requirement 1.
2. **ST-05.AC2** With `C1X_UAT_URL` pointing at a local container (Access headers ignored), environment `UAT` and the expected version, the smoke checks pass; with a different expected version, the version check fails naming both values.
3. **ST-05.AC3** With any of the three variables unset, the run fails naming the missing variable(s) and prints no variable values.
4. **ST-05.AC4** The normal `dotnet test Plans.sln` and CI do not run the UAT checks.
5. **ST-05.AC5** (Gate RP-G2, verified by Robert) Against real UAT with the service token, the smoke checks pass, and the QA agent records the result in the release record.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
- **`.claude/agents/qa.md`:** front matter `name: qa`, a description saying when to use it, `tools: Read, Grep, Glob, Bash, Write, Edit` (read and search; shell for `dotnet test`, `git` and `gh`; write/edit for the release record and defect files). The body has the rules (Req 1) and nine steps: branch from `release/<version>` first (so requirements, golden cases and the record are read as they are on the release branch), read, take the build to check from the record's latest UAT build (stopping if a newer rc tag isn't recorded yet), check variables without printing them, confirm that rc with the smoke checks, test "Verified when" items, record results, log defects (template, "Found in build", next free DF number incl. open PRs), one PR into `release/<version>` (reusing an open one on a rerun), report.
- **"Not able to change code or requirements" is enforced by instruction and review, not by a sandbox:** the agent needs Write/Edit for the record and defects and Bash for `dotnet`, `git` and `gh`, and Claude Code subagent tool lists can't limit those to paths. Its only route into the repo is a PR into the release branch that Robert reviews, and step 8 makes it check that only the record and defect files are staged. A path-restricting hook is possible later if wanted.
- **`tests/Plans.Uat.Tests`:** not in `Plans.sln`, so `dotnet test Plans.sln` and CI's test step never run it (AC4; `Plans.Api.Tests/SolutionTests` guards that). `UatSettings` reads `C1X_UAT_URL`, `C1X_UAT_CF_ACCESS_CLIENT_ID`, `C1X_UAT_CF_ACCESS_CLIENT_SECRET` and `C1X_EXPECTED_VERSION`, failing once with every missing name and no values. `UatFixture` (shared through the `UAT` collection) sends `CF-Access-Client-Id` / `CF-Access-Client-Secret`, doesn't follow redirects, and turns an Access redirect/401/403 into "the service token was refused". Smoke checks: health 200 with `environment: UAT` and the expected version (a mismatch names both), `GET /api/v1/plans` 200. Plan epics add checks in the same collection and load expected values with the linked `GoldenCases.Load(...)` from `Plans.Core.Tests`.
- **CI** (*UAT stack starts* job, from ST-03): runs the UAT checks in an SDK container on the UAT stack's network, once with the right version (pass) and once with a wrong one (must fail naming both): that is AC2 on every PR. AC3 was also run by hand (two of the three variables unset, one set to a marker value): the run failed naming the two, and the output contained neither the URL nor the secret marker.
- **`docs/qa/README.md`:** for Robert: what the agent is and may change, setting the three variables as Windows user variables (settings screen or PowerShell without leaving the secret in history), running the checks by hand and reading the results, starting the agent, and how plan epics add checks.
- **Verified when 1** (Claude Code starts the `qa` agent) can only be checked in Robert's Claude Code session; AC5 at Gate RP-G2.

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
(filled in by the build agent)

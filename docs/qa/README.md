# QA: checking a release in UAT

For Robert. How to check a release candidate in UAT (`https://c1x-uat.duffhome.net`), yourself or with the QA agent. Background: [EP-Release-Pipeline](../requirements/EP-Release-Pipeline/epic.md) (ST-05), decisions RP-D17, RP-D20 and RP-D21; the release flow is in [releases/README.md](../requirements/releases/README.md).

## What the QA agent is
A Claude Code **subagent** defined in this repo at [`.claude/agents/qa.md`](../../.claude/agents/qa.md). It runs on your machine, inside Claude Code, when you ask for it. Given a release version it:
1. reads the release record, the epics in scope, their stories' acceptance criteria and golden cases;
2. confirms UAT is running the latest release candidate (rc);
3. runs the UAT checks and tests each "Verified when" item it can through the API;
4. records the results in the release record's *UAT builds* table and logs each problem as a `DF-NNN` defect;
5. opens **one PR into the release branch** with those changes, for you to review.

**What it may change:** the release record's *UAT builds* and *Defects found* tables, and new defect files. **What it may not:** code, tests, workflows, deploy files, requirements, decisions, golden-case values, or the release record's Status and Sign-off (yours). It never prints or writes the service token, never touches production beyond what any visitor can do, never merges, and stops to ask you when an expected result is unclear.

## One-time setup: three environment variables
The QA agent and the UAT checks reach UAT through Cloudflare Access with a **service token** (`c1x-qa-agent`). The homelab agent created it and gave you its **Client ID** and **Client Secret** directly (Phase A of the UAT handoff; see [`deploy/HANDOFF-uat.md`](../../deploy/HANDOFF-uat.md)). They live only on your machine, as Windows **user** environment variables, never in the repo, GitHub or a chat.

| Variable | Value |
|---|---|
| `C1X_UAT_URL` | `https://c1x-uat.duffhome.net` |
| `C1X_UAT_CF_ACCESS_CLIENT_ID` | the token's Client ID (ends in `.access`) |
| `C1X_UAT_CF_ACCESS_CLIENT_SECRET` | the token's Client Secret |

**Set them (pick one way):**

*With the Windows settings screen:* press Start, type **environment variables**, open **Edit environment variables for your account**. Under **User variables** click **New…**, enter the name and value, OK. Repeat for all three, then OK.

*With PowerShell* (not as administrator). Paste each value when prompted so it doesn't land in your PowerShell history:
```powershell
[Environment]::SetEnvironmentVariable('C1X_UAT_URL', 'https://c1x-uat.duffhome.net', 'User')
[Environment]::SetEnvironmentVariable('C1X_UAT_CF_ACCESS_CLIENT_ID', (Read-Host 'Client ID'), 'User')
[Environment]::SetEnvironmentVariable('C1X_UAT_CF_ACCESS_CLIENT_SECRET', [Net.NetworkCredential]::new('', (Read-Host 'Client Secret' -AsSecureString)).Password, 'User')
```

**Then close and reopen** your terminals and VS Code (and Claude Code): programs only see environment variables that existed when they started.

**Check** (shows only set/missing, never the values):
```powershell
foreach ($v in 'C1X_UAT_URL','C1X_UAT_CF_ACCESS_CLIENT_ID','C1X_UAT_CF_ACCESS_CLIENT_SECRET') { if ([Environment]::GetEnvironmentVariable($v, 'User')) { "$v is set" } else { "$v is MISSING" } }
```

The token expires (1 year; the homelab agent told you the date). When it does, the homelab agent makes a new one and you update the two token variables the same way.

## Running the UAT checks by hand
The checks are an xUnit project, [`tests/Plans.Uat.Tests`](../../tests/Plans.Uat.Tests). They aren't part of `dotnet test Plans.sln` or CI, so you run them by path, telling them which build you expect UAT to be running (the version on the UAT banner, e.g. `0.3.0-rc.2`):

```powershell
cd "C:\Users\rduff\Documents\Claude Projects\c1x\c1x"
$env:C1X_EXPECTED_VERSION = '0.3.0-rc.2'      # only for this terminal
dotnet test tests/Plans.Uat.Tests
```

What they check: `GET /api/v1/health` returns 200 with `environment: UAT` and exactly that version, and `GET /api/v1/plans` returns 200. They send the Access headers for you.

Tote wall checks (EP-Tote-Wall/ST-04): the plan is listed as Live; the default build matches golden case TW-GC-01; TW-GC-04 (ceiling) and TW-GC-13 (wall-mounted) answer as their cases say; and `/` and `/tote-wall` show the app. A mismatch is one line per value, e.g. `TW-GC-01 overallWidth: expected 91.5, got 92`.

| You see | Meaning |
|---|---|
| `Passed!` | UAT is up, private, and running the build you expected. |
| `Missing environment variable(s): …` | The named variables aren't set (or the terminal was opened before you set them). Values are never shown. |
| `UAT is running version X …, but C1X_EXPECTED_VERSION expects Y` | A different build is in UAT. The VM pulls a new deploy within ~5 minutes; wait and re-run, or check the *Deploy to UAT* run. |
| `… from Cloudflare Access … The service token was refused` | Wrong or expired id/secret, or the Access policy changed. |

You can also check by hand in a browser: open `https://c1x-uat.duffhome.net`, sign in with the emailed code, and look at the banner (`UAT · 0.3.0-rc.2 · <commit>`).

## Starting the QA agent
In Claude Code, in this repo, after the variables are set and a release candidate is deployed:

> use the qa agent to check release 0.3.0

It works through the steps above and ends with a summary and a PR link. Review the PR like any other: check its results and defects, then merge it into the release branch. If it stops early, it tells you why (a missing variable, UAT running a different build, an unclear expected result).

## Adding UAT checks for a plan (for later epics)
Plan epics add their own checks to `tests/Plans.Uat.Tests`: a test class with `[Collection(UatCollection.Name)]` that takes `UatFixture` (an HTTP client with the Access headers) and reads expected values with `GoldenCases.Load("<EP-Name>")`, the same loader the engine tests use. The project file shows how to link an epic's `golden-cases.json`.

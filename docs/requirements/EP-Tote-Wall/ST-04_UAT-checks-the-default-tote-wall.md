# ST-04: UAT checks the default tote wall

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-02; EP-Release-Pipeline ST-05 (UAT test project and access) |
| Design refs | [golden-cases.json](golden-cases.json) TW-GC-01, TW-GC-04, TW-GC-13; `tests/Plans.Uat.Tests/UatFixture.cs`; [deployment.md](../../deployment.md) |

## Intent
To check every UAT release candidate against the default tote wall's golden case, so Robert and the QA agent know each rc really builds the rack the engine was signed off on before testing by hand, because 0.3.0's goal is the back end and front end working together in UAT, and today the UAT checks only prove the site is up.

## Definition of done
This story is complete when the UAT smoke check fails on any rc whose tote wall differs from its golden cases, and passes when it matches.

## Verified when
1. Running the UAT smoke command against UAT lists tote wall checks, and they pass on a good rc.
2. Changing a TW-GC-01 expected value in a local copy makes the check fail with a message naming the value.
3. `/` and `/tote-wall` answer through Access with the app page.

## Requirements
1. Add tote wall checks to `tests/Plans.Uat.Tests`, in the shared UAT collection, using the existing Access-header client. Add a POST-JSON helper beside `GetJson` if none exists.
2. Expected values come from `docs/requirements/EP-Tote-Wall/golden-cases.json` via the shared golden-case loader; no numbers copied into the test.
3. Checks:
   1. `GET /api/v1/plans` lists `tote-wall` v1, Live.
   2. `POST /api/v1/plans/tote-wall/configure` with no inputs matches TW-GC-01: outcome, summary values (width, height, depth, totes, boards, rail tops), cut list grouped by part number, braces (id, part number, bays, length, end cut; angle within 0.05°), hardware, steps and validation codes.
   3. TW-GC-04 (ceiling) returns `invalid` with its expected messages; TW-GC-13 (wall-mounted) has no brace parts and its expected hardware.
   4. `GET /` and `GET /tote-wall` return 200 with the app's HTML shell (no Access sign-in redirect).
4. Each check is named after its AC (e.g. `ST04_AC2_…`), reads like a sentence in the smoke output, and finishes in under 10 s.
5. Not in this story: drawing or console-error checks in a browser (the `smoke-check` skill loads the pages at phone and desktop size), production checks, other golden cases (the unit tests already cover all of them).

## Assumptions
- ST-02 is done and deployed to UAT.
- The UAT smoke command (`dotnet test tests/Plans.Uat.Tests`) and its Access settings work (Gate RP-G2).

## Acceptance criteria
1. **ST-04.AC1** Given UAT is running the rc, when the smoke command runs, then a check confirms `tote-wall` v1 is listed as Live.
2. **ST-04.AC2** Given UAT, when the default build is configured, then every TW-GC-01 expected value listed in Req 3.2 matches, read from `golden-cases.json`.
3. **ST-04.AC3** Given UAT, when TW-GC-04 and TW-GC-13 are configured, then their outcome, validation, brace presence and hardware match `golden-cases.json`.
4. **ST-04.AC4** Given UAT behind Access, when `/` and `/tote-wall` are requested with the service token, then each returns 200 with the app's HTML, not a redirect.
5. **ST-04.AC5** Given a golden-case expected value changed locally, when the check runs, then it fails and its message names the case, the field, the expected and the actual value.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

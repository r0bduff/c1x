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

**Built** (all in `tests/Plans.Uat.Tests`; no app code changed):
- `ToteWallTests.cs`: the live checks, in the shared UAT collection, each limited to 10 s.
- `ToteWallComparison.cs`: compares a configure response with a golden case and returns one line per difference (`TW-GC-01 overallWidth: expected 92.5, got 91.5`). All differences are reported together.
- `ToteWallComparisonTests.cs`: tests the comparison without a site, against the recorded default response (`web/src/testing/fixtures/tote-wall-default.json`, kept current by ST-02 Req 7).
- `UatFixture.cs`: added `PostJson` and `GetPage`; all three requests share one status and Access-refusal check.
- The project links `golden-cases.json`; `docs/qa/README.md` says what the new checks cover.

**Decided where the story left it open:**
- The plan id and version come from the golden file's `plan` field (`tote-wall@1`). "Live" is the one literal, from AC1.
- The API doesn't say how many bays a brace crosses, so the check works it out from the brace's length, width and angle and the spacing of the back uprights.
- An invalid case (TW-GC-04) must also return no parts and no hardware.
- A brace is any part whose id starts `brace-` or whose part number starts `X-`.
- A page counts as the app if it is `text/html` and contains `<app-root`.
- TW-GC-13 is checked only for what Req 3.3 and AC3 name (outcome, validation, no braces, hardware), not its cut list.

**Proof by AC** (tests in `tests/Plans.Uat.Tests`):
- AC1: `ST04_AC1_UatListsTheToteWallAsALivePlan`.
- AC2: `ST04_AC2_TheDefaultToteWallInUatMatchesTWGC01`; offline `ST04_AC2_TheRecordedDefaultBuildMatchesTWGC01`.
- AC3: `ST04_AC3_ARackTallerThanTheCeiling…`, `ST04_AC3_AWallMountedToteWall…`.
- AC4: `ST04_AC4_ThePageAnswersThroughAccessWithTheApp` (`/` and `/tote-wall`).
- AC5: the `ST04_AC5_…` tests (each expected value changed in turn). Also checked once against UAT with the build-output copy of the golden file changed: the check failed with the line above.

**Run against UAT** on `0.3.0-rc.8` (commit `c1f63e2`): 42 passed, 0 failed. CI's "UAT stack starts" job runs the same project against a fresh stack.

**Not done:** nothing. The offline tests are not part of `dotnet test Plans.sln`; they run with the UAT project (and so in that CI job).

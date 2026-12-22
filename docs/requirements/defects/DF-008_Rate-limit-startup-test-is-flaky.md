# DF-008: The rate-limit startup test fails now and then

| Field | Value |
|---|---|
| Status | Open |
| Severity | Minor |
| Found in | EP-Plan-Engine/ST-08 |
| Found in build | CI, release 0.6.0 work, commit `f77d7b2` (PR #416) |
| Fixed in build | pending UAT |
| Found by | QA agent (run-loop monitor) |
| Golden case that should have caught it | none — add one |

## Steps to reproduce
1. Run CI's `.NET build + test` on PR #416, which changes only `web/` and docs.
2. `RateLimitTests.ST08_Req4_ANonPositiveSettingStopsStartUp` with `RateLimiting:Configure:WindowSeconds` = `0` fails with `Assert.Contains() Failure: Sub-string not found`.
3. Rerun the job with no change: it passes.

## Expected
The test gives the same result on every run.

## Actual
It failed once and passed on the rerun. Each false failure sends a card back to be built again.

## Fix notes
- Find why the start-up error sometimes does not name the setting (test or start-up code); don't just retry the test.
- Done when the test still fails without the start-up check and passes repeatedly (at least 50 runs in a row).
- **Cause:** a race in the test host. `ValidateOnStart` threw inside `app.Run()`, which disposed the app while the test thread was still starting it. When disposal won, the test got `ObjectDisposedException`, which doesn't name the setting. A 500 ms delay on the test thread reproduced it every time.
- **Fix:** `Program.cs` reads the rate-limit settings before `app.Run()` (as it already does for the plan catalog), so a bad value stops start-up before anything can be disposed. `ValidateOnStart` is removed.
- **Test:** `DF008_ANonPositiveSettingStopsStartUpBeforeTheHostStarts` (PE-GC-65, PE-GC-66) replaces `ST08_Req4_ANonPositiveSettingStopsStartUp`. It also checks that the host never began starting, so it fails every time without the fix, not only when the race is lost.

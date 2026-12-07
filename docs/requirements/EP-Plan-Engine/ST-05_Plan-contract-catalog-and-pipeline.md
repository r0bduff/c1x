# ST-05: Plan contract, catalog and configure pipeline

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-03, ST-04 |
| Design refs | design doc §5.1, §5.5, §5.7; [decisions.md](decisions.md) PE-D2, PE-D12, PE-D14 |

## Intent
To create the single seam every plan plugs into and one pipeline that runs every plan the same way (clean inputs, check them, build the result), so the user gets consistent behaviour from every plan, because a new plan should only have to write its own checks and its own parts.

## Definition of done
This story is complete when the system can list registered plans by version and configure any of them (returning clean inputs, notices, validation messages, the reference values used and, when there are no errors, the full result), proven with a test-only fake plan.

## Verified when
1. A fake shelf plan appears in the catalog, and asking for it without a version gives its latest version.
2. Configuring it with a too-wide width returns the error and no parts; a slightly wide width returns a warning and parts.
3. Configuring the same inputs twice returns identical results.

## Requirements
1. **`PlanIdentity`**: `Id` (kebab-case), `Version` (int ≥ 1), `Name`, `Status` (`Live`, `Coming`), `Access` (`Free`, `Paid`), `Category`. `ToString()` gives `id@version`.
2. **`IPlanGenerator`** in `Plans.Core`: `Identity`; `Schema`; `StockIds` (stock the plan uses); `Validate(NormalizedInputs, ReferenceValues)` → messages; `Generate(NormalizedInputs, ReferenceValues)` → `PlanResult`, called only when there are no errors, and deterministic.
3. **Reference data abstraction (Core):**
   - Value records **`ToteSpec`** (`Id`, `DisplayName`, `Brand`, `Model`, `Store`, `NominalGallons`, `RimWidth`, `Depth`, `HeightWithLid`, `LipHeight`, `RimThickness`, `Verified`) and **`StockSpec`** (`Id`, `DisplayName`, `ActualThickness`, `ActualWidth`, `Treated`, `LengthsAvailable`).
   - **`IReferenceDataProvider`**: active totes; tote by id (including retired); stock list; stock by id.
   - **`ReferenceValues`**: the specs a configure call resolved (totes by input key, stock by id), passed to the plan and returned as the **reference snapshot**. Plans read reference data only through it.
4. **`IPlanCatalog`**: `List()` (latest version of each plan), `Get(id)` (latest), `Get(id, version)`; null when missing. Registering a duplicate `id@version`, or a plan whose schema fails the ST-04 self-check, fails at startup with the plan and problem named.
5. **Configure pipeline** `PlanEngine.Configure(planId, version?, rawInputs, rawGroups)`:
   1. Resolve the generator (latest when no version). Unknown → `Outcome = NotFound`.
   2. Build catalog options from the provider for every catalog the schema references.
   3. Normalize (ST-04).
   4. Resolve `ReferenceValues` (catalog refs other than `custom`, plus declared stock ids).
   5. Validate. Any `Error` → `Outcome = Invalid` with identity, canonical inputs, notices, messages, snapshot and no result.
   6. Otherwise generate → `Outcome = Ok` with all of the above plus the `PlanResult`.
6. **Test fake plan** `test-shelf@1` (test project only): width (12–48, step ½), shelves (count 1–5), a finish choice, one optional number, one `VisibleWhen` input, a `totes` catalog ref with `AllowCustom`; produces two sides (one with a hole), n shelves, one hardware line, two steps and both summary kinds; warns when width > 36, errors when width > 44.
7. Not in this story: the database provider (ST-07), HTTP (ST-08), any real plan.

## Assumptions
- ST-03 (result model and checker) and ST-04 (schema and normalizer) are done.
- PE-D12 (immutable reference data, snapshots) and PE-D14 (validation as data) stand.

## Acceptance criteria
1. **ST-05.AC1** With `test-shelf@1` registered, `List()` returns it once with its identity.
2. **ST-05.AC2** With versions 1 and 2 registered, `Get(id)` returns 2 and `Get(id, 1)` returns 1.
3. **ST-05.AC3** Registering a duplicate `id@version`, or a schema that fails self-check, fails with a message naming the plan and problem.
4. **ST-05.AC4** An unknown plan id or version → `NotFound`.
5. **ST-05.AC5** Width 40 → `Ok`, result present, warning returned.
6. **ST-05.AC6** Width 46 → `Invalid`, no result, error on input `width`.
7. **ST-05.AC7** The same raw inputs configured twice give equal results, compared by their serialized JSON (record equality compares lists by reference, so `==` on two results is not a valid check), and the result passes `PlanResultChecker`.
8. **ST-05.AC8** A tote catalog ref puts that tote's spec in the snapshot; `custom` puts none.
9. **ST-05.AC9** A retired tote id (not in the active list) falls back to the default with an `Invalid` notice.
10. **ST-05.AC10** `Plans.Core` references no packages or projects; the fake plan and in-memory provider live in the test project.

## Questions
Raised by the build agent (2026-12-06). None block the story; each was built the most conservative way and is noted here.

1. **Catalogs other than `totes`.** Req 5.2 says "build catalog options for every catalog the schema references", but `IReferenceDataProvider` only serves totes (paper test M15 defers other catalogs). *Built:* registration fails at startup for a plan with a catalog ref to any other catalog (top level or inside a group), naming the plan, the input and the catalog. Confirm, or should it fail at configure time instead?
2. **Reference data missing for a plan.** If the plan's default tote id or a declared `StockIds` entry isn't in the reference data at all, there is nothing sensible to give the plan. *Built:* `Configure` throws `InvalidOperationException` naming the plan and the id (a deployment bug, not user input; ST-08 will turn it into a 500). It can't be checked at startup, because the catalog doesn't see the reference data.
3. **Retired totes and saved builds.** AC9 makes configure replace a retired tote id with the default (with a notice). That is right for new configurations, but PE-D12 says a saved build must regenerate identically: so regenerating a saved build will need to use its stored snapshot, not a fresh configure call. Flagged for EP-Builds-and-Guide; nothing to change here.
4. **Synchronous provider.** `IReferenceDataProvider` has no async methods, so ST-07's EF provider must load the rows once and serve them from memory (ST-07 Req 9 allows this). Fine for ST-07?

## Implementation notes
Built on `story/EP-Plan-Engine/ST-05`, **stacked on ST-03 and ST-04** (and through them ST-02 and ST-01's `paper-test.md`): branch base `175a83b` merges those unmerged stories, so merge them first. Built **ahead of Gate PE-G1** with Robert's go-ahead. Nothing here depends on a paper-test proposal beyond what ST-03/ST-04 already built (CR-A–D); `VisibleWhen` behaviour (CR-D) comes from ST-04's normalizer unchanged.

**Where things are** (no new references; `Plans.Core` still references nothing):
- `src/Plans.Core/Engine/`: `PlanIdentity.cs` (`PlanIdentity`, `PlanStatus`, `PlanAccess`), `IPlanGenerator.cs`, `IPlanCatalog.cs`, `PlanCatalog.cs`, `PlanEngine.cs`, `ConfigureResult.cs` (`ConfigureResult`, `ConfigureOutcome`).
- `src/Plans.Core/Reference/`: `ToteSpec.cs`, `StockSpec.cs`, `IReferenceDataProvider.cs`, `ReferenceValues.cs`, `ReferenceCatalogs.cs`.
- `tests/Plans.Core.Tests/Engine/`: `TestShelfPlan.cs` (`test-shelf@1`), `InMemoryReferenceDataProvider.cs`, `StubPlan.cs` (catalog tests only), `PlanCatalogTests.cs`, `PlanEngineTests.cs`, `EngineArchitectureTests.cs`. `TestShelfPlan` and `InMemoryReferenceDataProvider` are `public` so the API tests (ST-08) can reuse them.

**Decisions left to the builder**
- **Pipeline** (`PlanEngine.Configure`): resolve the plan (latest when no version) → build `CatalogOptions` from the provider's *active* totes for every catalog ref, including those inside repeating groups → normalize with ST-04 → resolve the snapshot → `Validate` → any `Error` returns `Invalid`, otherwise `Generate` returns `Ok`. Both overloads exist: `Configure(planId, version, RawInputs)` and the literal Req 5 form `Configure(planId, version, rawInputs, rawGroups)`.
- **Snapshot keys** (`ReferenceValues`): totes by input key, stock by stock id. A catalog ref inside a group is keyed `group[i].field`, the same form as the canonical inputs and notices. Visible values are read from `NormalizedInputs.ToCanonical()`, which already leaves hidden inputs out, so no ST-04 code changed. `custom` and hidden refs get no entry. Both maps enumerate in ordinal key order so the snapshot serializes the same way every time. `GetTote(key)` / `GetStock(id)` throw a clear `InvalidOperationException` when a plan asks for something it didn't declare (a plan bug).
- **Tote lookup by id includes retired totes**, so a plan's default keeps working after its tote is retired, while users can no longer pick a retired tote by id (AC9: options come from the active list, so the normalizer swaps it for the default with an `Invalid` notice). Test: `ST05_Req5_RetiredDefaultToteStillResolvesById`.
- **The plan's own default tote ids are always accepted options** (from code review), as well as the active totes. The canonical inputs, and so every shared URL, carry `tote=<default>`; without this, once the default is retired, every reload would say "X isn't available, so X was used". Options are per catalog, not per input, so a plan with two tote inputs accepts either input's default in both. Tests: `ST05_Req5_SendingARetiredDefaultBackGivesNoNotice`, `ST05_Req5_ARetiredToteThatIsNotThisPlansDefaultIsStillRefused`.
- **`ConfigureResult`** has a private constructor and three factories (`NotFound`, `Invalid`, `Ok`), so "a result only when Ok" and "a snapshot unless NotFound" always hold. `Inputs` is the canonical form (string → string, ordinal order). For `NotFound`, `Plan`, `Reference` and `Result` are null and the lists are empty.
- **Catalog registration checks** (all problems reported in one `InvalidOperationException`, one line per problem, each starting with `id@version`): duplicate `id@version`; schema self-check problems (with the input key and ST-04's message); id not kebab-case (lowercase letters and digits in words joined by single hyphens, starting with a letter); version < 1; a blank `Name` or `Category`; a catalog ref naming a catalog other than `totes` (Question 1); an empty or repeated `StockIds` entry; null identity, schema or stock ids. There are no early exits, so every problem with a plan is reported at once. Lookups are ordinal (case-sensitive). `List()` is ordered by id; "latest" is the highest version, whatever the registration order.
- **Bugs throw, user input never does:** `Validate` returning null or a null message, `Generate` returning null, a catalog ref the engine can't serve (re-checked in the engine, for any `IPlanCatalog` other than `PlanCatalog`), or missing reference data (Question 2) throw `InvalidOperationException` naming the plan. Every user-input problem is a notice or a validation message (PE-D14).
- **`test-shelf@1`** (Req 6): `width` 12–48 by ½ (default 30), `shelves` count 1–5 (default 3), `finish` choice, `tote` catalog ref (`totes`, `AllowCustom`), `customToteHeight` (visible only when `tote=custom`), optional `ceilingHeight`. Parts: left side `S-01` with a 1" cord hole, right side `S-02` (different cuts, so a different number), n shelves `H-01`; hardware `SCR-158`; steps 1 (sides) and 2 (shelves + screws); a headline single value (width) and a table (shelf tops). Validation: `SHELF_SAG` warning when width > 36, `SHELF_TOO_WIDE` error on `width` when > 44, and a `TOO_TALL` warning when the shelf is taller than an entered ceiling. Shelf spacing is the tote's `HeightWithLid` (from the snapshot) or the custom height, plus 1", and board sizes come from the `1x12` stock spec, so the snapshot visibly drives the result (`ST05_AC8_TheSnapshotDrivesTheResult`).
- **AC7 comparison:** the whole `ConfigureResult` (identity, inputs, notices, validation, snapshot and result) is serialized with System.Text.Json and compared as text. A small test-only converter writes abstract-typed values (`Cut`, `SummaryValue`, `SummaryCell`) as their runtime type; without it a hole would serialize as `{}` and the check would miss it. `ST05_AC7_TheJsonComparisonSeesEveryPartOfTheResult` guards this.

**Proving the risky tests can fail.** Each mutation was made temporarily, the tests run, and the code restored:

| Mutation | Caught by |
|---|---|
| Errors treated as warnings (`Invalid` ↔ `Ok`) | 9 tests, incl. ST05_AC5, ST05_AC6, ST05_Req2_GenerateIsNotCalledWhenThereIsAnError |
| No totes put in the snapshot | 17 tests, incl. all ST05_AC8, ST05_AC9, ST05_AC6 |
| Retired tote offered as an option | ST05_AC9_RetiredToteFallsBackToTheDefaultWithAnInvalidNotice |
| "Latest" = lowest version | ST05_AC2 (both), ST05_Req4_ListHasTheLatestOfEachPlanOrderedById, ST05_Req5_NoVersionUsesTheLatestAndAVersionUsesThatOne |
| "Latest" = last registered | ST05_AC2 (both), ST05_Req4_ListHasTheLatestOfEachPlanOrderedById |
| AC7 JSON without the runtime-type converter | ST05_AC7_TheJsonComparisonSeesEveryPartOfTheResult |
| Retired tote offered (re-run after the review fix) | ST05_AC9_RetiredToteFallsBackToTheDefaultWithAnInvalidNotice, ST05_Req5_ARetiredToteThatIsNotThisPlansDefaultIsStillRefused |

**Code review (medium)** found 8 issues, all in this diff. Each fix got a failing test first:
- *Important:* a retired default tote sent back from a shared URL gave a pointless "X replaced by X" notice. Fixed: the plan's defaults are accepted options (see Decisions).
- *Important:* a null, blank or repeated `StockIds` entry passed registration and then failed every configure call. Now refused at startup (`ST05_Req2_BadStockIdsFailRegistration`).
- A null schema hid a null `StockIds` (early exit). Now both are reported (`ST05_AC3_NullSchemaAndNullStockIdsAreBothReported`).
- A null message from `Validate` gave a bare `NullReferenceException`. Now a plan-named error (`ST05_Req2_ANullValidationMessageFailsNamingThePlan`).
- The engine relied on `PlanCatalog`'s startup check for unsupported catalogs. It now checks too (`ST05_Req5_AnUnsupportedCatalogFromAnotherCatalogImplementationFailsNamingThePlan`).
- `ConfigureResult`'s null checks all said parameter `value`. They now name the argument (`ST05_Req5_ConfigureResultNamesTheMissingArgument`).
- The AC10 test also banned `IPlanGenerator` implementations from Core, but CLAUDE.md §3 puts real plans in Core. It now bans only reference-data providers in Core, and still checks that the fakes live in the test project.
- A blank plan `Name` or `Category` is now refused at startup (`ST05_Req1_BlankNameOrCategoryFailsRegistration`).

| AC | Proven by |
|---|---|
| ST-05.AC1 | `PlanCatalogTests.ST05_AC1_ListReturnsTheRegisteredPlanOnceWithItsIdentity` |
| ST-05.AC2 | `PlanCatalogTests.ST05_AC2_GetWithoutAVersionReturnsTheLatest`, `ST05_AC2_LatestIsTheHighestVersionWhateverTheRegistrationOrder` |
| ST-05.AC3 | `PlanCatalogTests.ST05_AC3_DuplicateIdAndVersionFailsNamingThePlan`, `ST05_AC3_SchemaFailingItsSelfCheckFailsNamingThePlanAndProblem`, `ST05_AC3_EveryProblemIsReportedAtOnce` |
| ST-05.AC4 | `PlanEngineTests.ST05_AC4_UnknownPlanOrVersionIsNotFound` (5 cases: unknown id, unknown id + version, unknown version, version 0, wrong case) |
| ST-05.AC5 | `PlanEngineTests.ST05_AC5_SlightlyWideIsOkWithAWarningAndAResult` |
| ST-05.AC6 | `PlanEngineTests.ST05_AC6_TooWideIsInvalidWithTheErrorAndNoResult` |
| ST-05.AC7 | `PlanEngineTests.ST05_AC7_SameInputsTwiceGiveIdenticalResultsThatPassTheChecker`, `ST05_AC7_TheJsonComparisonSeesEveryPartOfTheResult` |
| ST-05.AC8 | `PlanEngineTests.ST05_AC8_AToteCatalogRefPutsThatTotesSpecInTheSnapshot`, `ST05_AC8_CustomPutsNoToteInTheSnapshot`, `ST05_AC8_TheDefaultToteIsInTheSnapshotWhenNoneIsSent`, `ST05_AC8_TheSnapshotDrivesTheResult` |
| ST-05.AC9 | `PlanEngineTests.ST05_AC9_RetiredToteFallsBackToTheDefaultWithAnInvalidNotice` |
| ST-05.AC10 | `EngineArchitectureTests.ST05_AC10_CoreReferencesNoPackagesOrProjects`, `ST05_AC10_TheFakePlanAndInMemoryProviderLiveInTheTestProject`, `ST05_AC10_CoreHasNoReferenceDataProviderOfItsOwn` (plus ST-02's `ArchitectureTests`) |

Requirement details the ACs don't name are tested as `ST05_Req<n>_*`: `id@version` text, kebab-case ids and version ≥ 1, `List()` order, missing lookups, unsupported catalogs (top level and in groups), notices returned with `Invalid`, `Generate` not called on errors and called once on warnings, the plan given the same snapshot that is returned, version selection, unknown totes, retired default totes, catalog refs in groups and hidden ones, missing reference data, the literal Req 5 signature, and `test-shelf` results passing `PlanResultChecker` across its input range (`ST05_Req6_*`).

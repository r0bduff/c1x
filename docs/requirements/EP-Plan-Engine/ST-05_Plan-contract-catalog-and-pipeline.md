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
(none)

## Implementation notes
(filled in by the build agent)

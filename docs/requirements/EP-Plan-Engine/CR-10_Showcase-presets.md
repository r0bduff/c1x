# CR-10: Plans can name a few showcase builds

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-05, ST-08) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | none |
| Design refs | EP-Model-Viewer MV-D12; EP-Configurator epic "Showcase presets" (moved to 0.3.0) |

## Intent
To let each plan name a few example builds, so the home page can show visitors what "configurable" means without any plan-specific front-end code, because the home page must work for every plan, and the plan is the only thing that knows which builds are worth showing.

## What changes
- ST-05 said a plan declares identity, schema and generation. Now it may also declare up to 4 showcase presets (name + inputs).
- ST-08 said `GET /api/v1/plans/{id}` returns the plan and its schema. Now it also returns `showcase: [{ name, inputs }]` (empty list when none).

## Definition of done
This story is complete when a plan can declare up to 4 named presets, the plan endpoint returns them, and a test proves every preset of every plan configures without errors.

## Verified when
1. `GET /api/v1/plans/{id}` shows a `showcase` list (empty for a plan with none).
2. A plan declaring 5 presets fails at startup with a clear message.
3. A preset whose inputs give an error fails the test suite, naming the plan and preset.

## Requirements
1. Plan contract: optional showcase presets, each a display name (1–40 characters) and an input set. At most 4; names unique per plan. Default: none.
2. Registration self-check (ST-04 style): more than 4, a duplicate name, or an input key not in the schema throws at startup.
3. A test over every registered plan configures each preset and asserts no error messages (warnings allowed) and no notices (preset inputs must be exact).
4. `GET /api/v1/plans/{id}` returns `showcase` in declared order; the OpenAPI document and generated client include it.
5. Not in this story: any plan's presets (each plan's own story), the home page (EP-Model-Viewer ST-08).

## Assumptions
- EP-Plan-Engine ST-04, ST-05 and ST-08 are released (0.1.0).

## Acceptance criteria
1. **CR-10.AC1** Given a test plan with 2 presets, when its endpoint is read, then `showcase` lists both, in order, with name and inputs.
2. **CR-10.AC2** Given a plan with none, then `showcase` is `[]`.
3. **CR-10.AC3** Given 5 presets, a duplicate name or an unknown input key, when the plan registers, then startup fails with a message naming the plan and the problem.
4. **CR-10.AC4** Given a preset whose inputs produce an error or a notice, when the preset test runs, then it fails naming the plan and the preset.

## Questions
(none)

## Implementation notes
Built on `story/EP-Plan-Engine/CR-10` off `release/0.3.0`.

**What was built**
- `Plans.Core/Engine/ShowcasePreset.cs`: `Name` and `Inputs` (text by input key), with the limits (4 per plan, 40 characters).
- `IPlanGenerator.Showcase`: a default interface member returning an empty list, so a plan with no presets writes nothing.
- `PlanCatalog`: refuses at startup more than 4 presets, a duplicate or out-of-range name, an unknown input key, a repeating-group key, null entries and blank values (blank would silently become the default).
- `GET /api/v1/plans/{id}`: `showcase` (`ShowcasePresetDto`) in declared order, in the OpenAPI document.
- `ShowcaseCheck` (`Plans.Core.Tests`): configures every preset of the plans given and lists errors and notices. `Plans.Data.Tests/ShowcasePresetTests.cs` runs it over every plan `AddPlans()` registers, against the seeded reference rows (no database needed). So `Plans.Data.Tests` now references `Plans.Core.Tests`.

**Decisions the story left open**
- Names that differ only in case ("Small", "small") count as duplicates. A name of only spaces counts as empty, and a name with spaces at either end is refused.
- Preset inputs are single values only, matching `{ name, inputs }`. Repeating groups can't be preset; no plan uses one yet (PE-D11).
- "Exact" (Req 3) also means each preset value survives configure unchanged: the preset test fails a value for an input hidden by another input (ST-04 drops it without a notice) and a value not written as the canonical inputs write it (`24.0` for `24`). Added in review.

**Not done here**
- Req 4's "generated client include it": there is no generated client yet. EP-Model-Viewer ST-01 creates it from this OpenAPI document, which already has `showcase`.
- No plan declares presets yet (Req 5), so the registered-plans test has nothing to check until one does.

| AC | Proven by |
|---|---|
| CR-10.AC1 | `DescribePlanTests.CR10_AC1_ShowcaseListsEveryPresetInDeclaredOrderWithNameAndInputs` |
| CR-10.AC2 | `DescribePlanTests.CR10_AC2_ShowcaseIsAnEmptyListForAPlanWithNone` |
| CR-10.AC3 | `ShowcaseTests.CR10_AC3_*`, `RegistrationTests.CR10_AC3_FivePresetsStopTheAppAtStartUp` |
| CR-10.AC4 | `ShowcaseTests.CR10_AC4_*`, `ShowcasePresetTests.CR10_AC4_EveryRegisteredPlansPresetsConfigureWithoutErrorsOrNotices` |

Also: `ShowcaseTests.CR10_Req1_*` and `CR10_Req2_*`, and `OpenApiTests.CR10_Req4_ThePlanDetailSchemaHasShowcase`.

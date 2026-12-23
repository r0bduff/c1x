# CR-40: A step can draw its own parts

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ CR-21 steps, CR-30 context parts) |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | CR-21, CR-30, EP-Builds-and-Guide ST-06 (all merged) |
| Design refs | Follow-up #485; concept model `prototypes/power-wall-model/power-wall.js` `steps()` (`layout`) |

## Intent
To let a step show pieces somewhere other than their finished places, such as plywood laid flat on the floor while it is cut, because Robert wants the steps to show that (2026-12-22) and a step today can only look at the finished build.

## Requirements
1. A step may carry `Layout`: a list of parts drawn **instead of** the build for that step only. A layout part has the same fields as a part (id, name, size, position, orientation, cuts, shape, stock, appearance), with role context.
2. A layout part is never counted: not in the cut list, shopping list, sheet layout, extent, letters, exploded view or any part check. It may carry a letter, copied from the piece it stands for.
3. The shared step check fails, naming the step, when a layout is present and empty, or two of its parts share an id.
4. The configure response gains optional `layout` on a step (an array in the same shape as `parts`). The OpenAPI document and the generated client follow. A step without a layout is unchanged.
5. A paid plan's lock withholds `layout` wherever it withholds step text or parts.
6. Not in this change: any plan using it, or drawing it (EP-Builds-and-Guide CR-16).

## Acceptance criteria
1. **CR-40.AC1** Given a test plan whose step 2 has a two-part layout, then step 2's `layout` has those two parts and step 1 has none.
2. **CR-40.AC2** Given that plan, then its parts, cut list, shopping list and extent equal those of the same plan without the layout.
3. **CR-40.AC3** Given an empty layout or a repeated id, then the shared step check fails naming the step.
4. **CR-40.AC4** Given every existing golden case, then the response is unchanged.
5. **CR-40.AC5** Given a visitor the lock refuses, then no `layout` is sent.

## Questions
(none)

## Implementation notes
Built on `story/EP-Plan-Engine/CR-40`.

**What was built**
- `AssemblyStep.Layout` (`src/Plans.Core/Results/PlanResult.cs`): optional list of `Part`s; null draws the build. Layout parts are not in `PlanResult.Parts`, so the cut list, shopping list, sheet layout, extent and part checks never see them.
- The shared step check (`PlanResultChecker`, `CheckRule.StepText`) fails an empty layout or a repeated id, naming the step. It runs whether or not the plan has step words.
- The lock (`LockedPreview`) removes `layout`. `AssemblyStepDto` sends it as optional `layout`, in the `parts` shape; `openapi.json` and `schema.ts` regenerated.
- Test plan: `TestShelfPlan.StepLayout = true` lays the two sides flat in step 2.

**Choices the story left open**
- "With role context": the step sets role `context` on every layout part and clears its step, explode offset and movement, so a plan can copy a finished piece without them following it.
- "A letter, copied from the piece it stands for": the engine gives a layout part the plan's letter for its part number. A part number with no letter keeps whatever the plan set.
- Ids need only be unique within one layout; they may match ids in the build or in another step's layout.

**Acceptance criteria to tests**

| AC | Test(s) |
|---|---|
| CR-40.AC1 | `StepLayoutApiTests.CR40_AC1_Step2HasItsTwoLayoutPartsAndStep1HasNone` |
| CR-40.AC2 | `StepLayoutApiTests.CR40_AC2_AndAC4_NothingButTheStepChanges` |
| CR-40.AC3 | `StepLayoutTests.CR40_AC3_*` |
| CR-40.AC4 | the existing golden-case and response fixture tests, unchanged; `CR40_AC2_AndAC4_...` |
| CR-40.AC5 | `StepLayoutApiTests.CR40_AC5_TheLockedPreviewSendsNoLayout` |

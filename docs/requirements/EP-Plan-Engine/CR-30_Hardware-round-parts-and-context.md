# CR-30: Hardware, round reference parts and context parts

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, CR-B reference groups) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | CR-37 (the glazing stock row that `Clear` checks against) |
| Design refs | Release plan item 30; concept models `power-wall.js` (drills, batteries, chargers), `file-cabinet-bench.js` (cabinets, saw), `cold-frame.js` (lid hinges); the power wall's stud screw heads and context studs (PW-D26); PE-D8 (plan-agnostic look); 0.6.0 dev review (2026-12-16: optional step, hardware groups, a Clear look for glazing) |

## Intent
To let a plan show the things around a build the way they look, hardware in metal, round things round, and the wall and studs it hangs on, so the 0.6 plans read as real objects on a phone, because today every part is a wood-coloured or tote-coloured box and the power tool wall's drills and the cold frame's lid hinges look like blocks.

## What changes
- **ST-03** gave parts two roles, `Cut` and `Reference`. Two roles are added: **`Hardware`** (bought, fastened in: hinges, lag screw heads, casters) and **`Context`** (shown so the build makes sense, never bought or built: the wall, the studs, a car bumper).
- Parts gain an optional **`Shape`**: `Box` (default, today's look) or `Cylinder` (round along the part's length: a drill grip, a lag head, a caster wheel, a dowel).
- `Appearance` gains **`Metal`** (hardware), **`Wall`** (context: a light outline the viewer draws faint) and **`Clear`** (a cut glazing panel the viewer draws see-through, like the cold frame's corrugated polycarbonate roof panels).

## Already built, kept as is
`PartRole`, `Appearance`, `Group` (one reference object made of several boxes counts once), container hints and the checker. The new values are added to the same enums and records; nothing about cut parts changes.

## Definition of done
This change is complete when a plan can return hardware, round and context parts, the configure response carries their role, shape and look, and the lists, extent and checks treat each role the right way.

## Verified when
1. A test plan with a cylinder hardware part, a reference drill made of three grouped boxes and two context studs configures with every role, shape and appearance in the response.
2. Its cut list has no hardware or context rows; its overall size and framing ignore the context parts.
3. The tote wall's response and golden cases are unchanged.

## Requirements
1. **Roles.** `Hardware`: never cut, never in the cut list, never on a board layout; counted by the plan's hardware lines in the shopping list (CR-25), not from parts. `Context`: never cut, bought or counted; left out of the overall size (CR-11) and of framing, so a long wall doesn't shrink the model on a phone; drawn by the viewer behind everything (EP-Model-Viewer CR-18). `Cut` stays as it is. `Reference` parts that aren't catalogue items (a plan's drills, batteries, a miter saw) make no shopping list line and need no price: CR-25's reference group lists only items the reference data holds (the totes), and its missing-price check covers only those.
2. **Shape.** `Cylinder` is the round solid inside the part's blank, its axis along the part's length; its diameter is the smaller of width and thickness. Only `Reference`, `Hardware` and `Context` parts may be cylinders; a cut part that is a cylinder fails the check (dowels come with 0.9's curved cuts if a plan needs them).
3. **Appearance.** `Metal` only on hardware; `Wall` only on context; `Clear` only on a cut part whose stock row is marked `Glazing` (CR-37, which seeds the corrugated polycarbonate roof panels); the checker refuses other pairings. A `Clear` part is cut and listed like any sheet part: it is in the cut list and on the sheet layout. Reference objects keep `ReferenceBody` and `ReferenceAccent` (PE-D8: no per-plan colours).
4. **Steps: `Part.Step` becomes optional.** Today `Step` is required on every part. It becomes `int?` in `Plans.Core`, nullable `step` in the configure response, the OpenAPI document and the generated client, and every viewer and guide reader of it (watch-it-build, step highlight, the build page's step lists) treats a missing step as "always shown, never animated". Cut and reference parts must still have a step (the checker refuses one without); hardware may name the step that fastens it (it then appears with its step, like a cut part) or leave it empty; context parts must have none (the checker refuses a context part with a step).
5. **Groups.** Today the checker refuses a group on anything but a reference part (`GroupConsistency`). It now accepts groups on reference **and hardware** parts (a hinge's two leaves, a drawer slide's two rails), still refuses them on cut and context parts, and still requires one part number, stock and step across a group. A group may mix boxes and cylinders (a drill's grip is a cylinder, its head a box). A group never spans roles.
6. **API.** Parts gain `shape` (`box` or `cylinder`), and `role` and `appearance` gain the new values. The OpenAPI document and the generated client follow.
7. Not in this change: rounded corners, per-plan colours, textures or labels on reference parts, curved cut parts, and drawing any of these (EP-Model-Viewer CR-18).

## Assumptions
- Hardware counts in the shopping list come from each plan's own hardware lines (CR-25), so drawing a hinge never changes a count.

## Acceptance criteria
1. **CR-30.AC1** Given the test plan, when configured, then the hinge part has role `hardware`, shape `cylinder`, appearance `metal`, and the studs have role `context`, appearance `wall` and no step.
2. **CR-30.AC2** Given the same plan, then its cut list and board layout hold only cut parts.
3. **CR-30.AC3** Given context studs 120 in long beside a build 48 in wide, then the overall size (CR-11) is the build's, not the studs'.
4. **CR-30.AC4** Given a cut part with shape `cylinder`, or a hardware part with appearance `wall`, then the result check fails naming the part.
5. **CR-30.AC5** Given a reference group of one cylinder and two boxes, then it counts once wherever reference objects are counted. It adds no shopping list line and needs no price row.
6. **CR-30.AC6** Given the tote wall, then its configure response and golden cases are unchanged apart from `shape: box` on each part.
7. **CR-30.AC7** Given the committed OpenAPI document, then it describes the new values and `step` as nullable, and the generated client compiles.
8. **CR-30.AC8** Given a context part with a step, or a cut or reference part without one, then the check fails naming the part; given a hardware part with no step, then it passes and the viewer shows it from the start of watch-it-build.
9. **CR-30.AC9** Given a hinge made of two hardware leaves in one group, then the check passes; given a group of two cut parts, then it fails as today.
10. **CR-30.AC10** Given a cut roof panel on `poly-corrugated-8ft` with appearance `clear`, then the check passes and the panel is in the cut list; given `clear` on a 2x4 or on a reference part, then the check fails naming the part.

## Questions
(none)

## Implementation notes
**What was built**
- `Plans.Core/Results`: `PartRole` gains `Hardware` and `Context`; `Appearance` gains `Metal`, `Wall` and `Clear`; new `PartShape` (`Box` default, `Cylinder`); `Part.Step` is `int?`.
- `PlanResult.Extent` leaves context parts out (null when there is nothing else).
- `PlanResultChecker`: new `CheckRule.RoleRules` (cylinder, metal, wall, clear, step by role); groups allow reference and hardware parts of one role.
- API: `shape` on each part, nullable `step`; OpenAPI document, client and tote wall fixtures regenerated.
- Web readers of `step`: a build-step still keeps a part with no step; watch-it-build already left it in place (it is in no step), and load-in order treats it as first.

**Decisions the story left open**
- `Shape` is part of part-number identity: a box and a cylinder of the same size may have different numbers, and may not share one.
- `Clear` fails when the checker has no reference data, because the stock can't be shown to be glazing. Plan tests pass the reference data.
- A hardware part with a step is listed in that step's part numbers, like a cut part (rule 2.7).

**Added in review**
- EP-Cut-Optimizer/ST-02 merged first, so a clear panel is on the sheet layout and has a shopping line; the AC1 and AC2 tests check it.
- The exploded view (EP-Builds-and-Guide/ST-07) leaves context parts out of its camera frame, like the overall size.
- The build page and step player count a group once in a step's parts list (AC5).

**Not done**
- Drawing the new shapes and looks is EP-Model-Viewer CR-18. Until then they draw as wood-coloured boxes, and the 2D drawing leaves hardware and context out.

**AC → test**

| AC | Test |
|---|---|
| 1 | `ContextPartsApiTests.CR30_AC1_RolesShapesAndLooksAreInTheResponse` |
| 2 | `ContextPartsTests.CR30_AC2_TheBoardLayoutHoldsOnlyCutParts` |
| 3 | `ContextPartsTests.CR30_AC3_ContextPartsAreLeftOutOfTheOverallSize` |
| 4 | `ContextPartsTests.CR30_AC4_ACutCylinderAndWallHardwareFail` |
| 5 | `ContextPartsTests.CR30_AC5_AGroupedDrillCountsOnce`; no shopping line: the AC1 API test |
| 6 | `ContextPartsApiTests.CR30_AC6_EveryToteWallPartIsABox`; tote wall golden tests unchanged |
| 7 | `ContextPartsApiTests.CR30_AC7_OpenApiDescribesTheNewValuesAndANullableStep`; web build and `api client` check |
| 8 | `ContextPartsTests.CR30_AC8_StepsFitTheRole`; `CR30_AC8` in `model-stage-watch.spec.ts` |
| 9 | `ContextPartsTests.CR30_AC9_HardwareGroupsPassAndCutGroupsFail` |
| 10 | `ContextPartsTests.CR30_AC10_ClearIsOnlyForACutPartOnGlazing` |

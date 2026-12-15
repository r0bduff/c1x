# CR-30: Hardware, round reference parts and context parts

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, CR-B reference groups) |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | Release plan item 30; concept models `power-wall.js` (drills, batteries, chargers), `fold-down-bench.js` (piano hinge, lag screw heads, wall and studs), `file-cabinet-bench.js` (cabinets, saw); PE-D8 (plan-agnostic look) |

## Intent
To let a plan show the things around a build the way they look, hardware in metal, round things round, and the wall and studs it hangs on, so the 0.6 plans read as real objects on a phone, because today every part is a wood-coloured or tote-coloured box and the power tool wall's drills and the bench's hinges look like blocks.

## What changes
- **ST-03** gave parts two roles, `Cut` and `Reference`. Two roles are added: **`Hardware`** (bought, fastened in: hinges, lag screw heads, casters) and **`Context`** (shown so the build makes sense, never bought or built: the wall, the studs, a car bumper).
- Parts gain an optional **`Shape`**: `Box` (default, today's look) or `Cylinder` (round along the part's length: a drill grip, a lag head, a caster wheel, a dowel).
- `Appearance` gains **`Metal`** (hardware) and **`Wall`** (context: a light outline the viewer draws faint).

## Already built, kept as is
`PartRole`, `Appearance`, `Group` (one reference object made of several boxes counts once), container hints and the checker. The new values are added to the same enums and records; nothing about cut parts changes.

## Definition of done
This change is complete when a plan can return hardware, round and context parts, the configure response carries their role, shape and look, and the lists, extent and checks treat each role the right way.

## Verified when
1. A test plan with a cylinder hardware part, a reference drill made of three grouped boxes and two context studs configures with every role, shape and appearance in the response.
2. Its cut list has no hardware or context rows; its overall size and framing ignore the context parts.
3. The tote wall's response and golden cases are unchanged.

## Requirements
1. **Roles.** `Hardware`: never cut, never in the cut list, never on a board layout; counted by the plan's hardware lines in the shopping list (CR-25), not from parts. `Context`: never cut, bought or counted; left out of the overall size (CR-11) and of framing, so a long wall doesn't shrink the model on a phone; drawn by the viewer behind everything (EP-Model-Viewer CR-18). `Reference` and `Cut` stay as they are.
2. **Shape.** `Cylinder` is the round solid inside the part's blank, its axis along the part's length; its diameter is the smaller of width and thickness. Only `Reference`, `Hardware` and `Context` parts may be cylinders; a cut part that is a cylinder fails the check (dowels come with 0.9's curved cuts if a plan needs them).
3. **Appearance.** `Metal` only on hardware; `Wall` only on context; the checker refuses other pairings. Reference objects keep `ReferenceBody` and `ReferenceAccent` (PE-D8: no per-plan colours).
4. **Steps.** Hardware may name the step that fastens it (it then appears with its step, like a cut part). Context parts have no step and are always shown.
5. **Groups.** A group may mix boxes and cylinders (a drill's grip is a cylinder, its head a box). A group never spans roles.
6. **API.** Parts gain `shape` (`box` or `cylinder`), and `role` and `appearance` gain the new values. The OpenAPI document and the generated client follow.
7. Not in this change: rounded corners, per-plan colours, textures or labels on reference parts, curved cut parts, and drawing any of these (EP-Model-Viewer CR-18).

## Assumptions
- Hardware counts in the shopping list come from each plan's own hardware lines (CR-25), so drawing a hinge never changes a count.

## Acceptance criteria
1. **CR-30.AC1** Given the test plan, when configured, then the hinge part has role `hardware`, shape `cylinder`, appearance `metal`, and the studs have role `context`, appearance `wall` and no step.
2. **CR-30.AC2** Given the same plan, then its cut list and board layout hold only cut parts.
3. **CR-30.AC3** Given context studs 120 in long beside a build 48 in wide, then the overall size (CR-11) is the build's, not the studs'.
4. **CR-30.AC4** Given a cut part with shape `cylinder`, or a hardware part with appearance `wall`, then the result check fails naming the part.
5. **CR-30.AC5** Given a reference group of one cylinder and two boxes, then it counts once wherever reference objects are counted.
6. **CR-30.AC6** Given the tote wall, then its configure response and golden cases are unchanged apart from `shape: box` on each part.
7. **CR-30.AC7** Given the committed OpenAPI document, then it describes the new values and the generated client compiles.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

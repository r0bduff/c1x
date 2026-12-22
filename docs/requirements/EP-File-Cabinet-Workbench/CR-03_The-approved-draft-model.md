# CR-03: The workbench drawn as the approved draft

| Field | Value |
|---|---|
| Epic | EP-File-Cabinet-Workbench |
| Type | Change request (→ ST-01) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine/CR-38 (the `metal`, `bright-metal`, `reference-dark`, `mdf` and `laminate` looks, `Rounded` and `Profile` shapes) |
| Design refs | FC-D56 (replaces FC-D48's "reference parts stay stand-ins" and ST-01's charcoal note); FC-D42 (orange where makers colour); FC-D33 (every cabinet the same); [reference/file-cabinet-workbench.draft.js](reference/file-cabinet-workbench.draft.js), the model behind Robert's approved draft page "File cabinet workbench: 0.6.0 plan draft", with [reference/README.md](reference/README.md) on how to read it |

## Intent
To give the workbench the looks and the cabinets, miter saw and shop vac of the 3D draft Robert approved, so the model on the plan page, the build page and the step player is the one he signed off, because in 0.6 UAT he found the outdated stand-ins with charcoal cabinets and a pale counter instead.

## What changes
- **ST-01 Req 7** gave every sheet part the `sheet` look. The MDF top (Q) and saw shelf (E) now use `mdf`, and the laminate tops (F, and its halves) and the saw shelf laminate (G) use `laminate`. Plywood, 2x4, 4x4 and 1x2 parts are unchanged.
- **ST-01 Req 8** drew the cabinets, saw and vac as charcoal stand-ins with orange pulls (its implementation note: "everything else is charcoal"). They are now the draft's `cabinet()`, `saw3d()` and `vac()` objects, part for part, with the draft's sizes and positions, mapped to engine looks and shapes by Req 3 below.
- **ST-01.AC12**: the hanging files in the first cabinet's file drawer also name the `drawer` slide.

## Already built, kept as is
Every cut part's size, position, letter, part number, explode offset and step; the golden cases' cut lists, summaries, steps, hardware and validation; the drawer slide (FC-D14); the steps that work on the cabinets, saw and vac (they match by the `u{n}-cabinet-`, `saw-` and `vac-` id prefixes, which stay).

## Definition of done
This change is complete when the default workbench's configure response draws, in the viewer, as the approved draft does: grey steel cabinets with silver pulls, a dark laminate counter on brown MDF, the silver and orange sliding miter saw and the orange shop vac.

## Verified when
1. On UAT, the workbench plan page shows grey steel cabinets with silver pulls and locks, and a near-black laminate counter edged with pine trim.
2. The miter saw in the station has a silver base, tall fences, twin rails, an orange motor and D-handle and a black dust bag; the vac has an orange tub, charcoal lid and black head with an orange handle.
3. Open slides the first cabinet's file drawer out with its hanging files.

## Requirements
1. **Port the draft's objects.** In `FileCabinetWorkbenchGenerator`, replace `AddCabinets`, `AddSaw` and `AddVac` with the draft's `cabinet()`, `saw3d()` and `vac()` (`reference/file-cabinet-workbench.draft.js`): every box, cylinder, rounded box and profile, with its min, size, axis, radius, outline and holes, worked out from the geometry helper exactly as the draft works them out from `g` (reference/README.md maps the names: `g.xa` is `TrimThickness + BoxWidth`, `g.ss` is `ShelfSurface`, `g.depth` is `OverallDepth`, `g.H` is `CounterHeight`, and so on). Same group, part number, name, stock, role, explode offset and assemble style as today: cabinets `Q-01` "File cabinet" slide in (0, 0, 0); saw `M-01` "Miter saw" drops (0, 10, 0); vac `V-01` "Shop vac" slides in (0, 0, 14).
2. **Every cabinet the same (FC-D33).** Every cabinet gets the body, three fronts, three pulls, the lock, the file drawer's box **and the hanging files** inside it, so all cabinets stay one part number. In the first unit's first cabinet, the file drawer's front, pull, box and files name the `drawer` slide; nothing else does.
3. **Looks.** Each draft colour maps to one engine look (PE-D8: the viewer owns the colours):
   | Draft colour | Used for | Look |
   |---|---|---|
   | `steel` 8A8E93, `face` 969A9F, drawer box 6E7176, `cast` 9A9EA3, `guardGrey` 7F8388 | cabinet body, fronts, file drawer box; saw turntable, miter arm, pivot, upper guard | `metal` |
   | `chrome` C9CCD0, `alu` C3C6CA, saw `steel` D8DBDE | cabinet pulls and lock; saw base, wings, fences, back stop, housing, bracket, arm, motor mount, carry tubes, rails, blade, scale | `bright-metal` |
   | `black` 1E1F21 and 1C1D1F, hose 111213, lower guard 2A2C2F | saw feet, kerf slot, grips, miter handle, ribs, hub, motor cap, vents, trigger, chute, dust bag; vac base, feet, wheels, drain, badge, port, latches, head, handle posts; the hose | `reference-dark` |
   | lid 4D5157, teeth 3D4044 | vac lid; blade teeth ring | `reference-body` |
   | orange F47A3C, red C8312B | saw kerf plate, bevel scale, guard bands, motor, D-handle, miter and bevel locks; vac tub, switch, carry handle; every fourth hanging file | `reference-accent` (FC-D42: C1X orange in place of a maker's colours, red included) |
   | file paper D8C9A3 | the other hanging files | `sheet` |
   | `mdf` material, laminate 2B2D31 | MDF top and saw shelf; laminate tops and saw shelf laminate | `mdf`, `laminate` (cut parts, Req above) |
4. **Shapes.** A draft `cylinder` is an engine `Cylinder` along the same axis; `rounded` is `Rounded` with the draft's radius; `profile` is `Profile` with the draft's plane, points and holes, its box the draft's min and size. The lower guard's see-through look is dropped (it draws solid `reference-dark`).
5. **Ids**, stable across sizes, the draft's with plain suffixes: left is the draft's −1 side, right its +1, numbers run in the draft's loop order from 1. Saw: `saw-base`, `saw-foot-1` … `-4`, `saw-wing-left`, `-right`, `saw-turntable`, `saw-scale`, `saw-miter-arm`, `saw-kerf-plate`, `saw-kerf-slot`, `saw-miter-lock`, `saw-miter-handle`, `saw-tube-1` … `-4`, `saw-grip-left`, `-right`, `saw-fence-left`, `-right`, `saw-stop-left`, `-right`, `saw-pivot`, `saw-bevel-scale`, `saw-bevel-lock-left`, `-right`, `saw-housing`, `saw-rail-left`, `-right`, `saw-bracket`, `saw-arm`, `saw-blade`, `saw-teeth`, `saw-guard`, `saw-guard-band-left`, `-right`, `saw-lower-guard`, `saw-rib-1` … `-5`, `saw-hub`, `saw-motor-mount`, `saw-motor`, `saw-motor-cap`, `saw-vent-1` … `-3`, `saw-handle`, `saw-trigger`, `saw-chute`, `saw-chute-elbow`, `saw-dust-bag`. Vac: `vac-base`, `vac-foot-1` … `-4`, `vac-wheel-1` … `-4`, `vac-tub-low`, `vac-tub-high`, `vac-tub-rim`, `vac-drain`, `vac-badge`, `vac-port`, `vac-hose-out`, `vac-hose-down`, `vac-hose-floor`, `vac-lid`, `vac-lid-top`, `vac-latch-left`, `-right`, `vac-head`, `vac-head-nose`, `vac-switch`, `vac-handle-back`, `vac-handle-front`, `vac-handle`. Cabinets keep `u{n}-cabinet-{k}-body`, `-front-1` … `-3`, `-pull-1` … `-3`, `-lock`, `-drawer`, and add `-file-1` … `-file-N`.
6. **Inside the build's footprint.** No reference part may reach in front of the build (Z past `OverallDepth`) or behind it (Z below 0). The draft's vac hose would at some depths, so the vac's centre is `zc = min(max(D/2 + 1, 11), OverallDepth − 14.25)` (its hose front 1/4 in inside the front), which also keeps its back at or above Z 0 across the depth range.
7. **Under the saw shelf.** The vac stands under the shelf. Where its full height (27.8 in) would come within 1 in of the shelf's underside (`ShelfBottom`), the whole vac scales down uniformly about the centre of its base so its top is 1 in below the shelf (fixes ST-01's "Not done" note about the handle in the shelf).
8. **Overall size.** The extent now includes the bigger saw, so the plan page's size line reports the saw's height (about 57 5/8 in at the default, was 51 1/2). The summary's counter height is unchanged.
9. **Tests.** Golden cases unchanged: reference parts still count one per cabinet, saw and vac. Add tests: every part passes the checker (CR-38's rules); FC-GC-01's cabinet parts use `metal` and `bright-metal` only and its MDF and laminate parts `mdf` and `laminate`; every reference part's Z range is inside 0 to `OverallDepth` and the vac's top is at least 1 in below `ShelfBottom`, in every golden case; the saw's `saw-turntable` top meets `CounterHeight` within 1/32 (FC-D11) in FC-GC-01, FC-GC-05 and FC-GC-06; and a spot check of five saw and vac parts' min and size against the draft at the default inputs, within 0.001 in.
10. Not in this change: any cut part, step text or hardware; the viewer (EP-Model-Viewer CR-19 draws the new looks and shapes); see-through parts.

## Assumptions
- EP-Plan-Engine CR-38 is merged. EP-Model-Viewer CR-19 can merge before or after this; until it does, the viewer draws the new shapes as boxes.
- The approved draft is the copy in `reference/` (the online page's version of 2026-12-18, the same model file as Robert's PC copy marked "approved").

## Acceptance criteria
1. **CR-03.AC1** Given FC-GC-01, then every `u{n}-cabinet-` part's look is `metal` or `bright-metal` (`-file-` parts `sheet` or `reference-accent`), and `u1-mdf`, `u2-mdf`, `station-shelf` are `mdf` and every laminate part is `laminate`.
2. **CR-03.AC2** Given FC-GC-01, then the saw has exactly the Req 5 saw ids and the vac exactly its vac ids, each with the look Req 3 gives it.
3. **CR-03.AC3** Given FC-GC-01, then `saw-base`, `saw-motor`, `saw-handle` (with one hole), `vac-tub-low` and `vac-head` match the draft's `generate()` output at the draft's default inputs in shape, min and size within 0.001 in (reference values worked out from the draft and written into the test, with the draft line they came from).
4. **CR-03.AC4** Given every golden case, then no reference part reaches past `OverallDepth` or below Z 0, and when a vac is present its top is at least 1 in below `ShelfBottom`.
5. **CR-03.AC5** Given FC-GC-01, then exactly the first unit's first cabinet's file drawer front, pull, box and hanging files name the `drawer` slide, and every cabinet has the same set of part suffixes.
6. **CR-03.AC6** Given every golden case, then `expected.reference`, the cut list, the summary, the steps and the hardware still match, and the result passes `PlanResultChecker`.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

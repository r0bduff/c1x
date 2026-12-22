# CR-38: Looks and shapes for bought things and sheet tops

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, CR-30) |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | none (CR-30 is merged) |
| Design refs | PE-D8 (looks by name, never per-plan colours), PE-D35; Robert's approved workbench draft (EP-File-Cabinet-Workbench `reference/`); EP-Model-Viewer CR-19 draws what this adds |

## Intent
To let a plan describe steel cabinets, a silver saw, black plastic, MDF and a dark laminate top, and rounded or outlined shapes, so the 3D model can look like the approved workbench draft, because Robert reviewed the 0.6 UAT build and the workbench looked like an old stand-in with the wrong cabinet colour.

## What changes
- **ST-03 / CR-30** gave a part six looks for cut and reference parts (`lumber`, `lumber-treated`, `sheet`, `container`, `reference-body`, `reference-accent`), `metal` for hardware only, and two shapes (`box`, `cylinder`). It now has four more looks, `metal` is allowed on reference parts, and reference and hardware parts can be `rounded` or a `profile`.

## Already built, kept as is
`Part`, `PartDto`, `PlanResultChecker` and the generated TypeScript client. Every existing plan's response is unchanged byte for byte.

## Definition of done
This change is complete when a plan can mark parts with the new looks and shapes, the checker refuses them where they don't belong, and the API and generated client carry them.

## Verified when
1. A test plan with a rounded saw base, a profile fence, a `bright-metal` pull, a `reference-dark` grip, an `mdf` top and a `laminate` face configures through the API and passes the checker.
2. The same plan with a rounded cut part is refused by the checker.
3. The tote wall's golden-case responses are unchanged.

## Requirements
1. **New looks** (`Appearance`, kebab-case in JSON like the others):
   - `mdf`: MDF. Cut sheet parts only.
   - `laminate`: plastic laminate. Cut sheet parts only.
   - `bright-metal`: polished or bare metal (chrome pulls, an aluminium saw base, a blade). Reference and hardware parts.
   - `reference-dark`: black plastic and rubber on bought things (grips, feet, a hose). Reference parts only.
2. **`metal` on reference parts.** `metal` (painted or cast steel: a file cabinet, a saw's turntable) is allowed on reference parts as well as hardware. Cut and context parts still can't use it.
3. **Rounded shape.** `PartShape.Rounded`: the part's box with every edge rounded by `Radius` (new optional decimal, inches). Radius is required for `Rounded`, more than 0 and at most half the part's smallest size; absent on every other shape.
4. **Profile shape.** `PartShape.Profile` with a new optional `Profile`: `Plane` (`xy`, `xz` or `zy`: the two world axes the outline is drawn in, first axis first), `Points` (at least three `[a, b]` pairs in world inches, in order round the outline) and `Holes` (zero or more outlines of at least three points, cut through). The outline is extruded across the part's box on the third axis. Every point lies inside the box on its two axes (within 0.001 in). Required for `Profile`, absent otherwise.
5. **Where shapes go.** `Rounded` and `Profile` are for reference and hardware parts only: cut parts stay boxes (with their cuts), so cut lists and diagrams don't change.
6. **Checker** (CR-30's look rule, one message per broken rule, naming the part): `mdf` or `laminate` on a part that isn't a cut sheet part; `bright-metal` on a cut or context part; `reference-dark` on a part that isn't a reference part; `metal` on a cut or context part; `Rounded` or `Profile` on a cut or context part; a missing, zero or too large radius; a profile with too few points, a point outside the box, or a profile or radius on the wrong shape.
7. **Matching parts** (PE-D7, the checker's same-part-number rule) also compares `Radius` and `Profile`.
8. **API.** `PartDto` carries `radius` and `profile` (omitted when absent, like the other optional fields). The OpenAPI document and the generated client (`web/src/app/api/`) are regenerated so the web build stays green; the viewer ignores the new values until EP-Model-Viewer CR-19.
9. **Recorded test response.** Commit a recorded configure response for a test plan that uses every new look and shape once (the CR-18 recorded-plan pattern), for EP-Model-Viewer CR-19's tests.
10. Not in this change: drawing any of it (EP-Model-Viewer CR-19); the workbench using it (EP-File-Cabinet-Workbench CR-03); colours (the viewer owns them, PE-D8); rounded or profile cut parts; see-through reference parts.

## Assumptions
- CR-30 (looks per role, cylinders, the look checker) is merged in `release/0.6.0`.

## Acceptance criteria
1. **CR-38.AC1** Given a reference part with `metal`, `bright-metal` or `reference-dark`, then the checker passes it; given a cut part with any of the three, then it reports the part.
2. **CR-38.AC2** Given a cut sheet part with `mdf` or `laminate`, then the checker passes it; given a board or a reference part with either, then it reports the part.
3. **CR-38.AC3** Given a reference part 20 × 4 × 17 shaped `Rounded` with radius 0.5, then it passes; with radius 0, 2.5 or none, then each is reported.
4. **CR-38.AC4** Given a reference part shaped `Profile` in plane `xy` with seven points inside its box and one hole, then it passes; with two points, or a point 0.1 in outside its box, then it is reported.
5. **CR-38.AC5** Given a cut part shaped `Rounded` or `Profile`, then it is reported.
6. **CR-38.AC6** Given two parts with one part number that differ only in radius or in profile points, then the same-part-number check reports them.
7. **CR-38.AC7** Given the recorded test plan through `POST /api/v1/plans/{id}/configure`, then the JSON carries `appearance` values `mdf`, `laminate`, `bright-metal`, `reference-dark` and `metal`, `shape` values `rounded` and `profile`, `radius`, and `profile` with `plane`, `points` and `holes`; and the generated client compiles with them.
8. **CR-38.AC8** Given every tote wall golden case, then the configure JSON is unchanged (no `radius` or `profile` keys).

## Questions
(none)

## Implementation notes
(filled in by the build agent)

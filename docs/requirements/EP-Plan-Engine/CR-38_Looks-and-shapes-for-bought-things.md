# CR-38: A shared tool library, and looks for steel and sheet tops

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, ST-07, ST-08, CR-30) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | none (CR-30 is merged) |
| Design refs | PE-D36 (the tool library), PE-D35 (looks), PE-D8; the two tool files in `reference/tools/` (removed 2026-12-27, FC-D63), worked out from Robert's approved workbench draft (EP-File-Cabinet-Workbench `reference/`); EP-Model-Viewer CR-19 draws what this adds |

## Intent
To keep tools (a miter saw, a shop vac, later drills and the like) as a shared library of fixed, stored models with their colours built in, so a plan only says which tool goes where and which way it faces, and every plan that shows a saw shows the same good-looking saw, because Robert wants the approved workbench draft's saw and vac in the app without the engine building them part by part, and new tools should get easier to add over time.

## What changes
- **ST-03 / CR-30** described every reference object as boxes and cylinders the plan builds, with a look on each. A reference part can now instead be a **tool**: one part with `shape: tool`, the tool's id and which way it faces. Its size is the tool's stored footprint. The plan never builds a tool's pieces.
- **ST-07** reference data gains a **tool catalog**: one file per tool, holding its id, version, name, footprint (width, depth, height), named points and its pieces with their colours.
- **ST-08** gains `GET /api/v1/tools/{id}`, which returns a tool's file, so the viewer can draw it.
- Four looks change for parts the plan still builds (CR-30 Req 3 to 5): `mdf` and `laminate` for cut sheet parts, `bright-metal` for reference and hardware parts, and `metal` is allowed on reference parts. File cabinets, which resize with the builder's inputs, stay plan-built and use them.

## Already built, kept as is
`Part`, `PartDto`, `PlanResultChecker`, the reference data provider and the generated TypeScript client. Every existing plan's response is unchanged byte for byte.

## Definition of done
This change is complete when the catalog holds the miter saw and the shop vac from `reference/tools/`, a plan can place either as one part, the API serves both files, and the checker keeps tools and the new looks where they belong.

## Verified when
1. `GET /api/v1/tools/miter-saw-12-slider` returns the saw's file, with its footprint, its table-top point and its 54 pieces.
2. A test plan that places the saw facing the room and the vac turned to face right configures through the API with one part each, sized to their footprints (the vac's width and depth swapped).
3. The tote wall's golden-case responses are unchanged.

## Requirements
1. **Tool files.** Copy `docs/requirements/EP-Plan-Engine/reference/tools/miter-saw-12-slider.json` and `shop-vac-16gal.json` unchanged into `src/Plans.Data/Reference/Tools/`, copied to the build output. A file is: `id` (lowercase kebab), `version` (whole number, raised when a piece changes), `name`, `notes`, `footprint` (`width` along X, `height` along Y, `depth` along Z, inches), optional `points` (named `[x, y, z]`, such as the saw's `tableTop`), and `pieces`. Each piece: `id`, `shape` (`box`, `rounded`, `cylinder` or `profile`), `min` and `size` in the tool's own space (origin at the footprint's back-left-bottom corner, X right, Y up, Z toward the tool's front), `color` (`#RRGGBB`), and optional `metalness`, `roughness`, `opacity`; `rounded` has `radius`; `cylinder` has `axis` (`x`, `y` or `z`, diameter the other two sizes); `profile` has `plane` (`xy`, `xz` or `zy`, first axis first), `points` and `holes`, extruded across the piece's box on the third axis.
2. **Loaded once and checked at startup.** The data layer reads every file in `Reference/Tools/` at startup. The app refuses to start, naming the file and the rule, if a file breaks Req 1: a missing field, two tools with one id, a piece outside the footprint (0.001 in tolerance), a colour that isn't `#RRGGBB`, a radius of 0 or more than half the piece's smallest size, a profile with fewer than three points, or a point outside its piece's box.
3. **Catalog.** `IReferenceDataProvider.ToolById(id)` returns a `ToolSpec` (id, version, name, footprint, points) or null. The engine reads footprints and points from it and never hard-codes a tool's size.
4. **A tool part.** `PartShape.Tool`, with a new optional `Tool` (the tool's id) and `Facing` (`+z`, `-z`, `+x` or `-x`: the way the tool's front points in the build; `+z`, toward the builder, is the default). Role `Reference` only. Its blank is the footprint turned by the facing (for `+x` and `-x` the width and depth swap), `Min` is the blank's low corner, and its appearance is `reference-body` (the viewer uses the tool's own colours). Group, part number, name, explode, assemble, step and `MovesWith` work as for any part.
5. **Helper.** One function plans call to make a tool part from a tool id, a facing, a low corner and the usual part fields, which reads the footprint from the catalog, so no plan works out a tool's size itself.
6. **Checker** (CR-30's look and shape rule, one message per broken rule, naming the part): `Tool` on a part that isn't a reference part; an unknown tool id; a blank that isn't the turned footprint (0.001 in); a `Tool` or `Facing` on a part of another shape. Looks: `mdf` or `laminate` on a part that isn't a cut sheet part; `bright-metal` on a cut or context part; `metal` on a cut or context part.
7. **Matching parts** (PE-D7): two parts with one part number must also have the same tool and facing.
8. **API.**
   - Configure parts carry `tool` and `facing` (omitted when absent, like the other optional fields).
   - `GET /api/v1/tools/{id}` returns the tool file as JSON (camelCase as above), with an `ETag` of the id and version and `Cache-Control: public, max-age=86400`; 404 for an unknown id. It is open to every visitor (a paid plan's tool shapes give nothing away) and rate limited like the plan detail.
   - The OpenAPI document and the generated client (`web/src/app/api/`) are regenerated, so the web build stays green; the viewer ignores the new values until EP-Model-Viewer CR-19.
9. **Recorded test response.** Commit a recorded configure response for a test plan holding one saw (facing `+z`), one vac (facing `+x`), an `mdf` and a `laminate` sheet, a `metal` and a `bright-metal` reference box, plus the two tool files' API responses, for EP-Model-Viewer CR-19's tests (the CR-18 recorded-plan pattern).
10. Not in this change: drawing anything (EP-Model-Viewer CR-19); the workbench placing its saw and vac (EP-File-Cabinet-Workbench CR-03); more tools, such as the power wall's drills and batteries (that plan's own change, PE-D36); tools that resize; colours for the new looks (the viewer owns them, PE-D8).

## Assumptions
- CR-30 (looks per role, cylinders, the look checker) is merged in `release/0.6.0`.
- The two tool files in `reference/tools/` are final for 0.6; a later change to a piece raises that tool's `version`.

## Acceptance criteria
1. **CR-38.AC1** Given the two tool files, then the app starts and `ToolById` returns each with its footprint (saw 22 × 24.35 × 24.1875, vac 20.8 × 27.8 × 23.8, width × height × depth) and the saw's `tableTop` point `[11, 3.75, 14.8875]`.
2. **CR-38.AC2** Given a tool file with a piece 0.1 in outside its footprint, a colour `orange`, or a duplicate id, then startup fails with a message naming the file and the rule (one test per rule).
3. **CR-38.AC3** Given a test plan with the vac facing `+x` at min (10, 0, 2), then its part has `shape` `tool`, `tool` `shop-vac-16gal`, `facing` `+x` and a blank of 23.8 along X, 27.8 along Y and 20.8 along Z, and it passes the checker.
4. **CR-38.AC4** Given a tool part with an unknown id, a blank 1 in too wide, or role `cut`, then the checker reports the part (one test each).
5. **CR-38.AC5** Given a reference part with `metal` or `bright-metal`, then the checker passes it; given a cut part with either, then it reports it. Given a cut sheet part with `mdf` or `laminate`, then it passes; given a board or a reference part with either, then it reports it.
6. **CR-38.AC6** Given `GET /api/v1/tools/miter-saw-12-slider`, then the body equals the file, with an `ETag` and `Cache-Control: public, max-age=86400`; a second request with `If-None-Match` gets 304; `GET /api/v1/tools/nope` gets 404.
7. **CR-38.AC7** Given the recorded test plan through `POST /api/v1/plans/{id}/configure`, then its JSON carries `tool`, `facing` and the four looks, and the generated client compiles with them.
8. **CR-38.AC8** Given every tote wall golden case, then the configure JSON is unchanged (no `tool` or `facing` keys).

## Questions
(none)

## Implementation notes
- Copied the two approved tool files into `Plans.Data/Reference/Tools`. Startup validates each file before database preparation. The catalog keeps the validated bytes for HTTP and exposes footprints and named points to the engine.
- Plans declare `ToolIds` and call `ToolPart.Place`. Omitted facing defaults to `+z`. Part matching uses the effective facing. The checker enforces tool placement and the new looks by role and stock type. Locked previews keep the published footprint while rounding the tool's placement under the existing preview rules.
- The public tool route uses versioned ETags and one-day caching. Tool requests use the existing configure rate-limit settings with their own request budget. The current plan detail route has no rate limit.
- Regenerated the OpenAPI document and TypeScript types. The configure and tool recordings for viewer CR-19 are in `tests/Plans.Api.Tests/Fixtures/CR38/`. Viewer drawing and the workbench placements are deferred to their own cards.

| Acceptance criterion | Proof |
| --- | --- |
| CR-38.AC1 | `CR38_AC1_StartupLoadsBothToolsInTheReferenceDataProvider` checks both footprints and the saw's table-top point. |
| CR-38.AC2 | Three `CR38_AC2_StartupRefuses*` tests check the named file and rule for out-of-bounds pieces, bad colours, and duplicate ids. Additional startup tests cover missing fields, radii and profiles. |
| CR-38.AC3 | `CR38_AC3_AToolTurnsItsCatalogFootprintAndPassesTheChecker` checks the vac's minimum corner, turned footprint and valid result. |
| CR-38.AC4 | Three `CR38_AC4_Rejects*` tests check that the checker names the part for an unknown id, wrong blank, or cut role. |
| CR-38.AC5 | Two `CR38_AC5_*` theories cover the allowed and rejected roles and stock kinds for the four looks. |
| CR-38.AC6 | `CR38_AC6_ThePublicModelMatchesTheFileAndSupportsConditionalGets` checks both file bodies, headers, 304 and 404. |
| CR-38.AC7 | `CR38_AC7_ConfigureReturnsBothToolsAndTheFourLooks` verifies the recorded response. API client generation and the web build verify the TypeScript contract. |
| CR-38.AC8 | `CR38_AC8_EveryToteWallGoldenResponseMatchesTheRelease` loads all 30 cases by id and compares hashes of the raw responses against `9dc44c7`. |

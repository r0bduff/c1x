# ST-05: A tool can be a finished 3D model

| Field | Value |
|---|---|
| Epic | EP-Drawn-Plans |
| Type | Story (extends EP-Plan-Engine CR-38's tool library) |
| Agent | Back end, Front end |
| Size | S |
| Release | 0.7.0 |
| Status | Built first, written after (#566); tracked on the board |
| Depends on | none |
| Design refs | PE-D42 |

## Intent
To let a tool in the library be a finished 3D model with its own colours and ink lines, so the miter saw and shop vac look real wherever a plan places them.

## Definition of done
This story is complete when the miter saw and shop vac are drawn from their `.glb` files on Home, the plan page and the build page, and plans still place each as one part.

## Verified when
1. On UAT, the workbench's plan page and build page show the miter saw and shop vac as finished models.
2. Home's slide of the workbench shows the same models.
3. The tools' footprints and named points are unchanged, so the workbench's cuts are the same.

## Requirements
1. **A tool file (`src/Plans.Data/Reference/Tools/*.json`) can name a `.glb`** that carries its colours and ink lines. The footprint and named points stay in the tool file, so plans still place it as one part.
2. **The file name ends in a number;** a changed model gets a new one (`miter-saw-1.glb`, `shop-vac-1.glb` in `web/public/models/`).
3. **Each `.glb` carries "© Cut Once" inside.** Anyone can download the file; that is accepted, and Legal's line on copying the 3D models covers it (ST-03 Req 8).
4. Tools without a model are drawn as before.

## Assumptions
- The tool library exists (EP-Plan-Engine CR-38).

## Acceptance criteria
1. **ST-05.AC1** Given a tool whose file names a model, then `GET /api/v1/tools` sends the model's file (`model`), and the pages draw it in the tool's place.
2. **ST-05.AC2** Given a tool without one, then it is drawn as before.
3. **ST-05.AC3** Given the tools' footprints and named points, then they are unchanged.

## Questions
(none)

## Implementation notes
Built in #566, before this story was written. Models: `web/public/models/miter-saw-1.glb`, `shop-vac-1.glb`. Checks: `ReferenceDatabaseTests`, `EfReferenceDataProviderTests` (AC1, AC3), `model-fills-frame.spec.ts`, `drawn-plan.spec.ts`; AC2 is covered by the other plans' unchanged browser tests.

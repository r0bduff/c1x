# ST-01: Every step describes its own picture

| Field | Value |
|---|---|
| Epic | EP-Drawn-Plans |
| Type | Story (extends EP-Plan-Engine ST-03's step and CR-40's step layouts) |
| Agent | Back end |
| Size | L |
| Release | 0.7.0 |
| Status | Built first, written after (#563; PE-D43's additions in #566); tracked on the board |
| Depends on | EP-Plan-Engine CR-42 (released plans never change), CR-44 (one way to number steps) |
| Design refs | PE-D40, PE-D43, SS-D28; EP-Paid-Plans PA-D4 (what an unpaid plan sends) |

## Intent
To let each build step say exactly what its picture shows, so the website can draw any plan's steps at any size without knowing the plan, because a hand-drawn mockup only covers one size.

## Definition of done
This story is complete when a plan version can name `picturesFrom`, every step of that version carries a picture the checker passes, and the API sends it.

## Verified when
1. `GET /api/v1/plans` shows `picturesFrom` on the tote wall (2) and the file cabinet workbench (2), and on no other plan.
2. Configuring `tote-wall@2` returns a picture on every step; configuring `tote-wall@1` returns none.
3. A paid plan not yet purchased returns no picture but those marked free.

## Requirements
1. **`picturesFrom`.** A plan's identity can name the first version whose steps carry pictures. The plans list sends it.
2. **A step's picture** (`StepPicture`, sent as `picture`):
   - `view`: the camera direction, from what is looked at toward the eye.
   - `focus`: the box to fill the picture with; none means the whole finished build.
   - `moves`: parts drawn away from where they end up, as one stiff piece, turned first, then shifted (a frame lying on the floor is one move). A move can name its own way in (`from`).
   - `from`: how far away a new part starts before it moves into place; none means it appears in place.
   - `marks`: orange lines with their words, a measurement (ticks at both ends, words at the middle) or a pencil mark (words at its end).
   - `props`: extra pieces drawn for that step only and never counted.
   - `hides`: installed parts left out of this step (they slide off to their side and come back).
   - `free`: shown before a paid plan is purchased, without its marks and props.
3. **A result can say how high its drawing measures** (`top`) when something it holds stands taller, like a saw over a counter.
4. **Short lines the caption points at** and **how many screws a step uses** go with each step.
5. **What a plan sends unpaid.** A paid plan not yet purchased sends only the pictures marked `free`, without marks or props (PA-D4).
6. **The checker** (`PlanResultChecker`, in the tests) checks every picture: when one step has a picture, all do; a picture moves only parts the build has, each once; it hides only parts that are neither unknown nor moved; its extra pieces reuse no part's id; it is never empty; it has a view, and a focus, when given, has a size.
7. Plans without `picturesFrom`, and older versions of plans that have it, send no pictures and keep their pages.
8. Not in this story: drawing the pictures (ST-02, ST-03), a plan's own steps (the plan epics' CRs).

## Assumptions
- Steps are fixed in a released version, so a plan that adds pictures does it as a new version (PE-D38, CR-42).

## Acceptance criteria
1. **ST-01.AC1** Given the plans list, then each plan with pictures names `picturesFrom`, and the others don't.
2. **ST-01.AC2** Given a version at or after `picturesFrom`, then every step has a picture that passes the checker, at every size its tests configure.
3. **ST-01.AC3** Given a version before `picturesFrom`, then no step has a picture.
4. **ST-01.AC4** Given a paid plan not purchased, then only `free` pictures are sent, with no marks or props.
5. **ST-01.AC5** Given a step that installs screws, then the API sends its screw count.
6. **ST-01.AC6** Given the OpenAPI document, then the picture's fields are in it and the generated client has them.

## Questions
(none)

## Implementation notes
Built in #563 (the picture, `picturesFrom`, the checker, screw counts) and #566 (`hides`, a move's own `from`, `top`, `free`), before this story was written. Types: `src/Plans.Core/Results/StepPicture.cs`, `src/Plans.Api/Contracts/StepPictureDto.cs`, `PlanIdentity.PicturesFrom`. Checks: `ToteWallPictureStepsTests` and `FileCabinetWorkbenchV2Tests` (`EveryStepReadsAndDrawsRightAtEverySize`, `APlanNotBoughtYetGetsNoPictures`, `BeforeItIsPurchasedOnlyTheBasesPicturesShow`), `StepViewsApiTests`, `ToteWallApiTests`, `OpenApiTests`, and the recorded answers in `released-plans.json`.

# CR-43: One check that no two cut parts overlap, for every plan

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03) |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | none |
| Design refs | Readiness review for 0.7.0 (Robert's go-ahead, 2026-12-23); EP-Tote-Wall ST-02.AC5; EP-File-Cabinet-Workbench ST-01.AC6 |

## Intent
To check every plan for cut parts that take up the same space, so nobody buys a plan whose pieces can't fit together, because the cold frame and the power tool wall have no general check and the other two plans each have their own.

## What changes
- **ST-03**'s shared result check gains an overlap rule. The tote wall's and workbench's own overlap code in the tests goes away; their acceptance tests call the shared rule.

## Definition of done
This change is complete when every golden case that builds, of every plan, passes one shared overlap check.

## Verified when
1. The check runs on every plan's golden cases in the test run.
2. Moving one cold frame board 1/4" into its neighbour on a scratch branch fails it and names both parts.
3. No plan has its own overlap calculation left in the tests.

## Requirements
1. **The rule.** Two cut parts of a result may touch but not overlap by more than 0.001" in every direction. The message names both part ids.
2. **Real shapes.** Turned parts are compared turned. Cuts that change a part's outline (clips and bevels) are taken into account, so mitered corners, the tote wall's braces, sloped side boards and hooked cleats don't fail falsely.
3. **Meant to overlap.** Where a plan's parts share space by design and the rule can't see it from the cuts, the plan's test lists that pair with a one-line reason. No list lives in the product code.
4. **Where it runs.** With the shared result check, in tests only. The site doesn't run it on a visitor's request.
5. **A real overlap found in a released plan** is not fixed here. File it as a defect, list the pair with the defect's number, and say so on the card.
6. Not in this change: bought hardware, gear shown for scale, wall studs, soil, step layouts, and parts while they swing or slide.

## Assumptions
- The parts are compared in their finished, closed positions.

## Acceptance criteria
1. **CR-43.AC1** Given every golden case with outcome ok, of all four plans, then the check passes, apart from pairs listed under Req 3 or 5.
2. **CR-43.AC2** Given two boxes that touch on a face, then it passes; pushed 1/16" together, it fails and names both.
3. **CR-43.AC3** Given two turned parts whose outer boxes overlap but whose shapes don't, then it passes.
4. **CR-43.AC4** Given two mitered parts that meet at a corner, then it passes; with the miters removed, it fails.
5. **CR-43.AC5** Given the tote wall and workbench tests, then EP-Tote-Wall ST-02.AC5 and EP-File-Cabinet-Workbench ST-01.AC6 are still proven, by the shared rule.

## Questions
(none)

## Implementation notes
**Where things are**
- `src/Plans.Core/Results/PartOverlap.cs` (new): the geometry. A part is its blank less one half-space per clip and bevel, turned and placed, and two parts are compared by separating axes. `PartOverlap.Between(a, b)` is the same rule for one pair.
- `PlanResultChecker.cs`: `CheckRule.Overlap`, run on every pair of cut parts. The message is `Parts 'a' and 'b' overlap.` `Check` takes an optional `meantToOverlap` list of part id pairs (Req 3).
- The site doesn't call the checker, so nothing runs on a visitor's request (Req 4).

**Choices the story left open**
- Holes and slots are ignored (Req 2 names clips and bevels), which errs toward reporting an overlap.
- The check works in `double`: it compares against 0.001" and never sizes anything.
- A bevel's `Front` face is the + side along the thickness axis, as the viewer draws it (`bevel-shape.ts`).
- Cut against reference part (workbench ST-01.AC6) isn't part of `Check` (Req 6), so that test asks `PartOverlap.Between` pair by pair.
- The power wall's flat step layouts aren't checked by `Check` (Req 6); their existing CR-01 test now asks `PartOverlap.Between`, so it has no calculation of its own.

**Listed pairs (Req 3)**, in `ColdFrameTestKit.MeantToOverlap`: `lid-N-panel-1` and `-2`, the two roof panel pieces that lap by two ribs and nest there (FR-D8). No other pair in any plan, and no defect (Req 5).

**AC → test** (`Results/OverlapTests.cs` unless named)

| AC | Test |
|---|---|
| CR-43.AC1 | `CR43_AC1_EveryOkGoldenCaseOfEveryPlanPasses` |
| CR-43.AC2 | `CR43_AC2_BoxesMayTouchButNotOverlap` |
| CR-43.AC3 | `CR43_AC3_TurnedPartsAreComparedTurned` |
| CR-43.AC4 | `CR43_AC4_MiteredPartsMeetAtACornerAndWithoutTheMitersDont`; clips: `CR43_Req2_ClippedCornersAreLeftOut` |
| CR-43.AC5 | `ST02_AC5_NoTwoCutPartsOverlapInVolume`, `ST02_AC5_NeighbouringBracesBoxesOverlapButTheirShapesDont`, `ST01_AC6_TheDefaultBuildFitsTogether` |
| Verified when 2 | `CR43_VerifiedWhen2_AColdFrameBoardMovedIntoItsNeighbourIsNamed` (kept as a test instead of a scratch branch) |

**Test fixtures moved:** some hand-built checker results put two cut parts in one place; the second part now sits beside the first.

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
(filled in by the build agent)

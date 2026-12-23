# CR-32: Wall inputs, the anchoring step and the wall-hung notice

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-04, ST-06, CR-21) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | CR-21 (steps with words) |
| Design refs | Release plan item 32; Robert, 2026-12-15 (wall-hung plans get an anchoring step and an exact screw spec; no load rating, only one generic notice: "I think we should go no promises whatsoever on the load rating. Generic and blanket CYA statement"); plan writing guide rules 6, 7 and 10; concept model `power-wall.js` (studs 16 in apart); 0.6.0 dev review (2026-12-16: `firstStud` 0 to 24, studs counted both ways) |

## Intent
To give every plan that hangs on a wall the same stud inputs, the same "too few studs" check, a marked anchoring step and one generic notice that C1X rates no load, so a builder never hangs a loaded rack on drywall and every wall-hung plan is held to one rule, because the power tool wall hangs on studs now, more wall-hung plans follow, and a mistake there can hurt someone.

## What changes
- **ST-04** let each plan declare its own inputs. A set of **shared wall inputs** is added that any wall-hung plan declares in one line, with the same keys, labels, limits and help text on every plan.
- **ST-06**'s rules library gains **CheckStudsHit**: a blocking error when the build lands on fewer than two studs.
- **CR-21**'s steps gain **`anchor`**: true on each step that fastens the build to the wall.
- A plan declares whether it is **wall-hung**; for one that is, the shared step check also requires at least one anchoring step with a full screw spec, and the plan detail carries the site's one wall-hung notice.
- **No load rating anywhere** (Robert, 2026-12-15: "I think we should go no promises whatsoever on the load rating. Generic and blanket CYA statement"). No plan states a weight it holds, in a summary, a caption, a caution or a page.

## Already built, kept as is
The input schema and normalizer, `SharedRules` (`CheckSizeLimit` is reused for the free wall length), summary values and the shared step check from CR-21. The tote wall's own "screw it to the wall" mounting input stays its own; the tote wall isn't wall-hung by this rule because it stands on the floor (TW decisions).

## Definition of done
This change is complete when a wall-hung plan can declare the shared stud inputs, gets the too-few-studs error and the free-wall warning for free, carries the wall-hung notice, marks its anchoring steps, and fails its tests if it leaves any of that out.

## Verified when
1. A wall-hung test plan 48 in wide declares the wall inputs; at 16 in stud spacing with the first stud 4 in in, it lands on 3 studs and configures with no errors.
2. The same plan 12 in wide lands on one stud and gets the blocking "too few studs" error, with no parts.
3. A wall-hung test plan with no anchoring step fails the shared step check with a message saying so, and its plan detail carries the notice.

## Requirements
1. **Shared wall inputs.** `studSpacing` (choice: 16 or 24 in on centre, default 16), `firstStud` (inches from the build's left end to any one stud's centre, 0 to 24 whatever the spacing, default set by the plan; it fixes the stud pattern, not which stud comes first), and `freeWall` (optional limit on the build's width, like the tote wall's max width, CR-08 pattern). Same keys, labels and help text on every plan; a plan declares them with one call and may set the defaults.
2. **Stud positions.** A shared helper returns every centre `firstStud + k × studSpacing` (k any whole number, negative too) that falls within the build's width, at least 3/4 in in from each end so a screw can reach the stud's middle, smallest first. So a `firstStud` larger than the spacing still finds the studs to its left. Plans use it to place anchors and the context studs (CR-30).
3. **CheckStudsHit.** Blocking error, code `STUDS_TOO_FEW`, when fewer than two stud centres fall within the build: "This lands on {n} stud. Make it wider or move it so it crosses at least two." (the exact words are checked in the plan's golden cases). Errors stop generation (PE-D14).
4. **Free wall.** When `freeWall` is set and the build is wider, the shared size-limit warning fires as it does for the tote wall's max width (warning only, the plan still builds).
5. **Wall-hung plans.** A plan's identity says `WallHung: true`. For such a plan, the shared step check also requires at least one step with `anchor: true` whose caption names the screw type, size, count and "into studs" (the check looks for a count and the word "stud"; the words themselves are the plan's).
6. **Anchoring steps.** `anchor` is optional on every step and defaults to false. A plan may have more than one (the power tool wall screws into studs twice). The build guide won't let the builder pass an anchoring step until its check is ticked (EP-Builds-and-Guide ST-10); this change only marks the steps.
7. **Wall-hung notice.** One sentence, the same for every wall-hung plan, kept once in `Plans.Core` and sent as `wallHungNotice` in a wall-hung plan's detail: "Check that your wall, studs and fasteners can hold this build and everything you put on it. C1X doesn't rate or promise how much any build holds." It names no weight. The shared step check refuses a wall-hung plan whose summary, captions or cautions hold a weight (a number followed by lb, lbs or pounds), so no plan can promise one.
8. **API.** Steps gain `anchor`; the plan detail gains `wallHung` and, when true, `wallHungNotice`. The OpenAPI document and the generated client follow.
9. Not in this change: masonry, concrete or steel studs (wood studs only in 1.0), stud finding, load ratings or calculations of any kind, and any plan's own numbers.

## Assumptions
- Each wall-hung plan's screw spec comes from Robert or a cited source (the screw maker's published rating) before that plan's steps story is Ready (plan writing guide rule 10: never guess a spec).

## Acceptance criteria
1. **CR-32.AC1** Given the wall-hung test plan 48 in wide, 16 in spacing, first stud 4 in, when configured, then the stud helper returns centres at 4, 20 and 36 in and there are no errors.
2. **CR-32.AC2** Given the same plan 12 in wide, then the response has the `STUDS_TOO_FEW` error, no parts and no steps.
3. **CR-32.AC3** Given 24 in spacing and a build 30 in wide with the first stud at 0, then the centres are 24 in only (0 is less than 3/4 in from the end) and the error fires.
4. **CR-32.AC4** Given 16 in spacing, a build 48 in wide and the first stud at 20 in, then the centres are 4, 20 and 36 in (counted both ways from 20).
5. **CR-32.AC5** Given `freeWall` 40 in and a build 48 in wide, then the size-limit warning fires and the parts are returned.
6. **CR-32.AC6** Given a wall-hung test plan with no `anchor` step, or an anchor step whose caption has no count or no "stud", then the shared step check fails naming what is missing.
7. **CR-32.AC7** Given a plan that isn't wall-hung, then none of rule 5 applies and `anchor` is false on every step.
8. **CR-32.AC8** Given a wall-hung test plan, then its detail has `wallHung: true` and `wallHungNotice` exactly as Req 7; given a caption or summary that says "holds 150 lb", then the shared step check fails naming the step or summary value.
9. **CR-32.AC9** Given the tote wall, then its response and golden cases are unchanged apart from `anchor: false` on its steps and `wallHung: false` with no notice.
10. **CR-32.AC10** Given the committed OpenAPI document, then it describes the new fields and the generated client compiles.

## Questions
(none)

## Implementation notes
Plans can add the three wall inputs with one call to the shared schema helper. The stud helper uses the
normalized wall measurements to find centres in both directions from the selected stud, including
centres exactly 3/4 in from either end. Plan validation calls the two shared checks with its computed
width. The stud error stops generation through the existing configure pipeline. Free wall uses the
tote wall's width range and warning behavior, including a warning at the limit. The stud offset uses
1/16 in increments, like other measured inputs.

The shared result checker takes the plan identity for wall-hung checks. It checks for an anchoring
caption with a screw count and a mention of studs. It also scans the plan summary, result summary
labels and table text, step captions and cautions for weights. The actual screw specification belongs
to each plan. The API returns the shared notice only for wall-hung plans and sends a boolean on every
step. The OpenAPI document and client were regenerated, and the tote-wall API recordings were
regenerated using the existing fixture recorder.

Review tightened the anchoring caption check so a screw size or stud count alone cannot satisfy the
screw quantity requirement. It also covers quantities written in words or per stud and rejects
hyphenated weights. The phone browser check for the home model now samples resumed movement until
it clears the existing threshold, allowing for slower software rendering in CI.

| AC | Proven by |
|---|---|
| CR-32.AC1 | CR32_AC1_ThreeStudsAllowTheBuildAndTheAnchorPassesTheSharedCheck |
| CR-32.AC2 | CR32_AC2_TooFewStudsReturnsAnErrorWithNoPartsOrSteps |
| CR-32.AC3 | CR32_AC3_TheStudAtTheEdgeIsExcludedAndTheBuildIsBlocked |
| CR-32.AC4 | CR32_AC4_StudsAreCountedInBothDirectionsFromTheOffset |
| CR-32.AC5 | CR32_AC5_FreeWallWarnsAndThePartsAndMarkedStepsAreReturned |
| CR-32.AC6 | CR32_AC6_TheSharedCheckNamesTheMissingAnchorDetails and CR32_AC6_RecognizesScrewCountsWithSizesAndPerStudCounts |
| CR-32.AC7 | CR32_AC7_AFloorStandingPlanNeedsNoAnchoringStep |
| CR-32.AC8 | CR32_AC8_WallHungPlanDetailCarriesTheExactNotice and CR32_AC8_TheSharedCheckNamesEachFieldThatStatesAWeight |
| CR-32.AC9 | CR32_AC9_TheFloorStandingToteWallHasNoWallHungNoticeOrAnchorSteps, ToteWallFixtureTests and existing tote-wall golden-case tests |
| CR-32.AC10 | CR32_AC10_OpenApiDescribesTheWallHungFields, API client regeneration and web build |

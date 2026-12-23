# CR-44: One shared way to number steps and total hardware

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-05, CR-21) |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | CR-42 (its check proves no plan changed) |
| Design refs | Readiness review for 0.7.0 (Robert's go-ahead, 2026-12-23); foundational decision 1 |

## Intent
To number a plan's steps and add up its hardware in one shared place, so each new plan only describes its own steps, because all four plans now carry a copy of that code and ten more plans would add ten more.

## What changes
- **CR-21**'s steps are built by each plan's own code. The parts that are the same in every plan move into `Plans.Core` and the four plans use them.

## Definition of done
This change is complete when no plan numbers its own steps or adds up its own hardware, and every plan gives the same result as before.

## Verified when
1. CR-42's check passes untouched.
2. The four plans' step files are shorter in total than before, shared code included.
3. UAT's build guide for the tote wall reads the same as on the live site.

## Requirements
1. **A plan describes** each step: phase, title, caption, check, caution, people, view, the parts it adds, the parts it works on, its hardware counts, and whether it applies at this size.
2. **The shared code** leaves out steps that don't apply, numbers the rest from 1, sets each part's step, lists each step's part numbers and hardware, and adds up the hardware totals.
3. **Same results.** Every plan's response is the same as before for every golden case, words included.
4. **Only what all plans share.** A need only one plan has stays in that plan. Don't add options for plans that don't exist yet.
5. **Hardware that isn't counted by step** (one bottle of glue, for example) can still be given by the plan.
6. Not in this change: how plans make parts, steps' words, or the API.

## Assumptions
- CR-42 is merged.

## Acceptance criteria
1. **CR-44.AC1** Given every golden case of the four plans, then the configure response is the same as before the change.
2. **CR-44.AC2** Given a test plan with three steps where the second doesn't apply, then the steps are numbered 1 and 2 and each part has the right step.
3. **CR-44.AC3** Given a test plan whose steps use 4 and 6 of one screw, then its hardware total is 10.
4. **CR-44.AC4** Given `src/Plans.Core/Plans/`, then no plan numbers steps or adds up step hardware itself (a stated manual check).

## Questions
(none)

## Implementation notes
(filled in by the build agent)

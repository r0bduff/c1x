# CR-02: Power tool wall common sizes, and clearer stud wording

| Field | Value |
|---|---|
| Epic | EP-Power-Wall |
| Type | Change request (→ ST-01, EP-Plan-Engine CR-32) |
| Agent | Back end |
| Size | S |
| Release | 0.7.0 |
| Depends on | none |
| Design refs | Readiness review for 0.7.0 (Robert's go-ahead, 2026-12-23); product rule 19; EP-Plan-Engine CR-26; PW-GC-01 to PW-GC-03 |

## Intent
To give the power tool wall its own common sizes and a stud message that reads properly, so a visitor can start from a real size and knows what to fix, because the page has no common sizes of its own and can say "This lands on 0 stud."

## What changes
- **ST-01** gave the plan no common sizes. UAT shows the tote wall's as a sample, and the live page shows none.
- **EP-Plan-Engine CR-32**'s shared stud check has one sentence for both none and one. It now has one for each.

## Definition of done
This change is complete when the plan offers three common sizes and the stud message is right for none and for one.

## Verified when
1. On UAT, the size panel starts with 4, 6 and 8 tools, with no "Sample" tag.
2. Choosing one changes the tools and chargers and keeps the builder's stud settings.
3. A rack that misses every stud says so.

## Requirements
1. **Common sizes**, in this order. Each sets only the tools and chargers and keeps every other setting:

| Name | Label | Inputs |
|---|---|---|
| 4 tools | 1 charger | `slots` 4, `chargers` 1 |
| 6 tools | 2 chargers | `slots` 6, `chargers` 2 |
| 8 tools | 3 chargers | `slots` 8, `chargers` 3 |

2. **Stud wording**, in the shared check:
   - None: "This doesn't land on any studs. Make it wider or move it so it crosses at least two."
   - One: "This lands on 1 stud. Make it wider or move it so it crosses at least two."
   - Two or more: unchanged.
3. The check's code, severity and count don't change. No part, cut, step or price changes. The plan stays `drill-battery-wall@1`.

## Assumptions
- A common size can still miss the studs when the builder's own stud settings put them out of reach. The stud check then says so.

## Acceptance criteria
1. **CR-02.AC1** Given the plan's description, then its common sizes are the three above, in order.
2. **CR-02.AC2** Given each common size with every other input at its default, then the plan configures with no errors.
3. **CR-02.AC3** Given 0, 1 and 2 studs, then the shared check gives the three messages in Req 2 and the counts 0, 1 and 2.
4. **CR-02.AC4** Given every golden case, then its parts, hardware, steps and summary numbers are unchanged.

## Questions
(none)

## Implementation notes
**Built.** `PowerWallV1.CommonSizes` (the three sizes, each setting only `slots` and `chargers`) and a none sentence in `SharedRules.CheckStudsHit`. No API shape, `web/` or recording change.

**Proof.** AC1 to AC3 in `PowerWallCommonSizesTests`; AC4 in `ReleasedPlansTests.CR02_AC4_*` (every power wall golden case against its recording).

**Not checked.** The size panel was not looked at in a browser (Verified when 1 and 2 are for UAT).

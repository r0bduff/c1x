# CR-02: Cold frame common sizes, and one depth

| Field | Value |
|---|---|
| Epic | EP-Cold-Frame |
| Type | Change request (→ ST-01) |
| Agent | Back end |
| Size | S |
| Release | 0.7.0 |
| Depends on | none |
| Design refs | Readiness review for 0.7.0 (Robert's go-ahead, 2026-12-23); product rule 19; EP-Plan-Engine CR-26; FR-D18, FR-D28 |

## Intent
To give the cold frame its own common sizes and one clear overall size, so a visitor can start from a real size and knows how much room it takes, because the page has no common sizes of its own and shows two different depths.

## What changes
- **ST-01** gave the plan no common sizes. UAT shows the tote wall's as a sample, and the live page shows none.
- **FR-D18** gave At a glance the box alone (45 9/16 deep) while Dimensions shows the whole thing with its lids (47 3/4 deep). Both now show the whole size (FR-D28).

## Definition of done
This change is complete when the cold frame offers three common sizes and its page never shows two numbers both called the depth.

## Verified when
1. On UAT, the size panel starts with 4 ft, 8 ft and 12 ft beds, with no "Sample" tag.
2. At a glance and Dimensions show the same size.
3. The box's own depth is labelled "Box depth".

## Requirements
1. **Common sizes**, in this order. Each sets only the number of lids and keeps the builder's roof panels and back height:

| Name | Label | Inputs |
|---|---|---|
| 4 ft bed | 1 lid | `lids` 1 |
| 8 ft bed | 2 lids | `lids` 2 |
| 12 ft bed | 3 lids | `lids` 3 |

2. **At a glance.** The plan stops sending its own Size fact, so the page shows the overall size as it does for the other plans.
3. **Summary.** `overallDepth` keeps its key and value. Its label changes from "Deep" to "Box depth".
4. No part, cut, step or price changes. The plan stays `cold-frame@1`.

## Assumptions
- The page already draws common sizes and the overall size for any plan.

## Acceptance criteria
1. **CR-02.AC1** Given the plan's description, then its common sizes are the three above, in order.
2. **CR-02.AC2** Given each common size with every other input at its default, then the plan configures with no errors.
3. **CR-02.AC3** Given FR-GC-01, then no `size` fact is sent and `overallDepth` is labelled "Box depth" with its value unchanged.
4. **CR-02.AC4** Given every golden case, then its parts, hardware, steps and summary numbers are unchanged.

## Questions
(none)

## Implementation notes
**Built.** `ColdFrameV1.CommonSizes` (the three beds, each setting only `lids`); `ColdFrameGenerator` no longer sends the `size` glance fact and labels `overallDepth` "Box depth". No part, cut, step, price or value changes, so the plan stays `cold-frame@1`. No `web/` or API shape change.

**Tests.** `CR02_AC1` to `AC3` in `ColdFrameTests`. AC4 is the existing golden tests (`ST01_AC4`, `AC9`, `AC13`) and the released-plan recordings (`CR42_AC1`). `ST01_Req10` now expects no `size` fact. "Verified when" 1 and 2 are checked on the page in UAT.

# CR-01: A foam strip under each lid edge, and "Holds" says soil

| Field | Value |
|---|---|
| Epic | EP-Cold-Frame |
| Type | Change request (→ ST-01, ST-02) |
| Agent | Back end |
| Size | S |
| Release | 0.6.0 |
| Depends on | ST-01, ST-02 (merged) |
| Design refs | Follow-up #479; FR-D11, FR-D18, FR-D24 |

## Intent
To make the lids seal at the rafters and to say what the frame holds, because the one foam strip on each rafter sits in the gap between two lids and touches neither, and the plan page reads "Holds: 2 Lids".

## Requirements
1. **Two strips per rafter.** Each rafter carries two 3/8" foam strips, one under each neighbouring lid: each starts 1/4" from the joint centre and runs outward. Length and height as the one strip today.
2. **Foam to buy** (FR-D24): `(W - 1.5) + 2(D - 0.75)/cos s + 2(n - 1)(D - 1.5)/cos s`, in whole feet rounded up. Step 15's caption says "on each rafter, two strips" and uses the same total, within the step check.
3. **Holds.** The cold frame sends a glance fact with key `holds`, value "{soil} cu ft of soil", `soil` being the summary's `soilCubicFeet`. No `web/` change: a plan fact with this key already replaces the cell.
4. Update `golden-cases.json` to match: `foam-weatherstrip` becomes 24 (FR-GC-01), 20 (FR-GC-03), 35 (FR-GC-04) and 29 (FR-GC-06) ft; one-lid cases are unchanged. Costs and totals that include the foam follow.

## Acceptance criteria
1. **CR-01.AC1** Given a case with `n` lids, then there are `2(n - 1)` rafter foam strips, each wholly under a closed lid, and none in the 1/2" gap.
2. **CR-01.AC2** Given each `ok` golden case, then the foam line equals Req 4 and step 15 states the same total.
3. **CR-01.AC3** Given FR-GC-01, then the `holds` glance fact is "24.1 cu ft of soil".
4. **CR-01.AC4** Given each `ok` golden case, then the cut list, sheet layout and extent are unchanged.

## Questions
(none)

## Implementation notes
- Each rafter has parts `foam-rafter-{j}-1` (under the left lid) and `-2` (right); FR-D15 and ST-01's parts table now name them.
- The foam total still comes from the strips' own lengths, so Req 2's formula needs no separate code.
- The `holds` fact is in the cold frame's glance list; the web page already swaps it into the Holds cell, so no `web/` change.
- Golden `foam-weatherstrip`: 24, 20, 35 and 29 ft (FR-GC-01, 03, 04, 06). The golden cases hold no cost that includes foam (it has no price).
- Proof: `CR01_AC1_…` and `CR01_AC4_…` (`ColdFrameTests`), `CR01_AC2_…` and `CR01_AC3_…` (`ColdFrameStepsTests`); AC4 also rests on `ST01_AC4` (cut list) and `ST01_AC10` (sheet count).

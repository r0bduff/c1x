# EP-Tote-Wall

| Field | Value |
|---|---|
| Type | Plan epic |
| Plan | `tote-wall@1` · Live · Free (forever) · Category "Storage" |
| Status | Planned: Gate TW-G1 **reopened** 2026-12-06 (back brace, tote side clearance); EP-Plan-Engine is released (0.1.0) |
| Branch | `epic/EP-Tote-Wall` |
| Agents | Back end |
| Key | `TW` |
| Design | [decisions.md](decisions.md) (physical design), [golden-cases.json](golden-cases.json), `prototypes/tote-wall-model/`, platform design doc §5 |

## Why
The tote wall is C1X's first plan and its permanent free plan: the thing that wins people over. It is a free-standing rack of two 2x4 frames tied together by ripped rails, with totes hanging by their lips; it grew out of Robert's real basement build. It's also the first real test of the plan engine: if the tote wall needs anything plan-specific outside its own generator class, the platform is wrong.

## Goals
- `tote-wall@1` registered in the plan catalog, served by the EP-Plan-Engine endpoints.
- Inputs: bays, rows, one even gap, tote model (Greenmade 27 gal or custom), rip rails or not (no table saw), pressure-treated bottom or not, optional ceiling height.
- Parts for the back and front frames (stringers and uprights), ripped rails and the totes (as reference parts), with part numbers, display hints and assembly steps.
- Golden cases pass exactly.

## Non-goals
- Anything in `web/` (the model stays out of the website until EP-Configurator; see BUILD-ORDER).
- Site-specific features of Robert's basement: the corner shelf bay, posts run up to joists, duct and beam clearances, wall anchoring hardware.
- Fit-within suggestions; cut optimization; prices; HDX/Commander/Members Mark presets until measured.

## Anti-goals
- A rack that can't stand on its own, or totes that jam or drop off their rails.
- Any tote-wall knowledge outside `Plans.Core`'s tote wall plan folder (and its tests).

## Gate TW-G1 (before any story starts)
Robert reviews every **Proposed** row in [decisions.md](decisions.md) and every `proposed` case in [golden-cases.json](golden-cases.json), and either confirms it or changes it. Then stories ST-01 and ST-02 go from `Blocked` to `Ready`.

Answered 2026-12-06: bay opening and depth derived; rails ripped to 1 11/16 with a no-table-saw option; pressure-treated bottom stringers recommended (no gasket); reach 72" and tip ratio 3, with wall attachment recommended above that. Robert then confirmed the remaining details Claude filled in. **Gate TW-G1 passed 2026-12-06**; every decision and golden case is confirmed.

### Reopened 2026-12-06 (dev review)
Two design changes from Robert, to be written up by requirements Claude (decisions, golden cases, and the affected stories) before ST-01 starts:
1. **Free-standing needs a diagonal back brace.** If the rack is not attached to the wall, a support runs diagonally across the back frame from the top of one end upright to the bottom of the opposite one, screwed wherever it crosses an upright (as in Lowe's shelving instructions). It stops the frames racking sideways along the wall, which nothing in the current design prevents.
2. **More side clearance for the totes** (default 1"). The rails leave `o − 2T` = 18" between them for a ~17¾" tote body: ⅛" each side.

Constraints from the dev review, for writing these up:
- **The brace breaks the platform contract.** EP-Plan-Engine parts are axis-aligned only (PE-D6, ST-03), and a diagonal can't be described that way. This must go through EP-Plan-Engine Gate PE-G1 (the paper test, ST-01) as a contract change, e.g. a rotation about the part's thickness axis plus angled end cuts, before ST-03 is built. The cut list also needs the brace's true length and its end angles.
- **A single diagonal doesn't scale.** On the default 114 × 84½ rack the diagonal is about 142", fine on a 16 ft board. At 8 bays (181½" wide) it's about 200", longer than any stock. **Robert, 2026-12-06: brace in sections; an 8-bay rack is braced as two 4-bay sections.** To settle when writing it up: the general rule for other bay counts (e.g. at most 4 bays per brace, sections as equal as possible: 5 → 3 + 2, or 5 as one?), and a check that each section's diagonal fits the longest stock for tall custom totes.
- **Bracing fixes racking, not tipping.** TIP_RISK (height > 3 × depth) still applies to a braced, free-standing rack. Decide whether the choice is "attach to wall" vs "brace", and what the tip warning says for each.
- **Say which gap is "1 inch".** Side play per side (bay opening `r + 2 × play`, today ⅜ each side) and the vertical `gap` input (default 1½) are different numbers. Widening side play also shrinks the lip's overlap on each rail (1⅛" today), which must stay safe.

## Stories

| ID | Title | Agent | Status |
|---|---|---|---|
| [ST-01](ST-01_Inputs-and-validation.md) | Tote wall inputs and validation | Back end | Blocked (Gate TW-G1 reopened) |
| [ST-02](ST-02_Generator.md) | Tote wall generator | Back end | Blocked (ST-01) |

## Release
Not released alone. The plan becomes visible to users when EP-Configurator ships; both epic branches merge into `release/0.3.0` when Complete and go live together (see [REL-0.3.0](../releases/REL-0.3.0.md)). Until then the generator can be reviewed through the API (Gate TW-G2).

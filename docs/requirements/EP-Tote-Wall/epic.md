# EP-Tote-Wall

| Field | Value |
|---|---|
| Type | Plan epic |
| Plan | `tote-wall@1` · Live · Free (forever) · Category "Storage" |
| Status | Ready, waiting on `release/0.3.0` ([BUILD-ORDER](../BUILD-ORDER.md) R7). Gate TW-G1 passed again 2026-12-07 (TW-GC-01–17); review 2026-12-08 added ST-03–ST-05 and TW-GC-18–19 (confirmed) |
| Branch | none: stories branch from and PR into `release/0.3.0` (RP-D22) |
| Agents | Back end |
| Key | `TW` |
| Design | [decisions.md](decisions.md) (physical design), [golden-cases.json](golden-cases.json), `prototypes/tote-wall-model/` (removed 2026-12-27, in git history), platform design doc §5 |

## Why
The tote wall is C1X's first plan and its permanent free plan: the thing that wins people over. It is a free-standing rack of two 2x4 frames tied together by ripped rails, with totes hanging by their lips; it grew out of Robert's real basement build. It's also the first real test of the plan engine: if the tote wall needs anything plan-specific outside its own generator class, the platform is wrong.

## Goals
- `tote-wall@1` registered in the plan catalog, served by the EP-Plan-Engine endpoints.
- Inputs: bays, rows, one even gap, tote model (Greenmade 27 gal or custom, with its rim overhang so the rails are spaced to fit, TW-D29), rip rails or not (no table saw), pressure-treated bottom or not, mounting (free-standing with a back brace, or screwed to the wall), optional ceiling height.
- Parts for the back and front frames (stringers and uprights), ripped rails, diagonal back braces when free-standing, and the totes (as reference parts), with part numbers, display hints and assembly steps.
- Golden cases pass exactly, in the unit tests and against every UAT release candidate (ST-04).
- Four showcase builds for the home page and plain tote names for the tote pop-up (ST-05).

## Non-goals
- Anything in `web/` except the front-end fixture in ST-02 (drawing the model is EP-Model-Viewer; see BUILD-ORDER).
- Site-specific features of Robert's basement: the corner shelf bay, posts run up to joists, duct and beam clearances, wall anchoring hardware.
- Fit-within suggestions; cut optimization; prices. (HDX, Commander and Member's Mark presets come in 0.5.0 as best guesses: CR-11.)

## Anti-goals
- A rack that can't stand on its own, or totes that jam or drop off their rails.
- Any tote-wall knowledge outside `Plans.Core`'s tote wall plan folder (and its tests).

## Gate TW-G1 (before any story starts)
Robert reviews every **Proposed** row in [decisions.md](decisions.md) and every `proposed` case in [golden-cases.json](golden-cases.json), and either confirms it or changes it. Then stories ST-01 and ST-02 go from `Blocked` to `Ready`.

Answered 2026-12-06: bay opening and depth derived; rails ripped to 1 11/16 with a no-table-saw option; pressure-treated bottom stringers recommended (no gasket); reach 72" and tip ratio 3, with wall attachment recommended above that. Robert then confirmed the remaining details Claude filled in. **Gate TW-G1 passed 2026-12-06**; every decision and golden case is confirmed.

### Reopened 2026-12-06 (dev review)
**Resolved 2026-12-07** (Robert's answers; written into TW-D4, TW-D10, TW-D12, TW-D14–TW-D21 and new TW-D23–TW-D28; golden cases TW-GC-01–17 recomputed and confirmed, tiered common/edge; ST-01 and ST-02 updated; EP-Plan-Engine CR-09 added for the "Boards" summary):
- **Brace:** free-standing racks get one diagonal 2x4 brace per section, flat behind the back frame, from the bottom of one end upright to the top of the opposite one; at most 4 bays per brace, and braces never need a longer board than the rest of the rack. The rack sits 1½" out from the wall.
- **Lumber limits (TW-D28):** nothing longer than a 16 ft board (wider racks: build two); the default is now **4 × 5** (91½" wide, 20 totes), built entirely from 8 ft 2x4s; the summary shows "Boards: 8 ft". Wall-mounted racks get no brace. New input `mounting` (default free-standing). The tip warning stays for tall free-standing racks and recommends wall mounting.
- **"1 inch" was the vertical gap** in Robert's cramped basement, not side clearance. The public plan keeps the 1½" default gap and ⅜" side play; item 2 below is withdrawn.
- **The contract already supports the brace:** EP-Plan-Engine's turned parts (CR-A) were built in ST-03 and released in 0.1.0; Gate PE-G1 formally accepted them 2026-12-07. The first constraint below was out of date.

**Gate closed 2026-12-07:** Robert confirmed every golden case; ST-01 and ST-02 are `Ready` (ST-02 also needs EP-Plan-Engine CR-09).

Original reopening notes (kept for the record):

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
| [ST-01](ST-01_Inputs-and-validation.md) | Tote wall inputs and validation | Back end | Ready |
| [ST-02](ST-02_Generator.md) | Tote wall generator | Back end | Ready (after ST-01 and EP-Plan-Engine CR-09) |
| [ST-03](ST-03_Totes-cannot-bind.md) | Rail spacing that keeps every tote from binding | Back end | Ready (after ST-02) |
| [ST-04](ST-04_UAT-checks-the-default-tote-wall.md) | UAT checks the default tote wall | Back end | Ready (after ST-02 and Gate RP-G2) |
| [ST-05](ST-05_Showcase-builds-and-tote-names.md) | Tote wall showcase builds and tote names | Back end | Ready (after ST-02 and EP-Plan-Engine CR-10) |
| [ST-06](ST-06_Tote-wall-declares-its-elevations.md) | The tote wall declares its front elevation, for release 0.4.0 | Back end | Proposed (after EP-Plan-Engine CR-15) |
| [CR-07](CR-07_Tote-wall-reports-its-checks.md) | The tote wall reports its checks (→ ST-01), for release 0.4.0 | Back end | Proposed (after EP-Plan-Engine CR-16) |
| [CR-08](CR-08_Tote-wall-width-limit.md) | Tote wall can be limited to a width (→ ST-01), for release 0.4.0 | Back end | Proposed (after CR-07) |
| [CR-09](CR-09_Tote-wall-build-steps-and-part-letters.md) | Tote wall build steps, one action each (→ ST-02), for release 0.5.0 | Back end | Backlog (needs EP-Plan-Engine/CR-21, CR-10) |
| [CR-10](CR-10_Tote-wall-part-letters.md) | Tote wall part letters (→ ST-02), for release 0.5.0; split out of CR-09 | Back end | Backlog (needs EP-Plan-Engine/CR-22) |
| [CR-11](CR-11_Tote-presets-for-more-brands.md) | Tote presets for HDX, Commander and Member's Mark (→ ST-01), for release 0.5.0 | Back end | Backlog |
| [CR-12](CR-12_Tote-wall-version-2.md) | Tote wall version 2, in up to 18 steps that describe their pictures (→ CR-09), for release 0.7.0; built before it was written (#563) | Back end | In UAT |

## Release
Not released alone: it ships in **0.3.0** with EP-Model-Viewer, which draws its default build on the home page and `/tote-wall` (see [REL-0.3.0](../releases/REL-0.3.0.md)). Adjusting it comes with EP-Configurator in 0.4.0. Gate TW-G2 reviews the model through EP-Model-Viewer, locally or in UAT.

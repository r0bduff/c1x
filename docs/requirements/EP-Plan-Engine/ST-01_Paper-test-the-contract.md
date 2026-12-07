# ST-01: Paper-test the plan contract

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Analysis (no production code) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | none |
| Design refs | design doc §5.1–5.5; [decisions.md](decisions.md) PE-D6–PE-D11 |

## Intent
To check the plan contract against two very different plans before any of it is coded, so Robert can fix gaps while they cost nothing, because changing the contract after builds and features depend on it means rework everywhere.

## Definition of done
This story is complete when Robert can read one document showing how the tote wall and the cordless tool organizer each map onto the contract, every place either doesn't fit, and a concrete list of contract changes to make before ST-03 and ST-04 start.

## Verified when
1. Every input, part type, cut, hardware line, step, summary value and rule of both prototypes appears in the mapping.
2. Every misfit has a proposed resolution Robert can accept or reject in one line.
3. The recommended changes are specific enough to become change requests to ST-03/ST-04 without further analysis.

## Requirements
1. Map **two plans** onto the contract as specified in the design doc §5.1–5.5 and ST-03/ST-04 of this epic:
   - **The tote wall:** `prototypes/tote-wall-model/` and [`EP-Tote-Wall/decisions.md`](../EP-Tote-Wall/decisions.md).
   - **The cordless tool organizer:** `prototypes/cordless-tool-model/` (README, `generator.js`, `viewer.html`), a wall-hung plywood unit.
2. For each plan, produce tables for:
   - **Inputs:** key, type (number / choice / bool / catalog reference / repeating group), unit, min, max, step, default, optional?, `visibleWhen`, dimension kind (user-set, derived, fixed by material, counted).
   - **Parts:** each part type with part-number prefix, role, stock, how each dimension is derived, orientation, cuts, appearance, assemble hint, group, step.
   - **Hardware, assembly steps** (with part numbers), **summary values** (single or table) and **validation rules** (shared rule or plan-specific, thresholds, error or warning).
3. Confirm or correct these **known misfits**, then look for more:
   1. **Cuts inside a part: decided** (PE-D6): parts are rectangular blanks with `hole`, `slot` and `clip` cuts. Check that the organizer's cuts fit ST-03's cut model exactly, including face axes and (u, v).
   2. **Sheet goods:** plywood with thickness as a user input (½–¾", step ⅛); reference data only has dimensional lumber.
   3. **Origin below zero:** the organizer's origin is the unit's bottom and its drills hang below Y = 0; CLAUDE.md puts the origin at the floor. ST-03's checker allows reference parts below zero; is that enough, or does a wall-hung plan need a mounting height?
   4. **Summary units:** check `sqft` covers plywood area.
   5. **Reference groups:** check PE-D8's `group` id covers the drills (head, handle, battery as one tool).
   6. **Diagonal parts:** the tote wall is gaining a diagonal back brace (see [EP-Tote-Wall epic.md](../EP-Tote-Wall/epic.md), "Reopened 2026-12-06"). The axis-aligned-only orientation in ST-03 can't describe it. Propose the smallest contract change that can (e.g. a rotation about the part's thickness axis, with angled end cuts for the cut list), and how the cut list, the `PlanResultChecker` overlap and bounds rules, and the viewer treat a rotated part.
4. For every misfit propose one of: change the contract (exactly how), handle it inside the plan (how), or out of scope (why that's acceptable).
5. End with a **recommendation**: the contract changes to make before ST-03/ST-04, each phrased as a change request, or "no changes".
6. Not in this story: any code, or edits to requirement files other than this story's status and notes.

## Assumptions
- Both prototypes in `prototypes/` reflect Robert's current intent for each plan.
- Decisions marked Decided in [decisions.md](decisions.md) are fixed; Claude's calls may be challenged.
- Robert reviews the result at Gate PE-G1 before ST-03 and ST-04 start.

## Acceptance criteria
1. **ST-01.AC1** `docs/requirements/EP-Plan-Engine/paper-test.md` exists and contains the input, part, hardware, step, summary and rule tables for both plans.
2. **ST-01.AC2** Every misfit (known and newly found) has a proposed resolution and a one-line reason.
3. **ST-01.AC3** The recommendation lists contract changes (or "no changes"), each written so it can become a CR to ST-03 or ST-04.
4. **ST-01.AC4** No production or test code is added or changed.

## Questions
Non-blocking (analysis continued with a marked proposal; see [paper-test.md](paper-test.md) §9):
1. **Q1** Does the tote wall's diagonal brace go on the back (wall-side) face of the back frame? Proposal used: yes, Z −1 1/2 … 0, because totes and rails fill Z 0 … d.
2. **Q2** Organizer: build to plywood's nominal (3/4") or actual (23/32") thickness? Proposal: actual, from sheet stock data, in the organizer's epic.
3. **Q3** Organizer: range and default for a `mountHeight` input? Proposal: 24"–72", step 1/2", default 48" (placeholder).

## Implementation notes
- Deliverable: [paper-test.md](paper-test.md). Both plans mapped (inputs, parts, hardware, steps, summary, rules); 6 known misfits confirmed or corrected plus 10 new ones (M7–M16); recommendation = five CRs (CR-A, CR-B, CR-C to ST-03; CR-D to ST-04; CR-E to ST-08) plus a deferred list.
- The tote wall is mapped from TW-D1–TW-D22 and EP-Tote-Wall/ST-02 (the requirements), not the prototype's older inputs (`bayOpening`, `rackDepth`).
- The brace worked example (§5.5) assumes a 2x4 laid flat behind the back frame with plumb ends, spanning the full frame height; it illustrates the contract change and is not a tote-wall decision.
- Arithmetic for the worked examples was checked with a throwaway script (not committed). No code added or changed (ST-01.AC4).

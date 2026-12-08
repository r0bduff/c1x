# EP-Builds-and-Guide

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Planned: stories not yet written |
| Branch | none: stories use their release branch (RP-D22) |
| Agents | Back end, Front end |
| Key | `BG` |
| Design | platform design doc §5.6–5.9 |

## Why
"Generate plans for my model" is the product: an interactive build guide on the phone in the garage, sized to the user's build. Printing is a stretch goal.

## Already decided (from discussion)
- `POST /api/v1/builds` saves plan id, version, canonical inputs, reference snapshot and hash; returns a short id. Owner column nullable (accounts later). Identical inputs may reuse a record.
- `GET /api/v1/builds/{id}` and `GET /api/v1/builds/{id}/guide`; guide cached by build hash + guide pipeline version.
- Guide sections: overview (model, size, inputs, share link) · bill of materials · cut list by part number (tap a part: count, size, details, highlighted in 3D) · assembly, one step per screen with that step's parts highlighted and earlier parts dimmed.
- Phone-first, tablet-friendly; large tap targets; screen kept awake; usable on spotty Wi-Fi once loaded.
- Progress (cuts ticked, steps done, current step) in `localStorage` keyed by build id. No accounts.
- v1 cut list is plain (grouped by part number, quantities, 1/16" lengths, simple stock count); optimization is EP-Cut-Optimizer.
- Step text: an agent drafts, Robert edits (workflow still to be designed).

## Notes for story writing (from the 2026-12-06 review)
- **Regenerate from the snapshot, not the catalog.** A saved build may use a tote that was later retired. Configure falls back to the default for retired ids (EP-Plan-Engine ST-05.AC9); rebuilding a saved build must instead use the reference snapshot stored on the build, or the "regenerates identically forever" promise breaks.
- **Ripped parts in the v1 stock count.** A ripped rail is listed as stock `2x4` at 1 11/16 wide; two come from one 2x4 length. The simple stock count must count board lengths, not parts (50 tote-wall rails at 30" ≈ 25 × 30" of 2x4, plus kerf), or the shopping list buys twice the rail lumber.

## Expected stories (outline)
Build records + short ids · guide endpoint (BOM, cut list, steps) · guide caching · guide route and layout · cut list view · step-by-step view with 3D highlighting · progress tracking · generate button on the configurator.

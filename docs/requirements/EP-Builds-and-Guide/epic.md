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
"Generate plans for my model" is the product: an interactive build guide on the phone in the garage, sized to the user's build. Printing is a stretch goal. *(Superseded: the PDF ships in 1.0; see Release split.)*

## Release split (review of 2026-12-15)
The bullets below were written on 2026-12-06, before the release plan to 1.0 and Robert's later decisions. They now split across two releases:

- **0.6.0, build guide** (release plan items 25–27, 35–38): the step player with progress saved on the device, the build page, the exploded view, the server-built PDF and print styles. Stories for these are reviewed with 0.6.0.
- **After 1.0, build records** (release plan item 85): `POST /api/v1/builds`, short ids, the nullable owner column, `GET /api/v1/builds/{id}`, guide caching by build hash, and the snapshot rule in the notes below. Welcome email 1 waits on these.

What the 0.6.0 stories must not assume from the bullets below, because it has changed since they were written:
- **No build id before 1.0.** Progress is keyed by something that exists in 0.6: the design held in the page address (EP-Plan-Page ST-04), not a build id. When build records arrive after 1.0, they adopt that key rather than replace it, so no saved progress is lost.
- **Step content comes from the configure result.** Phases, step text, part letters and the cut layout are added to the engine result in 0.5.0 (EP-Plan-Engine CR-21, CR-22; EP-Tote-Wall CR-09; EP-Cut-Optimizer ST-01, ST-02). A separate guide endpoint would repeat that work; the 0.6.0 stories decide whether one is still needed, and if so, it reads the same result.
- **The way in is the plan page's Plan → Build steps** (EP-Plan-Page ST-01), not a generate button on a configurator (EP-Configurator was folded into EP-Plan-Page).
- **The PDF is a 1.0 feature, built on the server** (Robert's decision; release plan item 35), not a stretch goal.
- **Paid plans are locked on the server.** Any guide, PDF or build endpoint goes through the catalog's released check (EP-Plan-Engine CR-20 Req 5) and, from 0.7.0, the purchase check.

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

## Expected stories (outline, 2026-12-06; see Release split)
Build records + short ids *(after 1.0)* · guide endpoint (BOM, cut list, steps) *(0.6.0 decides if needed)* · guide caching *(after 1.0)* · guide route and layout · cut list view · step-by-step view with 3D highlighting · progress tracking · ~~generate button on the configurator~~ *(now Plan → Build steps on the plan page)*.

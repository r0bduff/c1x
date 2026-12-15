# EP-Power-Wall

| Field | Value |
|---|---|
| Type | Plan epic |
| Plan | `drill-battery-wall@1` · Paid · $10 · Category "Storage" · area Garage and home |
| Release | 0.6.0, hidden on the live site until 1.0 (EP-Plan-Engine CR-20, CR-24) |
| Status | Draft, waiting on Gate PW-G1 |
| Agents | Back end |
| Key | `PW` |
| Design | [decisions.md](decisions.md), [golden-cases.json](golden-cases.json), concept model `power-wall.js` (to be copied to `prototypes/power-wall-model/`), approved prototype `prototypes/cordless-tool-model/` |

The plan id `drill-battery-wall` is the one already announced in the catalog. Robert may rename it before it is built (Question 1); every file here uses it until then.

## Why
The power tool and battery wall is the second plan and the first paid one. Drills hang by the handle through U-slots, chargers sit on a shelf with their cords out the side, and spare packs stand on a plain shelf below. It teaches two new skills: laying out repeated slots and hanging a loaded rack on studs with a French cleat. It is also the first wall-hung plan, so it is the first to carry the wall-hung notice and an anchoring step the builder can't skip.

## Goals
- `drill-battery-wall@1` registered as a paid plan, served by the existing endpoints, hidden live and shown in UAT.
- Inputs: number of tools, slot spacing, depth, cubby height, charger gap, battery kit, chargers, and the shared wall inputs (stud spacing, first stud, free wall length).
- Every part with its letter, size, position, cuts (slots, clipped corners, cord hole, 45 degree bevels) and explode offset; the gear (drills, chargers, packs, power strip, bit cases) as reference parts; screw heads as hardware parts.
- 21 build steps in seven phases with captions, checks, cautions, exact fasteners, two anchoring steps and step views.
- No load rating anywhere; the site's one wall-hung notice shows instead (Robert, 2026-12-15).
- Golden cases pass exactly, from the smallest rack that lands on two studs to the widest that fits a sheet.

## Non-goals
- Anything in `web/` (the step player, the exploded view and the anchoring gate are EP-Model-Viewer and EP-Builds-and-Guide work).
- Cutting diagrams and sheet counts for the plywood (EP-Cut-Optimizer; the full plywood diagram is 0.8).
- Masonry walls (wood studs only in 1.0, CR-32), brand-fitted battery holders or a battery rail (Robert, 2026-12-14), the yard tool module (a later idea in the garage plan list).
- The wall and studs drawn as parts (PW-D24).
- Prices and payment (0.7).

## Anti-goals
- A rack that can be hung without landing on at least two studs.
- Any load rating (Robert, 2026-12-15).
- A guessed screw or pack size in a released plan: each stays [TBD] until confirmed (writing guide rule 10).
- Any power wall knowledge outside `Plans.Core`'s power wall folder and its tests.

## What it builds on
- **0.5:** EP-Plan-Engine CR-21 (steps in phases with words), CR-22 (part letters), CR-23 (sheet goods: `plywood-3-4`), CR-20 and CR-24 (paid plans stay on the server, card facts).
- **0.6:** EP-Plan-Engine CR-29 (the 45 degree bevel for the French cleat), CR-30 (cylinders, the hardware role and look), CR-32 (stud spacing, first stud, free wall length, the fewer than 2 studs check, the anchoring step rule and the wall-hung notice), EP-Builds-and-Guide ST-06 (explode per part, view per step).
- **Possibly new:** a battery pack reference catalog (Question 8). Today the engine's reference catalogs hold only totes.

## Gate PW-G1 (before any story starts)
Robert answers the blocking questions below (1 to 8) and reviews every decision in [decisions.md](decisions.md) and every `proposed` case in [golden-cases.json](golden-cases.json). If the panel thickness changes (Question 2), the golden cases are recomputed before he confirms them. Then ST-01 and ST-02 can move to Ready.

## Stories

| ID | Title | Agent | Size |
|---|---|---|---|
| [ST-01](ST-01_Inputs-generator-and-golden-cases.md) | Power tool wall inputs, generator and golden cases | Back end | L |
| [ST-02](ST-02_Build-steps.md) | Power tool wall build steps | Back end | M |

## Questions for Robert
Settled 2026-12-15 (PW-D26): Robert asked for high-level calls only, so Claude made the rest. Gate PW-G1 still needs two things before ST-01 is Ready: the stud screw spec (PW Questions 4 and 6 in the history of this file) must come from a tested build or the screw maker's published rating, never a guess (no load limit is needed: Robert, 2026-12-15, no load rating, one generic notice); and the golden cases are recomputed at 23/32.

## Release
Built in 0.6.0 and checked in UAT with unreleased plans shown. Goes on sale with every plan at 1.0. Robert hasn't built it, so it sells at half price ($5.00) until his own build or 5 customer builds, whichever comes first (prices with cents from 0.7).

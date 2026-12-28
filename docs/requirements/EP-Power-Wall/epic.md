# EP-Power-Wall

| Field | Value |
|---|---|
| Type | Plan epic |
| Plan | `drill-battery-wall@1` · Paid · $10 · Category "Storage" · area Garage and home |
| Release | 0.6.0, on sale on the live site with 0.6.0 (EP-Paid-Plans PA-D12) |
| Status | Draft 2 approved by Robert 2026-12-22 (golden cases confirmed). Both stories can go Ready once EP-Cut-Optimizer CR-03 is built (PW-D45: crosscut first) |
| Agents | Back end |
| Key | `PW` |
| Design | [decisions.md](decisions.md), [golden-cases.json](golden-cases.json), concept model draft 2 `prototypes/power-wall-model/power-wall.js` (the live draft page is linked from the power wall task); the draft 1 prototype `prototypes/cordless-tool-model/` is superseded; both removed 2026-12-27, in git history |

The plan id `drill-battery-wall` is the one already announced in the catalog and is kept (PW-D26).

## Why
The power tool and battery wall is the second plan and the first paid one. Tools hang through open slots in the bottom, and chargers and spare packs share a shelf that tilts toward you, with their cords out the side (PW-D35). It teaches three new skills: laying out repeated slots, marking a sloped shelf from two measured points, and hanging a loaded rack on studs with a French cleat. It is also the first wall-hung plan, so it is the first to carry the wall-hung notice and an anchoring step the builder can't skip.

## Goals
- `drill-battery-wall@1` registered as a paid plan, served by the existing endpoints and on sale on the live site with 0.6.0 (EP-Paid-Plans PA-D12).
- Inputs: number of tools, slot spacing, depth, tool height, charger gap, battery kit, chargers, and the shared wall inputs (stud spacing, first stud, free wall length).
- Every part with its letter, size, position, cuts (slots, cord hole, 45 degree bevels), the charger shelf's 1 in 4 turn and explode offset; the gear (drills, impact drivers, multi-tools, grinders, chargers, packs, power strip, bit cases) as reference parts; screw heads as hardware parts.
- 18 build steps in six phases with captions, checks, cautions, exact fasteners, one anchoring step and step views.
- No load rating anywhere; the site's one wall-hung notice shows instead (Robert, 2026-12-15).
- Golden cases pass at the stock's real 23/32 thickness, from the smallest rack that lands on two studs to the widest that fits a sheet.

## Non-goals
- Anything in `web/` (the step player, the exploded view and the anchoring gate are EP-Model-Viewer and EP-Builds-and-Guide work).
- The sheet layout and its drawing (EP-Cut-Optimizer ST-02, EP-Builds-and-Guide ST-11); this plan's golden cases only carry the sheet count.
- Masonry walls (wood studs only in 1.0, CR-32), brand-fitted battery holders or a battery rail (Robert, 2026-12-14), the yard tool module (a later idea in the garage plan list).
- Drywall drawn as a part (only the used studs are drawn, as context, PW-D26).
- Prices and payment (EP-Paid-Plans, also in 0.6.0).

## Anti-goals
- A rack that can be hung without landing on at least two studs.
- Any load rating (Robert, 2026-12-15).
- An unstated screw or pack size in a released plan: each is set in decisions.md before its story is Ready (writing guide rule 10).
- Any power wall knowledge outside `Plans.Core`'s power wall folder and its tests.

## What it builds on
- **0.5:** EP-Plan-Engine CR-21 (steps in phases with words), CR-22 (part letters), CR-23 (sheet goods: `plywood-3-4`), CR-20 and CR-24 (paid plans stay on the server, card facts).
- **0.6:** EP-Plan-Engine CR-36 (the charger shelf's fixed turn about its length axis), CR-29 (the 45 degree bevel for the French cleat), CR-29 Req 7 (parts that match after a half turn share a number, so both cleats are CL-01), CR-30 (cylinders, the hardware and context roles and looks), CR-32 (stud spacing, first stud, free wall length, `STUDS_TOO_FEW`, the anchoring step rule and the wall-hung notice), EP-Builds-and-Guide ST-06 (explode per part, view per step), EP-Builds-and-Guide ST-11 (a build page for a plan cut only from sheets), and CR-37 (price rows for `wood-glue`, `wood-screw-1-5-8in`, `wood-screw-1-1-4in`, and flat-head searches for the stocked `wall-screw`).
- **Shopping list (CR-25, CR-30 Req 1):** the gear stand-ins are not catalog items and make no shopping line (PW-D31).

## Gate PW-G1 (passed 2026-12-16)
Robert settled the high-level calls on 2026-12-15 and delegated the rest (PW-D26). On 2026-12-16 the dev review's section C was worked through: every golden case was recomputed at 23/32 and confirmed, three cases were added (24 in stud spacing, a short free wall, a first stud that lands only one stud), and PW-D28 to PW-D34 settle the rounding rule, the first stud, gear placement, fasteners, the cleats' shared part number, the summary key and the outline test.

## Stories

| ID | Title | Agent | Size |
|---|---|---|---|
| [ST-01](ST-01_Inputs-generator-and-golden-cases.md) | Power tool wall inputs, generator and golden cases | Back end | L |
| [ST-02](ST-02_Build-steps.md) | Power tool wall build steps | Back end | M |
| [CR-01](CR-01_Steps-3-to-5-laid-flat.md) | Steps 3 to 5 show the pieces laid flat (#485) | Back end | S |
| [CR-02](CR-02_Common-sizes-and-stud-wording.md) | Common sizes, and clearer stud wording, for release 0.7.0 | Back end | S |

## Draft 2 (2026-12-22)
Robert reviewed the draft 1 model on 2026-12-17 and redirected it: a charger shelf that tilts toward you, no lower shelf, tools hanging through slots by the head or battery foot, and better tool models (PW-D35 to PW-D50). The draft 1 rows stay in decisions.md for the record; Gate PW-G1 above covers draft 1 only.

## Questions for Robert
- None. PW-D45 was settled on 2026-12-22: crosscut first.

## Release
Built in 0.6.0, checked in UAT and on sale on the live site when 0.6.0 ships (EP-Paid-Plans PA-D12). Robert hasn't built it, so it sells at half price ($5.00) until his own build or 5 customer builds, whichever comes first.

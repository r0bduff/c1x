# CR-11: Tote presets for HDX, Commander and Member's Mark

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Change request (→ ST-01, TW-D17) |
| Agent | Back end |
| Size | S |
| Release | 0.5.0 |
| Depends on | ST-01 (tote catalog input), ST-03 (rail spacing from the rim overhang); nothing else |
| Design refs | TW-D17 (amended 2026-12-15); `docs/design/revised/Plan.dc.html` tote picker (ids `hdx-27`, `commander-27`, `members-mark-27`); EP-Model-Viewer `reference/tote-models.html`; Robert, 2026-12-15: "give it your best guess" |

## Intent
To let a person pick the 27 gallon tote they actually bought at Home Depot, Lowe's or Sam's Club and get a rack sized for it, so the tote picker on the new plan page offers more than one brand, because most people won't own a Greenmade and Robert chose best-guess sizes over waiting for measured ones.

## What changes
- **TW-D17** said only `greenmade-27` ships until other brands are measured. It now ships three more rows from store listing sizes, with the lip height estimated, each marked not verified (Robert, 2026-12-15).
- The tote catalog (`tote_models`) gains three rows by migration. The plan's tote input already lists the catalog, so the picker shows them with no front-end change.

## Already built, kept as is
The catalog table and its columns, `Verified` in the API, the custom tote, the rail spacing rule (TW-D6, TW-D29) and every check. The default stays `greenmade-27`, so no existing golden case changes. The `Hdx27` row in the core tests' in-memory provider is test data and stays as it is.

## Definition of done
This change is complete when the plan's tote input lists four catalog totes, each new one configures a rack with no errors, and its response says the tote isn't verified.

## Verified when
1. The tote picker on UAT lists Greenmade, HDX, Commander and Member's Mark, Greenmade first.
2. Picking each new tote at the default 4 × 5 builds a rack with no errors.

## Requirements
1. **Rows.** Add by an EF migration (TW-D17), all with nominal 27 gal, `Verified = false`, no verified-by or date, `Retired = false`:

   | Id | Brand | Model | Store | Rim width | Depth | Height with lid | Lip height | Rim thickness |
   |---|---|---|---|---|---|---|---|---|
   | `hdx-27` | HDX | Tough Tote 27 gal | Home Depot | 19.625 | 28.5 | 15.25 | 13.625 | 1.25 |
   | `commander-27` | Project Source | Commander 27 gal | Lowe's | 20.625 | 30.625 | 14.5 | 12.875 | 1.25 |
   | `members-mark-27` | Member's Mark | 27 gal | Sam's Club | 20.625 | 30.625 | 14.5 | 12.875 | 1.25 |

2. **Source note** on each new row: "Store listing size. Lip height and rim thickness are estimates; measure your own tote if it's a tight fit." (shown wherever the catalog's source note shows).
3. **Order.** The tote input lists Greenmade first, then HDX, Commander, Member's Mark (catalog order by a sort column or the seed order, whichever the catalog already uses).
4. **Golden cases.** Add TW-GC-29, TW-GC-30 and TW-GC-31 (or the next free ids if those are taken): the default 4 × 5, gap 1.5, free-standing, with each new tote. The build agent computes the expected outputs from the decisions.md formulas, and the reviewer recomputes at least the bay opening, overall width and overall height by hand.
5. Not in this change: measured sizes (a later migration replaces a row's numbers and sets `Verified = true`, TW-D17), other tote side styles in the model (EP-Model-Viewer CR-12 Req 7), and any warning for unverified totes.

## Where the numbers come from
- Rim width, depth and height: two store-listing sources agree within 1/4 in (the viewer's reference file, and a public tote rack calculator Robert pointed to), rounded to 1/8 in; the taller height is used where they differ.
- Lip height: height with lid minus 1 5/8, the lid depth of Robert's measured Greenmade (14 1/2 tall, lip 12 7/8).
- Rim thickness: the Greenmade's 1 1/4, which gives each rail 1 1/8 in of lip (TW-D7).
- Listed sizes can be 1/4 to 1/2 in off (Greenmade's listing is, against Robert's tape), so the rows stay unverified.

## Assumptions
- Commander and Member's Mark list identical sizes, so they build identical racks; that's expected.

## Acceptance criteria
1. **CR-11.AC1** Given `GET /api/v1/plans/tote-wall`, then the tote input's options are `greenmade-27`, `hdx-27`, `commander-27`, `members-mark-27`, in that order.
2. **CR-11.AC2** Given each new golden case, then the configure response matches it exactly and has no errors.
3. **CR-11.AC3** Given `tote=hdx-27`, then the response's tote spec carries the row's sizes and `verified: false`.
4. **CR-11.AC4** Given every existing TW golden case, then its output is unchanged.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

# CR-15: Cut notes in the cut list

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Change request (→ ST-01 cut list) |
| Agent | Front end |
| Size | XS |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine CR-39 (`cutNote` in the configure response) |
| Design refs | Follow-up #411 (from #289); `docs/design/revised/Build.dc.html` cut list |

## Intent
To show each part's cut note under its name in the build page's cut list, so a builder cutting the cold frame's rafters or the workbench's trim knows the angle before they cut, because the cut list today shows only sizes.

## What changes
- `cutRows` in `web/src/app/pages/build/build-data.ts` gains `note` from the part's `cutNote`; the cut list draws it in a smaller muted line under the part name.

## Already built, kept as is
The cut list's rows, grouping by part number, letters and "from" boards (ST-01); parts sharing a part number share their cuts, so one note per row.

## Definition of done
This change is complete when every cut list row whose part has a `cutNote` shows it under the name, rows without one look as before, and print shows the note too.

## Requirements
1. **Row.** `note` is the first part's `cutNote` in the group; empty when absent.
2. **Look.** Under the part name, in the design system's small muted text, wrapping on phones; nothing drawn when empty.
3. **Print.** The note prints with its row (ST-02's print styles).
4. **Phones first.** Checked at 375 × 812 and 1280 × 800.

## Acceptance criteria
1. **CR-15.AC1** Given a configure response where part C has `cutNote` "Miter both ends at 22 1/2°, parallel", then row C shows that text under its name.
2. **CR-15.AC2** Given TW-GC-01's response, then no row shows a note and the cut list matches its earlier snapshot.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

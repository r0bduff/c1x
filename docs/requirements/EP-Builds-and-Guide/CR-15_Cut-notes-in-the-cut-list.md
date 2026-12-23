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
2. **CR-15.AC2** Given TW-GC-01's response, then only the brace row (E) shows a note, its `cutNote`, and the cut list is otherwise as before.

## Questions
(none)

## Implementation notes
**Built** (front end only): `cutRows` gives each row a `note` (the first part's `cutNote`, else empty); the cut list draws it under the name in 14 px graphite, and nothing when empty. The name cell stacks on phones so the note sits under the name.

**Choices**
- *AC2 as first written was false:* TW-GC-01's braces have mitered ends and the response sends their `cutNote`, so row E shows it (requirement 1). The AC line is corrected.
- The note is drawn as the server words it, fractions as plain text: it is a sentence, not a single length.
- *Print:* no new style; the note is part of its row.

**Proof by AC**
- AC1: `CR15_AC1` (`build/build.spec.ts`, and `e2e/build.spec.ts` at both sizes).
- AC2: `CR15_AC2` (same two files).
- Requirement 3 (print): the browser test checks the note shows under print media.

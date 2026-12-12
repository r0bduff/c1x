# CR-15: Plans declare the views they can be drawn in

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-05, ST-08) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.4.0 (proposed; Robert sets it when he moves the card to Ready) |
| Depends on | none |
| Design refs | EP-Drawings DR-D2, DR-D3, DR-D10; CR-10 (showcase presets, the same pattern); ST-03 (summary values); EP-Model-Viewer MV-D7 (generated client) |

*Number checked against the files on 2026-12-12 (CR-13 is the highest in the folder). The Home draft holds CR-14 and the checks work CR-16; if a different number is taken first, this takes the next free one when it is filed.*

## Intent
To let each plan say which flat views it can be drawn in, so the plan page and the home page can show a drawing of any plan without plan-specific page code, because only the plan knows which sides of its build are worth drawing and which of its numbers belong on the drawing.

## What changes
- ST-05 said a plan declares its identity, inputs and how to generate parts. Now it may also declare up to 4 **views**. Default: none.
- ST-08 said `GET /api/v1/plans/{id}` returns the plan, its inputs and its showcase builds. It now also returns `views`, in declared order (an empty list when none).
- Nothing about configuring, parts, summary, extent or validation changes.

## Definition of done
This story is complete when a plan can declare up to four named views, a bad declaration stops the app starting with a clear message, the plan's detail answer lists the views, and a test proves every declared view of every registered plan is usable.

## Verified when
1. `GET /api/v1/plans/{id}` shows a `views` list (empty for a plan that declares none).
2. A plan declaring 5 views, two views with the same id, or a view with a blank title stops the app starting, with a message naming the plan and the problem.
3. A view that asks for height marks from a summary value that isn't a table of lengths fails the test suite, naming the plan and view.

## Requirements
1. **A view is:**
   - `id`: lower-case letters, digits and hyphens, starting with a letter, 1–24 characters, unique within the plan. It is what other things point at (DR-D10); it is never shown to people.
   - `title`: the name shown with the figure, 1–40 characters, for example "Front elevation".
   - `direction`: one of `front`, `back`, `left`, `right` (DR-D3; the 0.4 drawing implements front only, EP-Drawings ST-01). Front looks at the build from the room side (screen right is the plan's X direction), back from the wall side (screen right is minus X), right from the build's right-hand side (screen right is minus Z, so the room side is on the left), left from its left-hand side (screen right is plus Z). Up is always up.
   - `showReference`: true if the reference parts (the totes) are drawn too.
   - `heightMarks`: optional; `{ table, column }`: the key of a **table** summary value (for example `railHeights`) and the header of its column of lengths from the floor (for example `Rail top`), to be written down the side of the drawing (EP-Drawings ST-02). Absent means no marks.
2. **Registration self-check** (ST-04/CR-10 style, at startup): more than 4 views, a duplicate id, a bad id or title, throws with the plan's id and what's wrong.
3. **A test over every registered plan** that has views: configure the plan with no inputs; for each view that names `heightMarks`, the result's summary has a table with that key with that column, every cell a number in inches. The failure names the plan and the view. A plan with no views passes trivially.
4. `GET /api/v1/plans/{id}` returns `views` as `[{ id, title, direction, showReference, heightMarks: { table, column } }]` in declared order (`heightMarks` null when absent). The committed API document and the generated web client (MV-D7) include it so CI's staleness check passes.
5. Not in this story: any plan's views (each plan's own story, EP-Tote-Wall ST-06), the drawing itself (EP-Drawings), a top view, sections.

## Assumptions
- EP-Plan-Engine ST-03, ST-05, ST-08 and CR-10 are released (0.1.0, 0.3.0).
- Summary values have a key and, for tables, columns of typed cells (ST-03 as built).

## Acceptance criteria
1. **CR-15.AC1** Given a test plan with 2 views, when its detail is read, then `views` lists both, in order, with id, title, direction, `showReference` and `heightMarks`.
2. **CR-15.AC2** Given a plan with none, then `views` is `[]`.
3. **CR-15.AC3** Given 5 views, a repeated id, an id of `Front` or `1st`, or a blank or 41-character title, when the plan registers, then startup fails with a message naming the plan and the problem.
4. **CR-15.AC4** Given a test plan whose view asks for `heightMarks` from a single value, from a missing key, or from a column that isn't lengths, then the registered-plans test fails, naming the plan and the view; given a table of lengths, it passes.
5. **CR-15.AC5** Given the committed API document and generated client, then both include `views`, and the CI staleness check passes.
6. **CR-15.AC6** Given a plan that declares no views, every existing golden case and every existing endpoint answer is byte-for-byte as before except for the new empty `views` on the detail.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
(filled in by the build agent)

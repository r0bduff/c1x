# ST-04: Tote wall page shows the default build

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-01, ST-02, ST-05; EP-Tote-Wall ST-02 |
| Design refs | [decisions.md](decisions.md) MV-D5, MV-D10; `docs/design/SPEC.md` "Configurator" (right panel); `docs/design/mockups/configurator.mockup.html` |

## Intent
To show the default tote wall from the backend on the plan's own page, with its real size, tote count and rail heights, so Robert (Gate TW-G2) and later users see exactly what the engine generates, because the page today shows demo numbers from an older design.

## Definition of done
This story is complete when `/tote-wall` draws the default build from the configure endpoint in the drag viewer and shows the API's summary values, with no demo data. Adjusting the build is not part of this story.

## Verified when
1. `/tote-wall` shows the braced default rack and the width and tote count exactly as the API texts them (e.g. `91 1/2"` and `20`) from the API.
2. The Rail heights table shows the five rail tops from the API.
3. The 3D / Front / Side buttons turn the real model.

## Requirements
1. On load, call `POST /api/v1/plans/tote-wall/configure` with no inputs and draw the parts in the ST-02 viewer in `drag` mode, with the 3D / Front / Side buttons wired to `setView`.
2. Summary from the API: show the headline values (e.g. width and totes) using their `text` and labels, the other single values (height, depth, boards) in the same mono style, and any table value (Rail heights) as a table. Render whatever summary values the API returns, in order; no tote-wall field names in the page code.
3. Warnings from the API's validation messages show in the existing advisory box style (the default build has the reach warning). No message text is written in the front end.
4. The left-panel inputs from the preview stay as they are but must not show demo numbers: disable them with a short note "Adjusting comes next" until the form stories replace them.
5. The "Take it to the shop" buttons stay as visual placeholders (EP-Builds-and-Guide).
6. Errors (MV-D5): if the call fails, show the empty state in the viewer frame and hide the summary.
7. Stop importing `demo-tote-wall.ts` (see ST-03 Req 6).
8. **Phones (MV-D10):** below 900px the page is one column in this order: plan name, the model full width (4:3) with the 3D / Front / Side pills above it, the summary line, warnings, Rail heights, the disabled inputs with their note, then the shop buttons. The pills and shop buttons are 44px touch targets. The Rail heights table fits 360px without sideways scroll. A sideways drag on the model turns it; a vertical swipe scrolls the page.
9. Not in this story: the form, URL state, live configure on change, the cut list and downloads.

## Assumptions
- As ST-03. The page keeps its approved layout; only the data source changes.

## Acceptance criteria
1. **ST-04.AC1** With the API mocked from the default fixture, the viewer receives exactly the fixture's parts and the summary shows every summary value in the fixture, in order, with its `text`.
2. **ST-04.AC2** The REACH_HIGH warning from the fixture appears in the advisory box with the API's message text.
3. **ST-04.AC3** The page code contains no tote-wall field names (`overallWidth`, `railHeights`, …); a test checks it renders a made-up summary of one single value and one table.
4. **ST-04.AC4** With the configure call failing, the empty state shows and the summary is hidden.
5. **ST-04.AC5** Browser tests (ST-05), with the recorded fixture: on the phone project the sections appear in the Req 8 order, a sideways drag on the model turns it, a vertical swipe scrolls the page, and there is no sideways scroll; on the desktop project the panels sit side by side as in the mockup. Both: no console errors. PR screenshots at both sizes.
6. **ST-04.AC6** Manual check in UAT (release 0.3.0), on Robert's phone and on a desktop: `/tote-wall` matches the API response for the default build, and the model appears within 3 s.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
(filled in by the build agent)

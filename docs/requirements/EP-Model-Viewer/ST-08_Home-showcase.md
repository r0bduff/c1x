# ST-08: The home page model changes builds as it spins

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-03, ST-07, EP-Plan-Engine CR-10, EP-Tote-Wall ST-05 |
| Design refs | [decisions.md](decisions.md) MV-D12; `docs/design/SPEC.md` "Home" |

## Intent
To have the home page model slowly change between a plan's showcase builds while it spins, so a visitor sees that the rack adapts to their space before clicking anything, because "configurable" is the product's promise and a still model doesn't show it.

## Definition of done
This story is complete when the home hero cycles the live plan's showcase builds every 6 seconds while spinning, on phone and desktop, using only what the API returns.

## Verified when
1. On `/`, the tote wall spins and changes to the next build about every 6 s, smoothly, staying centred.
2. A small caption under the model names the build and its size line (e.g. "Five wide · 114 in wide · 25 totes").
3. With reduced motion, the hero shows the first build and stays still.

## Requirements
1. Read the plan's `showcase` (CR-10). Draw the first preset (the default) as ST-03 does today; once drawn, configure the others once each and keep the results.
2. Every 6 s, hand the viewer the next result (ST-07 morph and re-centre); loop. Spin continues throughout at its current slow speed.
3. Caption below the model: the preset name, then the result's headline summary values using their API text, e.g. "Five wide · 114 in wide · 25 totes". No plan field names in page code.
4. A preset that fails to configure or comes back invalid is skipped. With 0 or 1 usable presets, show the default build without cycling (as ST-03).
5. Pause the cycle (and spin) when the tab is hidden or the hero is off-screen; resume where it left off.
6. **Phones:** same cycle and caption below 900px; caption fits 360px on one or two lines; the hero still doesn't catch touch (page scrolls through it).
7. Reduced motion: first build only, no spin, no cycle (as ST-02).
8. Not in this story: dimension lines or tote taps on the home page (`/tote-wall` only, MV-D14).

## Assumptions
- ST-03 and ST-07 are done; the API returns the tote wall's four presets (EP-Tote-Wall ST-05).

## Acceptance criteria
1. **ST-08.AC1** Given a mocked plan with 3 presets, when 6 s pass (fake timers), then the viewer receives preset 2's parts; after 12 s, preset 3's; after 18 s, preset 1's again.
2. **ST-08.AC2** Given a preset whose configure call fails, then it is skipped and the cycle continues without a console error.
3. **ST-08.AC3** Given the page hidden, then no configure call or viewer update happens until it is visible again.
4. **ST-08.AC4** Given reduced motion, then only the first preset is drawn and no timer runs.
5. **ST-08.AC5** Browser tests (ST-05) with recorded responses for the four tote wall presets: the caption changes with each build; phone project: caption fits 375 px, a vertical swipe over the hero scrolls; both: no console errors. PR screenshots of two builds at both sizes.
6. **ST-08.AC6** Manual check in UAT on Robert's phone and a desktop: the home page cycles the four tote wall builds smoothly and centred.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

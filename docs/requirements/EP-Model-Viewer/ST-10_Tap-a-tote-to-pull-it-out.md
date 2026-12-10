# ST-10: Tap a tote to slide it out and see its size

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-04, ST-07, EP-Tote-Wall ST-05 (tote names) |
| Design refs | [decisions.md](decisions.md) MV-D15; brand tokens |

## Intent
To let the user tap or click a tote so it slides out of the rack with a small pop-up naming the tote and its size, so they can check the rack fits the totes they own, because seeing the exact tote and its measurements is the quickest way to trust the plan.

## Definition of done
This story is complete when tapping or clicking any container part on `/tote-wall` slides it out with a pop-up showing its name and size, and tapping again puts it back, on phone and desktop.

## Verified when
1. Clicking a tote slides it smoothly out the front about two-thirds of its depth; a pop-up reads "Greenmade 27 gal tote" and `20 1/4" wide × 30" deep × 14 1/2" tall`.
2. Clicking it again, the close button, or anywhere else slides it back and closes the pop-up; clicking another tote swaps.
3. On a phone, a tap does it; a sideways drag still turns the model without opening anything.

## Requirements
1. **What's tappable** (MV-D15): parts with appearance `container`, on `/tote-wall` (`drag` mode) only. Hover on desktop shows a pointer cursor and a faint highlight. Nothing in the viewer names totes.
2. **Slide out:** the part moves +Z (out of the rack, toward the room) by two-thirds of its Z size over about 0.4 s, eased; back the same way. One part out at a time.
3. **Pop-up** (brand style, pill-rounded card): the part's `name`, then its size as "{X text} wide × {Z text} deep × {Y text} tall" using the part's `lengthText`/`widthText`/`thicknessText` matched to the world axes through its `orientation`; a close button. Placed next to the part on desktop; a bottom sheet over the lower canvas on phones.
4. **Close:** tap the part again, the close button, Escape, a tap outside, a view change, or a model update (ST-07) slides it back.
5. **Phones:** a tap is a touch that moves less than 10 px; more is a drag (turns the model, opens nothing). Close button is a 44 px target. Bottom sheet fits 360 px wide.
6. Keyboard: Escape closes; the pop-up's close button is focusable.
7. Reduced motion: no slide; the pop-up still opens.
8. Not in this story: the home hero (no taps there), non-container parts, adjusting the tote.

## Assumptions
- ST-04 and ST-07 are done; tote parts carry names (EP-Tote-Wall ST-05); `PartDto` has `lengthText`, `widthText`, `thicknessText` (EP-Plan-Engine ST-08).

## Acceptance criteria
1. **ST-10.AC1** Given the default fixture, when a tote is clicked, then it ends 20 in further out in +Z (two-thirds of 30, within 0.01 in) and the pop-up shows "Greenmade 27 gal tote" and `20 1/4" wide × 30" deep × 14 1/2" tall`, exactly as the API texts them (drawn fractions come in EP-Configurator ST-07, 0.4.0).
2. **ST-10.AC2** Given a tote out, when it, the close button, Escape or empty space is clicked, then it returns to its place and the pop-up closes; when another tote is clicked, the first returns and the second slides out.
3. **ST-10.AC3** Given a click on a non-container part, then nothing happens.
4. **ST-10.AC4** Given the phone project, a tap on a tote opens the bottom sheet within the 375 px width; a 30 px sideways drag starting on a tote turns the model and opens nothing.
5. **ST-10.AC5** Given reduced motion, the pop-up opens and the tote doesn't move.
6. **ST-10.AC6** No plan name or the word "tote" in viewer code (ST-02.AC5 still passes). Browser tests both projects, no console errors; PR screenshots at both sizes.

## Questions
(none)

## Implementation notes
**Built** (all in `web/src/app/viewer/`, no page changes):
- `model-stage.ts`: each part carries `reach` (two-thirds of its Z size for `container` parts, else 0) and a slide offset along Z, eased over 0.4 s. `pull(id)` slides one out and every other part back; `pick(ray)` returns the nearest hit's id only if it is a container; `hover(id)` gives the hovered container its own copy of the material with a faint orange glow (the shared material is never touched).
- `parts-scene.ts`: in `drag` mode a pointer-up that moved under 10 px (`TAP_SLOP`) is a tap; it picks, toggles, slides and tells the page. Any other tap (empty space, a non-container) slides back whatever is out. Mouse hover sets the pointer cursor and the glow. The pop-up is placed each frame beside the part's screen box, on the side with room.
- `parts-viewer.ts`: the pop-up (`role="dialog"`, close button 44 × 44), its text built from the part's `name` and `lengthText`/`widthText`/`thicknessText` matched to X (wide), Z (deep) and Y (tall) through `orientation`. Closes on a second tap, the close button, Escape, a pointer-down anywhere outside the model and pop-up, a view change, and any new parts or extent. Under 600 px wide the CSS docks it as a bottom sheet.
- Reduced motion: `pull` moves nothing; the pop-up still opens.

**Decisions the story left open** (all small, none changes a requirement):
- A model change while a tote is out is not a snap: the replaced part morphs from where it is drawn, so it slides back in over ST-07's 0.8 s.
- On a phone the bottom sheet covers the lower canvas, so a bottom-row tote cannot be tapped a second time to put it back; the close button, Escape and tapping elsewhere still work. The browser test uses an upper-row tote for the "tap it again" check.
- Desktop pop-up is at most 420 px wide so a tote's size stays on one line; it flips to the left of the part when the right side has no room.
- Hover glow is `emissive` orange at 0.25; the "faint highlight" had no number.

**Also changed:** the ST-09 comment in `parts-scene.ts` that named the plan ("/tote-wall") made `ST02_AC5` fail on the release branch before this story started; it now says "in drag mode". No other fix to earlier work.

**Test hook:** the canvas answers a `c1x:locate` event with the screen position of a part id (`data-at`), the way `c1x:set-model` lets tests hand it a build. Browser tests need it because the model is drawn in WebGL.

**Not done:** nothing in the story is left out. Faces drawn with fractions come with EP-Configurator ST-07.

**Tests that prove each AC**
- AC1: `ST10_AC1` in `model-stage-pull.spec.ts` (twenty 30 in deep containers; a pulled one ends 20 in out within 0.01; part way at 0.2 s; a front ray picks that tote; hover lights only that tote and leaves the shared look alone) and `e2e/tote-pull.spec.ts` (pop-up reads "Greenmade 27 gal tote" and `20 1/4" wide × 30" deep × 14 1/2" tall`; tote is somewhere else on screen after; desktop pointer cursor).
- AC2: `ST10_AC2` unit (null puts back, another swaps, a new build eases it back) and browser (tap again, close button, Escape, empty space, other page content and a view change each close it; another tote swaps and the pop-up follows on desktop).
- AC3: `ST10_AC3` unit (a ray at the top of the highest part, and at nothing, picks nothing) and browser (tapping that part opens nothing).
- AC4: browser, both sizes: pop-up inside the viewport (bottom sheet inside the canvas on the phone), close button at least 44 × 44, a 30 px drag from a tote turns the model and opens nothing; the home model has no taps.
- AC5: `ST10_AC5` unit (no move) and browser (pop-up opens, tote's screen position unchanged).
- AC6: `npm run api:test` passes `ST02_AC5`; browser tests at phone and desktop with no console errors (the fixtures fail a test on any); screenshots `test-results/shots/{phone,desktop}-tote-wall-tote-out.png`.

**Checks:** api build and 773 api tests (9 skipped, as on the release branch), web build, 121 web unit tests, 28 release-script tests, `api:test` (5), and the full browser suite (113 passed, 21 skipped by design) all passed; after the last small CSS change the ST-10 and screenshot browser tests were re-run.

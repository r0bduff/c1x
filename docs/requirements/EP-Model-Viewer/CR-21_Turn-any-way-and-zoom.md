# CR-21: Turn any way and zoom

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-02, EP-Builds-and-Guide/ST-03) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | MV-D18 (replaces MV-D10's "no pinch-zoom"); Robert, 2026-12-22 (UAT review); design system §5 buttons (Quiet: round icon buttons 44 × 44), §4 icons (24 px box, stroke 2, 18 px in buttons, `aria-label`), §9.3 Model viewer; requirements README "Phones first"; the approved workbench draft's orbit (zoom from a quarter to three times the fitted distance) |

## Intent
To let anyone tilt the model up and down as well as turn it, and zoom in and out, with small +, − and reset buttons in the frame's top right corner, so a builder can look over the top or get close to a joint, because Robert found the 0.6 UAT viewer only turns sideways and can't zoom.

## What changes
- **ST-02** turned the model sideways only (a drag or the auto-spin changed the yaw; the height of the view was fixed) and had no zoom; MV-D10 ruled out pinch-zoom. Drag viewers now also tilt, zoom with the wheel, a pinch and buttons, and reset (MV-D18).
- **EP-Builds-and-Guide/ST-03**'s step player keeps its "Reset view" chip and its Front, Side and Top buttons, and gains the + and − buttons.

## Already built, kept as is
The hero on Home (sways, scroll turns it, no zoom or tilt), the auto-spin until the first touch (SPEC), tap and hover on parts (ST-10), dimension lines and labels, step cameras, Watch it build, the exploded view and Open, CR-20's fit.

## Definition of done
This change is complete when, on the plan page, the build page and the step player, a builder can turn and tilt the model, zoom with the wheel, a pinch or the buttons, and reset it, with a finger and with a mouse, and vertical swipes on a phone still scroll the page.

## Verified when
1. On a desktop, dragging up tilts the plan page model to look down on it, the wheel zooms in and out, and Reset brings back the starting view.
2. On a phone, a pinch zooms, two fingers moved up or down tilt, a one-finger sideways drag turns, and a one-finger swipe up or down still scrolls the page.
3. The +, − and reset buttons sit small in the frame's top right and work with one tap.

## Requirements
1. **Where.** Every viewer in `drag` mode: the plan page, the build page and the step player. Not the Home hero.
2. **Turn and tilt.**
   - Mouse: drag left and right turns (as now); drag up and down tilts, from level (0 degrees, looking straight across) to looking straight down (89 degrees). Same speed as the turn (0.01 radian per pixel).
   - Touch: a one-finger sideways drag turns (as now). A one-finger vertical swipe scrolls the page (`touch-action: pan-y` stays, README "Phones first"). Two fingers moved up or down together tilt.
   - The Front, Side and Top view buttons and the step cameras still set yaw and tilt.
3. **Zoom.** The camera moves along its line of sight toward the build's centre. Limits: from 0.25 times to 2 times the distance CR-20's fit gives at the start view.
   - Mouse wheel or trackpad scroll over the frame zooms (each notch about 10%). When the zoom is at the limit in the wheel's direction, the wheel scrolls the page instead, so a visitor scrolling past the model is never trapped.
   - Pinch zooms, following the fingers.
   - **+** and **−** buttons zoom in and out by 25% per tap, eased over 0.3 s (at once with reduced motion). A button at its limit is disabled (opacity 0.45, the stepper rule).
4. **Reset.** A reset button returns turn, tilt and zoom to the start view and CR-20's fitted distance, eased over 0.6 s (`VIEW_SECONDS`), and doesn't restart the auto-spin. On the step player the existing "Reset view" chip does the same, so the corner shows only + and − there (Robert: "it already has reset").
5. **The buttons.** A group in the frame's top right, 12 px from the top and right edges, in a column on phones and a row on desktop, 8 px apart: Quiet round icon buttons, 44 × 44 (the touch minimum, design system §5), with 18 px line icons (stroke 2, round caps, `currentColor`): a plus, a minus, and for reset a circular arrow. `aria-label`s "Zoom in", "Zoom out" and "Reset view"; `role="group"` with `aria-label="Zoom"`. They show once the model is drawn, never cover the dimension labels' hit area, and are hidden in print.
6. **Nothing else moves under them.** The plan page's "Updating" cue (today top right) moves to the frame's bottom right. The "Drag to turn" hint keeps its place (top left) and its words (Robert's design). On the step player the top right is free today ("Show finished" is top left, the camera chips along the bottom), and the "Pick up at step N?" card covers the buttons while it shows.
7. **Taps stay taps.** A two-finger gesture, a tilt or a zoom never counts as a tap on a part (ST-10's slop still applies to one finger). The auto-spin stops on the first turn, tilt, zoom or button press, as it does on the first drag today.
8. **Labels follow.** Dimension labels, part letters, the pop-up and the step player's follow label stay on their parts at every zoom and tilt.
9. **A new size keeps the user's view.** When the build changes (ST-07), the turn and tilt stay, and the zoom stays the same multiple of the new fitted distance.
10. **Keyboard.** The buttons are reachable with Tab and work with Enter and Space. No new key shortcuts.
11. **Tests.** Unit tests: tilt clamps at 0 and 89 degrees; zoom clamps at 0.25 and 2 times; reset returns all three. Playwright at 375 × 812 with touch (pinch, two-finger tilt, one-finger vertical swipe scrolls the page, the buttons) and at 1280 × 800 (drag up tilts, wheel zooms, the wheel scrolls the page at the zoom-out limit, the buttons); screenshots of the button group at both sizes on the plan page and the step player.
12. Not in this change: panning the model sideways, zoom or tilt on the Home hero, a full-screen view, changing "Drag to turn".

## Assumptions
- The viewer's start view and fitted distance are the ones CR-20 sets. If CR-20 isn't merged yet, the reset distance is today's fitted distance; the behaviour is the same.

## Acceptance criteria
1. **CR-21.AC1** Given the plan page at 1280 × 800, when the mouse drags 100 px up over the model, then the view tilts 1 radian down toward the top view, and never past 89 degrees or below level.
2. **CR-21.AC2** Given the plan page at 1280 × 800, when the wheel scrolls toward the user over the model, then the camera moves closer; when it is already at 2 times the fitted distance and the wheel scrolls away, then the page scrolls.
3. **CR-21.AC3** Given 375 × 812 with touch, when two fingers pinch apart over the model, then it zooms in; when two fingers move up together, then it tilts; when one finger swipes up, then the page scrolls and the model doesn't tilt.
4. **CR-21.AC4** Given any zoom, when + is tapped, then the distance becomes 0.8 times what it was, or the 0.25 limit; at the limit + is disabled. The same for − at 1.25 times and the 2 times limit.
5. **CR-21.AC5** Given the model turned, tilted and zoomed, when reset is tapped, then turn, tilt and distance are the start view's and CR-20's fit, and the auto-spin doesn't resume.
6. **CR-21.AC6** Given the step player, then the corner shows + and − only, and its "Reset view" chip also resets the zoom.
7. **CR-21.AC7** Given the plan page, then the "Updating" cue shows at the frame's bottom right and nothing overlaps the button group at either size.
8. **CR-21.AC8** Given a two-finger gesture that starts on a tote, then no tote slides out.
9. **CR-21.AC9** Given the model zoomed to 0.5 times, when the size changes, then the camera stays at 0.5 times the new fitted distance with the same turn and tilt.
10. **CR-21.AC10** Given the Home hero, then it has no zoom buttons and tilt, wheel and pinch don't change it.

## Questions
(none)

## Implementation notes

- The plan, build guide and step player share the same mouse and touch camera controls. The step player's existing Reset view chip restores the current step's camera and the fitted distance. Front, Side and Top still set the camera direction. The plan's Updating cue now sits at the bottom right.
- Zoom is a multiplier of the viewer's fitted distance. This branch still uses the sphere fit, so it follows the story's fallback until CR-20 lands. Wheel input uses 100 pixels or three lines per approximate notch and returns to page scrolling at the limit. A changed plan size preserves the camera direction and zoom multiplier while updating the default for Reset.
- The viewer keeps projected measurements and the part pop-up clear of the zoom buttons. The Home hero and print stills keep their original controls and camera behaviour.
- `web/e2e/orbit.spec.ts` covers AC1–AC10 by ID on the phone and desktop Chromium projects. It also checks keyboard and print behaviour on the build page and captures the three drag viewers at both sizes. `web/src/app/viewer/orbit.spec.ts` covers AC1, AC4 and AC5 with the tilt and zoom clamps and reset targets. Physical-device coverage remains for UAT.
- The review check verifies that a size label behind the zoomed-in camera hides and returns on Reset. The zoom-limit tests approach each limit with a wheel or pinch gesture, then use a button press to reach the limit. The settings focus test waits for the lazy viewer controls before clicking the optional input.

# ST-04: Home opener: "Build it to fit." with a wall you can resize

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Story (reworks what EP-Model-Viewer ST-03 and ST-08 built on the home page) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | EP-Plan-Engine/CR-24 (the list holds only live plans); EP-Site-Shell header (its see-through look over the opener) and tokens; EP-Drawings ST-01 (flat drawing, used when 3D can't run) |
| Design refs | Revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`), boards `Home`, `HomePhone`: the opener. HA-D5, HA-D9, HA-D12, HA-D14, HA-D15; MV-D5, MV-D10 |

## Intent
To open the site with Robert's "Build it to fit." and a real wall the visitor can pull wider or narrower with one drag, so the user can feel what C1X does in the first five seconds, because the first screen decides whether a visitor stays.

## Definition of done
This story is complete when the home page's first screen is the revised design's drafting-grid opener: the approved words and button on the left, and the first live plan's default build that assembles on load, sways gently and resizes live when its orange handle is dragged or moved with the keyboard. The 0.3.0 cycling showcase is gone.

## Verified when
1. `/` opens on the drafting grid with "Build it to fit.", the three steps and an orange "Plan your build" button, and the tote wall assembles to the right of the text.
2. Dragging the orange handle on the wall's right edge makes the wall wider or narrower one bay at a time, and the width label and caption change with it.
3. On a phone the words come first, the model sits below them, a vertical swipe over it scrolls the page, and the handle still works with a finger.

## Requirements
1. **Background and layout.** Unchanged from the approved design: the whole opener is the drafting grid (fine 24 px lines, strong 120 px lines) and scrolls with the page; nothing is pinned. At 900 px and wider it is 860 px tall with the text block on the left, vertically centred in the 1320 px content column, and the model to the right of the text. Below 900 px it is one column: text, then the model.
2. **The header floats over the opener** (EP-Site-Shell ST-03, Requirement 7). The opener supplies the Cut Once banner logo top-left (about 150 px wide, alt "Cut Once", linking to `/`).
3. **Words (Robert's, unchanged).** Eyebrow "Woodworking plans, drawn to your numbers"; the only `h1` "Build it / to fit." (120 px wide, 72 px narrow); the three steps with a hairline above: `01` **Pick a plan** to start your build. · `02` **Adjust it** to your wall, ceiling and stock. · `03` **Download** the cut list, shopping list and steps.; an orange 52 px button "Plan your build" to `/plans` (HA-D5). The text comes before the model in the page's reading order.
4. **The model.** The first plan in the plans list, drawn from its default build by the generic viewer in hero mode. It assembles on load (posts grow, rails drop, totes slide in, as 0.3.0 does), then sways gently around a three-quarter front view. A sideways drag on the canvas turns it, and scrolling turns it a little, both kept within a range that keeps the front and the handle in view. The sway pauses while the handle is hovered, focused or dragged. Vertical swipes on a phone always scroll the page.
5. **Drag to resize (HA-D14).** An orange 44 px round handle sits on the right edge of the build, at mid-height, and follows that edge in 3D as the wall turns and resizes. It drives the plan's first number input in schema order (for the tote wall, Bays, 1 to 8), using that input's min, max, step and label from the plan description; no input key is written in the page. Dragging it sideways changes the value one step per bay width on screen. Each new value asks the shared data service for that build (one request per value, never repeated for a value it already holds; a newer answer always wins) and the model morphs to it as 0.3.0 does (EP-Model-Viewer ST-07). Other inputs stay at their defaults.
6. **Keyboard.** The handle is a slider: `role="slider"`, label from the input ("Bays"), `aria-valuemin`/`max`/`now` from the schema, and `aria-valuetext` such as "4 bays, 91 1/2 in wide" (value, the label in lower case, and the engine's width text). Arrow keys step one, Page Up and Page Down step two, Home and End jump to the min and max. A short hint line under the model says what to do: "Drag the orange handle, or use the arrow keys, to change the width."
7. **Numbers come from the engine.** An orange floor dimension line with 45° ticks runs along the front of the wall, with its width label from the engine's extent text (default build: 91 1/2 in). The caption under the model, in mono, reads "Fig. 1  <plan name>, <width text> wide" and changes with the build. The canvas label reads "3D model of the <plan name>, <width text> wide. Drag to turn it." No number is typed into the page.
8. **Framing.** The camera frames the build in the space to the right of the text on wide screens, and backs off smoothly as the build grows, so the widest build (8 bays, 181 1/2 in for the tote wall) still fits with its handle in view.
9. **Only live plans are ever configured** (HA-D12). If the list is empty or the build can't be drawn, the model area shows "The model is taking a break. Try again in a moment." (MV-D5), the handle is hidden and the button still works.
10. **No 3D available.** If WebGL can't start or is lost, the model area shows the engine's front drawing of the default build (EP-Drawings ST-01) and the line "This browser can't show the 3D model, so here is a drawing of the default size." The handle is hidden.
11. **Reduced motion.** The build appears finished, with no assembly, no sway and no scroll-turning. The handle and keyboard still resize it, with the change shown at once.
12. **Performance.** The opener's render loop pauses while the canvas is off screen or the tab is hidden and resumes where it left off. Leaving the page frees every 3D object, the renderer and all listeners.
13. **Retired:** the 0.3.0 example-build cycling every 6 seconds (EP-Model-Viewer ST-08 on Home) and its tests. The showcase presets (EP-Plan-Engine CR-10) stay in the engine; Home just stops using them.
14. Page tab title "Woodworking Plans, Drawn to Your Numbers · Cut Once". Not in this story: anything below the opener (ST-05, ST-06); the "Watch it build" button, which EP-Model-Viewer CR-16 adds in 0.5.

## Assumptions
- EP-Plan-Engine/CR-24 is merged: the plans list holds only live plans.
- The generic viewer can report where the right edge of the build sits on screen, or this story adds that to it.

## Acceptance criteria
1. **ST-04.AC1** Given the default-build fixture (TW-GC-01), when `/` loads, then the `h1` reads "Build it to fit.", the hero viewer receives exactly the fixture's parts, the width label shows the engine's width text for 91.5 in, and the caption reads "Fig. 1  Tote storage wall, " then that same width text and "wide".
2. **ST-04.AC2** Given the page, then the eyebrow and the three step lines read exactly as above and the button "Plan your build" links to `/plans`.
3. **ST-04.AC3** Given the handle focused, when the Right arrow is pressed, then one configure request is made with bays 5, the slider's `aria-valuenow` becomes 5 and its value text and the caption show the new build's width; End then Home move it to 8 and 1 with the same checks; a value already fetched makes no second request.
4. **ST-04.AC4** Given a pointer drag on the handle of two bay widths to the left, then the value drops by two and the model shows that build; a sideways drag on the canvas (not the handle) turns the model and changes no value.
5. **ST-04.AC5** Given two quick changes whose answers return out of order, then the model ends on the later value.
6. **ST-04.AC6** Given the plans list empty, or the configure call failing, then the quiet message shows, the handle is absent and no unhandled error reaches the console.
7. **ST-04.AC7** Given WebGL unavailable, then the front drawing and its line show and the handle is absent; given reduced motion, then the model is finished and still, and the handle still changes the build.
8. **ST-04.AC8** Given the page, then no element is a plan switcher, arrow, dot or "01 / 03" caption, nothing cycles builds, and no element inside the opener is fixed or sticky.
9. **ST-04.AC9** At 375 × 812 with touch the order is text then model; a vertical swipe starting on the model scrolls the page; a finger drag on the handle changes the build; the handle is at least 44 px; at 1280 × 800 the model sits right of the text and the 8-bay build fits with its handle visible; no sideways scroll at 360 or 375 px; the console is clean.
10. **ST-04.AC10** Phone: the model is drawn within 3 s of the page opening on UAT (Robert's own phone check, recorded in the release record).

## Questions
1. Should the "Plan your build" button carry the size the visitor dragged to (for example straight to the tote wall plan at 6 bays)? The design and HA-D5 send it to `/plans`; this story keeps that.

## Implementation notes
**Built.** The opener is the revised design's drafting grid: words and button left, the first live plan's default build right, an orange slider handle on the build's right edge. All in `web/`.
- `pages/home/home.ts|html|css`: the page reads the plans list and the plan's description through the shared service, takes the first live plan and its first number input in schema order (`type === 'number'`), and drives it from the handle. No plan name or input key is in the code. The 0.3.0 switcher, cycling, "in the shop" card and `COMING` stand-ins are deleted; the lower sections (shop strip, Built with C1X, About) are untouched (ST-05, ST-06).
- `core/plans.service.ts`: new `buildWith(id, inputs)`. It keeps each distinct set of inputs once per page load (the call is not cancelled when the page stops listening, so a value asked twice is one request). `defaultBuild` now goes through it. The value that equals the default build's own is answered from the default build, so 4, 5, 4 never re-asks.
- `viewer/` (generic, still plan-free): hero mode now sways around the three-quarter front view (±0.25 rad) instead of spinning, and drag plus scroll-turning are clamped to ±0.6 rad together, so the front and the handle stay in view; scroll-turning is off under reduced motion. New: a `paused` input (holds the sway), `#follow` content that the scene keeps on the build's right edge at mid-height (front face, from the extent), `edge()` (that point and the build's width on screen, for the drag), a public `cannotDraw`, and WebGL context loss reported as the same state. The scene also skips drawing while the tab is hidden.
- `app.ts|html`: the header floats on Home (`[floating]` from the route; the address the page opened on sets it before the first navigation ends, so a deep link doesn't flash). Home supplies its own logo (150 px, `alt="Cut Once"`, links to `/`). Route title is now "Woodworking Plans, Drawn to Your Numbers · Cut Once".

**Left open by the story, decided here.**
- The model's canvas sits in the space right of the text (its own box), so the camera frames the build there with no sideways offset; the old 48 in `offsetX` is no longer used by Home. A phone shows text, then the model full width (360 px), then the caption and hint.
- A drag counts one step per bay width of the build on screen, measured when the drag starts (so the count doesn't wobble as the model morphs), never less than 24 px per step (a build turned nearly edge-on can't make it jumpy). Drag right = wider.
- `aria-valuenow` and the value text follow the build on screen (the engine's answer), while the keys step from the value last asked for, so quick key presses add up. The value text says inches ("4 bays, 91 1/2 in wide"): the engine's `91 1/2"` with the mark read as "in".
- If a later value fails or comes back invalid, the build on screen stays and the handle goes back to its value (the story's quiet message is for the default build). If the plan's description fails, the model still shows, without a handle.
- No-3D fallback uses the plan's `front` view (else its first view) with `app-plan-drawing` at up to 560 px.
- The caption's two spaces after "Fig. 1" come from a string in the component, because the template compiler collapses repeated spaces.

**Not done / to know.**
- **AC10** (drawn within 3 s on Robert's phone in UAT) is his own check, to be recorded in the release record.
- There is no recorded 8-bay answer in `web/src/testing/fixtures/` and I stayed out of the back-end fixture test. The browser tests answer other bay counts with the recorded default build's own parts and an extent and width text made for that many bays, so they prove the page's framing, handle and wiring, not the real 8-bay geometry. A recorded 8-bay fixture (back-end `ToteWallFixtureTests`) would be a small follow-up.
- Pausing the sway while the handle is used is proved at the wiring (the viewer's `paused` input follows hover, focus and drag, in `home.spec.ts`); a picture-based test of it was flaky on software WebGL, so none was kept.
- `e2e/site-header.spec.ts`: three tests measured the header on `/` with its logo; Home now floats it, so they put it back in the page first (`sitInPage`).
- `e2e/home-showcase.spec.ts` and the old `home.spec.ts` ST-03/ST-08 tests are replaced by the new `e2e/home.spec.ts` (Requirement 13).

**Tests.** `web/src/app/pages/home/home.spec.ts` (unit, requests and values): AC1 (h1, parts, width label, caption, canvas label, hint), AC2, AC3 (slider attributes, Right, End/Home/Page keys, no second request, limits), AC4 (drag left two bay widths, drag right, small drag, pause wiring), AC5 (out-of-order answers), AC6 (empty list, failing call, later failure, description failure), AC8 (no switcher, nothing cycles). `web/src/app/app.spec.ts` (header floats on Home only). `web/e2e/home.spec.ts` (both sizes): AC1, AC3 keyboard, AC4 mouse drag and canvas drag, AC6, AC7 (no WebGL; reduced motion), AC8 (nothing fixed or sticky, nothing cycles), AC9 (phone order, no sideways scroll at 375 and 360, 44 px handle on screen, vertical swipe scrolls, finger drag on the handle; desktop model right of the words and the widest build's handle in view).

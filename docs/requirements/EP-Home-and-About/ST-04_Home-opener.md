# ST-04: Home opener: "Build it to fit."

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Story (reworks what EP-Model-Viewer ST-03 and ST-08 built on the home page) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | EP-Site-Shell header (needs its see-through-over-the-opener look) and tokens |
| Design refs | Canvas boards `Home`, `HomePhone` (opener); HA-D1, HA-D5; MV-D2, MV-D5, MV-D10, MV-D12, MV-D13 |

## Intent
To open the site with a spinning model of a real build, one sentence of what C1X does and one button, so the user can see what they would be making and start straight away, because the first screen decides whether a visitor stays.

## Definition of done
This story is complete when the home page's first screen is the finished design's drafting-grid opener, showing the real tote wall turning on its own, and the old plan switcher is gone.

## Verified when
1. `/` opens on a grid background with "Build it to fit.", the three steps and an orange "Plan your build" button on the left, and the tote wall assembling and turning to the right of centre.
2. The model changes build every 6 seconds as before; there is no switcher, no arrows, no dots and no caption under it.
3. On a phone the words come first, the model sits below them at 360 px tall, and a vertical swipe over it scrolls the page.

## Requirements
1. **Background and layout.** The whole opener is the drafting grid (fine 24 px lines, strong 120 px lines) and scrolls with the page: nothing is pinned. At 900 px and wider it is 860 px tall with the text block on the left, vertically centred in the 1320 px content column, and the model across the whole opener, shifted right of centre (the viewer's existing offset). Below 900 px it is one column: text, then the model at 360 px tall.
2. **The header floats over the opener** (EP-Site-Shell ST-03, Requirement 7): it has no background and no logo, and its link bar and button sit top-right. The opener supplies the Cut Once banner logo itself, top-left (about 150 px wide, linking to `/`). This story only places the page under the floating header.
3. **Text.** Eyebrow "Woodworking plans, sized to you"; the only `h1` "Build it / to fit." (120 px wide, 72 px narrow); the three steps with a hairline above: `01` **Pick a plan** to start your build. · `02` **Adjust it** to your wall, ceiling and stock. · `03` **Download** the cut list, shopping list and steps.; an orange 52 px button "Plan your build" that goes to `/plans` (HA-D5).
4. **The model.** The first live plan in the plans list, drawn from its default build (MV-D2) by the generic viewer in hero mode: it assembles on load (posts grow, rails drop, totes slide in), turns on its own, turns with a sideways drag, and also turns a little as the page scrolls. Vertical swipes on a phone always scroll the page (the canvas lets vertical gestures through). The opener needs the plans list before it can ask for the default build, so it makes two calls in a row; both go through the shared data service (ST-01 Requirement 4), so the cards and FIG_01 add no third call.
5. **Kept from 0.3.0:** the example builds every 6 seconds (EP-Model-Viewer ST-08), morphing and re-centring (ST-07), pausing while hidden or scrolled out of view, one build and no cycling under reduced motion, and the quiet "The model is taking a break. Try again in a moment." when the plan can't be drawn (MV-D5). Reduced motion also means no auto-turning and no scroll-turning: the model appears finished and still.
6. **Retired:** the plan switcher (arrows, dots), its "01 / 03 · …" caption, the "in the shop" card inside the opener, and the old "Configure the tote wall" button. Their tests are replaced by this story's tests. If no plan is live, the model area shows the quiet message and the button still works.
7. **Only a live plan is ever configured here**; plans in the shop are not requested.
8. Page tab title stays "C1X". Not in this story: anything below the opener (ST-05, ST-06).

## Assumptions
- EP-Model-Viewer ST-03 and ST-08 are live in 0.3.0 (they are: REL-0.3.0 is Released).
- The shell's header can sit transparent over a page's first section.

## Acceptance criteria
1. **ST-04.AC1** Given the default-build fixture (TW-GC-01), when `/` loads, then the hero viewer receives exactly the fixture's parts, and the `h1` reads "Build it to fit.".
2. **ST-04.AC2** Given the page, then the three step lines read exactly as above and the button "Plan your build" links to `/plans`.
3. **ST-04.AC3** Given the page, then no element is a plan switcher, arrow, dot or "01 / 03" caption, and no element is fixed or sticky inside the opener.
4. **ST-04.AC4** The ST-08 cycling tests still pass unchanged apart from removing the caption checks; with the plans list holding only a coming plan, the quiet message shows and no configure call is made.
5. **ST-04.AC5** Given reduced motion, then the model is still, finished and not turning on scroll.
6. **ST-04.AC6** At 375 × 812 with touch the order is text, then a 360 px model; a vertical swipe starting on the model scrolls the page; a sideways drag turns the model; at 1280 × 800 the model sits right of centre; no sideways scroll at 360 or 375 px; the console is clean.
7. **ST-04.AC7** Phone: the model is drawn within 3 s of the page opening on UAT (Robert's own phone check, recorded in the release record).

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
(filled in by the build agent)

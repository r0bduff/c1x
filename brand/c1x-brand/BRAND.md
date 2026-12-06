# C1X

**C1X** is the short name used on the site, in copy, the tab title, the favicon and the URL (c1x.duffhome.net). **Cut Once** is the long form, and the saw-blade logo is the brand mark. The name is the old shop rule, measure twice, cut once, and a nod to the M2X, the boat C1X is the tender to.

## What the site does

C1X is a woodworking plan configurator. Someone picks a plan (the first is a wall of shelving for 27-gallon storage totes), adjusts it to fit their space (number of bays, rows, gaps, and so on, each within set limits) and watches a live 3D model update as they go. When it looks right, they download the cut list, shopping list and step-by-step instructions. PDF export comes later.

What the design has to carry:
- **One main screen per plan:** a parameter panel (number inputs with min/max, a few choices and toggles) beside a large 3D viewer of the boards.
- **Feedback as you type:** blocking errors (it can't be built this way) and advisory warnings (the top shelf is above reach).
- **Measurements everywhere:** fractions to the nearest 1/16 in. They're the content, not decoration.
- **Shareable configs:** every setting lives in the URL, so a link reproduces the exact build. There are no accounts.
- **Outputs:** cut list and shopping list tables, then numbered assembly steps.
- **A landing page:** large hero, a short animated spin of the 3D model on first load, and a plan picker that will grow past one plan.

It should feel original and made by a woodworker, not like a template.

## Brand in one line

Shop-floor confident, drafting-table precise. Bold where it introduces, exact where it measures.

## Voice

- Plain shop talk. "Rip two 2x4s to 2 1/2 in." not "Prepare your lumber components."
- Numbers are the content. Every dimension shows its unit, set in the `dimension` style.
- Short imperatives in instructions; one action per step.
- Confident, not cute. No puns on "saw", no exclamation marks in instructions.

## Colour

Orange leads. It replaces the old tape-measure yellow everywhere: logo letter tops, dimension lines, active controls.

| Token | Role |
| --- | --- |
| `orange` #F47A3C | Brand. Fills, lines, active state. Text on it is `on-orange` (black), never white. |
| `orange-ink` | Orange as words (links, active labels). |
| `blade` #232325 | The saw blade, dark hero bands. Warm charcoal, not true black. |
| `ink` | Text. True black on paper. |
| `paper` #FBFBF8 | Drafting white background. |
| `graphite` #55575B | Secondary text, drawing linework. |
| `pine` #C9A46A | The lumber in drawings and the 3D model. |
| `cut-red` #E8192C | Only the cut line and errors. |

**Rules**
- `orange` and `cut-red` sit close in lightness (1.7:1), so meaning never rides on hue alone. The cut line is always **dashed** red; dimension lines are **solid** orange with end ticks. Errors always pair red with an icon and a sentence in `error-ink`.
- No gradients, no shadows. Separate surfaces with the `hairline` border.
- Retired: tape yellow #FBC72B and the red logo outline.

## Type

- **Barlow Condensed** (display, 700–800, uppercase for heroes): echoes the blocky condensed wordmark without imitating it.
- **Barlow** (text): same skeleton, readable at 16px.
- **IBM Plex Mono** (dimensions): every measurement, so fractions and columns line up.

All three are Google Fonts; load Barlow Condensed 700/800, Barlow 400/600, IBM Plex Mono 500.

## Logo

**Cut Once saw-blade logo** is the brand mark, used in the site header, hero, About page, stickers and print. It's the original artwork simplified: red outline removed, letter tops now `orange`, blade now `blade` charcoal. The split letters, top half orange and bottom half slid out of line, are the idea: a board after one clean cut. Never re-align the halves.
- `cut-once-logo.svg` on light grounds; `cut-once-logo-on-dark.svg` adds a thin orange rim for dark grounds.
- Minimum width 120px. Below that, use the icon.
- Clear space: the height of the "C" on every side. Don't recolour, outline, shadow, or put it on orange.

**C1X icon** is for small sizes only: favicon, browser tab, app or home-screen icon, social avatar. It's "C1X" split the same way, on a square `blade` tile. Don't use it as the site's header logo. Files: `c1x-icon.svg` plus PNGs at 512, 180 (apple-touch-icon) and 32 (favicon).

"C1X" is still the short name in text and the URL; the saw blade is how it looks.

## Drawings and the 3D viewer

- Lumber faces `pine`, edges and linework `graphite` at 1px.
- Dimension lines `orange`, 1.5px, with 45° end ticks; the figure in `dimension` style above the line.
- The cut line: `cut-red`, 2px, dashed 8/4.
- Viewer background `surface-raised` with a `hairline` grid at 24px.

## Layout

Spacing runs 4, 8, 16, 24, 40, 64. Corners are square by default (`radius-0`); controls get a 2px eased edge. Heroes are large and flat: a `blade` band with the hero type in `paper`, orange used for one thing only.

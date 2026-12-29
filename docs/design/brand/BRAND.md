# C1X

**C1X** is the short name used on the site, in copy, the tab title, the favicon and the URL (www.cutonce.build). **Cut Once** is the long form, and the saw-blade logo is the brand mark. The name is the old shop rule, measure twice, cut once, and a nod to the M2X, the boat C1X is the tender to.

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

**Cut Once saw-blade logo** is the full brand mark, for places with room: the home-page hero, About page, stickers and print. It's also the logo for social accounts and marketing whenever possible: profile pictures, banners, posts and video end cards, on off-white `#FBFBF8` (Robert, 2026-12-29). It's the original artwork simplified: red outline removed, letter tops now `orange`, blade now `blade` charcoal. The split letters, top half orange and bottom half slid out of line, are the idea: a board after one clean cut. Never re-align the halves.
- `cut-once-logo.svg` on light grounds; `cut-once-logo-on-dark.svg` adds a thin orange rim for dark grounds.
- Minimum width 240px, except on social accounts and marketing pictures. Below that, use the banner logo.

**Cut Once banner logo** is the same split wordmark on one slanted charcoal slab, with no blade. It's the everyday mark: site header, nav, footer, configurator pages, and anywhere small or wide and short.
- `cut-once-banner.svg` on light grounds; `cut-once-banner-on-dark.svg` adds a thin orange rim for dark grounds.
- Minimum width 120px. Below that, use the icon.

For both: clear space is the height of the "C" on every side. Don't recolour, outline, shadow, or put it on orange. Don't use both on one screen.

**C1X banner logo** is the short form of the banner: "C1X" built in the same blocky, split, slanted letters on the same charcoal slab. Use it where "Cut Once" is too long: compact headers and mobile nav, video watermarks, merch, and anywhere the short name is the point.
- `c1x-banner.svg` on light grounds; `c1x-banner-on-dark.svg` adds a thin orange rim for dark grounds.
- Minimum width 64px, except as the site icon (below). Don't pair it with a Cut Once logo on the same screen.

**Tab and home-screen icon** is the C1X banner logo, whole: on a transparent square for browser tabs (the on-dark version when the browser is dark), on an off-white `#FBFBF8` square for phone home screens and the 512px icon. Don't crop it to the letters or put it on a charcoal tile. Files in `favicon/`: `favicon.svg`, `favicon-32.png`, `favicon.ico`, `apple-touch-icon.png` (180), `icon-512.png`. (Replaced the old "C1X on a charcoal tile" icon, Robert, 2026-12-08.)

"C1X" is still the short name in text and the URL; the Cut Once logos are how it looks.

## Drawings and the 3D viewer

- Lumber faces `pine`, edges and linework `graphite` at 1px.
- Dimension lines `orange`, 1.5px, with 45° end ticks; the figure in `dimension` style above the line.
- The cut line: `cut-red`, 2px, dashed 8/4.
- Viewer background `surface-raised` with a `hairline` grid at 24px.

## Layout

Spacing runs 4, 8, 16, 24, 40, 64.

**Corners are generous; that's part of the character.** Buttons, the nav bar and chips are full pills (`radius-pill`). Big frames like the 3D viewer and the plan folder use `radius-lg` (32px); sheets inside a folder use `radius-md` (24px); folder tabs round only their top corners (`radius-tab`). Inputs stay at `radius-sm` (12px) so forms read crisp. Nothing is square except where a tab meets its folder.

Still flat: no shadows, no gradients. Separate surfaces with colour or a `hairline` border.

## Navigation and motion
- Header, desktop: the saw-blade Cut Once logo top-left (about 150px wide) and the main links top-right in a `paper-tint` pill bar (current page in `orange-ink` on a `paper` inner pill). Same header on every page. On the home page the link bar stays pinned as you scroll; on other pages it scrolls away with the header.
- Header, phones (under 900px wide): the same logo, plus a "Menu" pill top-right that opens a full-screen `paper` sheet with big numbered Barlow Condensed links and a full-width orange call to action.
- Home opener: the whole first screen is a drafting grid (fine lines every 24px, stronger every 120px, in `hairline` tones) with the 3D model floating right of centre and the title, the three steps and the call to action on the left. Under the model, round arrows and dots switch between plans. On scroll the grid stays put while a `paper` sheet with `radius-lg` top corners slides up over it, carrying the rest of the page: what you take to the shop, a slowly scrolling strip of builds people have shared, and an About section with a tip card.
- Plans live in folders: a `blade` folder holding a `paper` sheet, with a row of rounded-top tabs above it. The open plan's tab is `blade` (it joins the folder), coming plans are `graphite`, and "+ Suggest a plan" is `orange`; tab text is `paper` except on orange. `pine` is only for lumber in drawings and the 3D model, never large fields.
- The 3D model assembles itself on load and turns slowly. On the home page you can drag it (mouse or finger) and scrolling adds spin; in the configurator it turns by drag and the view buttons. Respect reduced motion (no spin, no assembly).
- The footer uses the C1X banner logo, so the saw blade isn't repeated on one page.

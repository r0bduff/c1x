# CR-11: Tab and home-screen icon from the C1X banner

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ M0 walking skeleton's favicon; it was built before stories existed, so there is no story to name) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.3.0 |
| Depends on | none |
| Design refs | [decisions.md](decisions.md) MV-D16; `docs/design/brand/BRAND.md` "Logo" (C1X banner logo, C1X icon); `docs/design/brand/logos/c1x-banner.svg`, `c1x-banner-on-dark.svg` |

## Intent
To show the C1X banner logo as the site's icon in browser tabs, bookmarks and phone home screens, so the user sees the same mark as in the site's footer wherever C1X appears, because Robert doesn't like the old icon ("C1X" on a dark square) and wants the banner logo instead (2026-12-08).

## What changes
- **Before:** every icon (tab icon, its 32px fallback, the 180px phone home-screen icon and the 512px icon) is the "C1X icon": the letters on a square charcoal tile. `BRAND.md` says that icon is for favicons.
- **Now:** every icon is the **C1X banner logo** (the slanted charcoal slab with the split C1X letters), unchanged and whole, never cropped or redrawn (MV-D16):
  - **Tab icons** (SVG, 32px PNG, `favicon.ico`): the banner centred on a **transparent** square.
  - **Dark browsers:** the SVG tab icon shows the **on-dark** banner (the same art with its thin orange rim) when the browser is in dark mode.
  - **Phone home-screen icon (180px) and 512px icon:** the banner centred on an **off-white `#FBFBF8`** square (iOS fills transparent areas with black).
  - **New:** a `favicon.ico` at the site root, for old browsers and for tools that ask for `/favicon.ico` without reading the page.
- The old icon art is replaced (it stays in git history). The "C1X icon" is retired from the brand rules.

## Definition of done
This change is complete when a visitor on a phone or a desktop sees the C1X banner logo as the site's icon in the browser tab and when they add the site to their phone's home screen, and the brand docs say that is the rule.

## Verified when
1. Open UAT in a fresh private window on a desktop: the tab shows the slanted C1X slab, not the old dark square.
2. On a phone, the tab (Chrome) or address bar (Safari) shows the banner; "Add to Home Screen" on an iPhone gives the banner on an off-white tile.
3. Switch the desktop browser to dark mode: the tab icon gains a thin orange rim so it doesn't disappear into the dark tab bar.

## Requirements
1. **One source.** Every icon is made from `docs/design/brand/logos/c1x-banner.svg` (and `c1x-banner-on-dark.svg` for dark mode) without redrawing, cropping, recolouring or re-slanting the art. The banner keeps its proportions (about 4 wide to 3 tall), spans the full width of the square, and is centred top to bottom, so it stays as large as possible at 16px.
2. **Files**, served from the site root (the web app's `public/` folder), same names as today so nothing else that points at them breaks:

   | File | Size | Background | Contents |
   |---|---|---|---|
   | `favicon.svg` | square, scalable | transparent | banner; on-dark banner when the browser prefers dark |
   | `favicon-32.png` | 32×32 | transparent | banner |
   | `favicon.ico` | holds 16×16, 32×32 and 48×48 | transparent | banner (new file) |
   | `apple-touch-icon.png` | 180×180 | off-white `#FBFBF8` | banner |
   | `icon-512.png` | 512×512 | off-white `#FBFBF8` | banner |

3. **The page's links.** `index.html` links the SVG icon, the 32px PNG and the 180px home-screen icon as today, plus `favicon.ico`. Each link carries a version tag (`?v=2`) so browsers drop the cached old icon.
4. **Design folder in step.** `docs/design/brand/favicon/` holds the same five files as the site, so the design folder and the site never disagree. The design folder's README row for `brand/favicon/` lists `favicon.ico`.
5. **How the images are made is the agent's choice** (a script or a one-off conversion), but the PR body says how, so the icons can be made again from the banner if it changes.
6. Not in this change: a web app manifest (`icon-512.png` stays unlinked, as today), the header and footer logos, the `theme-color`, or the brand docs' wording (already updated, see Assumptions).

## Assumptions
- The brand docs (`BRAND.md`, `docs/design/README.md`, `CLAUDE.md`) are updated by the requirements PR that adds this change, so the agent doesn't edit their text.
- `c1x-banner.svg` and `c1x-banner-on-dark.svg` in `docs/design/brand/logos/` are the approved art (Robert, 2026-12-08).
- The site serves files in the web app's `public/` folder from the site root, as it does today.

## Acceptance criteria
1. **CR-11.AC1** Given the built site, when `/favicon.svg`, `/favicon-32.png`, `/favicon.ico`, `/apple-touch-icon.png` and `/icon-512.png` are requested, then each returns 200 with an image content type, and the PNGs are exactly 32×32, 180×180 and 512×512 and the ICO holds 16×16, 32×32 and 48×48 images (automated test).
2. **CR-11.AC2** Given the home page and `/tote-wall`, when the page loads at phone (375×812, touch) and desktop (1280×800) sizes, then the page has an SVG icon link, a 32×32 PNG icon link, a `favicon.ico` link and an apple-touch-icon link, each pointing at a file that loads, each with `?v=2` (automated browser test at both sizes, alongside EP-Model-Viewer ST-05's tests).
3. **CR-11.AC3** Given `favicon.svg`, when it is drawn with light preference and with dark preference, then the light drawing has no orange rim and the dark drawing has the orange rim of `c1x-banner-on-dark.svg`; in both the background outside the slab is transparent (screenshots of both in the PR).
4. **CR-11.AC4** Given the 32px PNG and the 16px image inside `favicon.ico`, when viewed at actual size, then the charcoal slab and the orange and off-white halves of "C1X" are recognisable, the corners outside the slab are transparent, and no old dark-square tile remains (enlarged screenshots in the PR).
5. **CR-11.AC5** Given `apple-touch-icon.png` and `icon-512.png`, then the square is off-white `#FBFBF8` edge to edge with the banner centred, and no pixel is transparent (automated test reads a corner pixel and the alpha channel).
6. **CR-11.AC6** Given `docs/design/brand/favicon/`, then it holds the same five files, byte for byte, as the site's `public/` folder (automated test or a check in the PR).
7. **CR-11.AC7** Given UAT after merge, when Robert opens it in a fresh private window on a desktop and on a phone, then the tab shows the C1X banner, and on an iPhone "Add to Home Screen" shows the banner on off-white (Robert, in UAT).

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
**Built.** `web/scripts/make-favicons.mjs` makes all five icons from the two banner files and writes them to `web/public/` and `docs/design/brand/favicon/` (run `node web/scripts/make-favicons.mjs` if the banner changes). `index.html` links the SVG, 32px PNG, `favicon.ico` and apple-touch icon, each with `?v=2`.

**How the icons are made (requirement 5).**
- `favicon.svg` is `c1x-banner.svg` as is, with its viewBox widened top and bottom into a square (same width, banner centred). A `prefers-color-scheme: dark` rule gives the slab the stroke attributes read from `c1x-banner-on-dark.svg` (orange, 3 wide, mitred), so the dark version is the on-dark art. The script stops if either banner file changes shape so the regexes no longer match.
- The PNGs are that square SVG drawn by Playwright's Chromium at each size (light mode): transparent for 32px and the ICO's 16/32/48, on `#FBFBF8` for 180 and 512.
- `favicon.ico` packs the 16, 32 and 48px PNGs into one ICO (PNG-in-ICO, written by the script, no new package).

**Decisions the story left open.**
- Link order is ICO, 32px PNG, then SVG: Firefox uses the last icon link and Chrome prefers an SVG, so both show the SVG (and its dark-mode rim). Not checked in a real Firefox; worth a look in UAT dark mode.
- The test server (`e2e/fixtures.ts`) now sends `.ico` as `image/x-icon`, the type ASP.NET's static files send live; Playwright's own guess was `application/octet-stream`.

**Not done.** AC7 is Robert's in UAT. The test browser refuses a fetch of a bare `/favicon.ico` (a Chromium quirk), so the file checks fetch `/favicon.ico?v=2`, the URL the page links, and AC1 also checks the built site has `favicon.ico` at its root. The review's UAT smoke check can confirm the bare path on the live server.

**Tests** (`web/e2e/favicon.spec.ts`):
- AC1 `CR11_AC1 each icon loads as an image at its exact size` (reads the PNG headers and the ICO directory).
- AC2 `CR11_AC2 / …` and `CR11_AC2 /tote-wall …`, at phone and desktop.
- AC3 `CR11_AC3 favicon.svg gains the orange rim only in dark mode, on a transparent square`, plus screenshots `favicon-svg-light/dark.png`.
- AC4 `CR11_AC4 the 32px PNG and the 16px ICO image have transparent corners`, plus 8× screenshots.
- AC5 `CR11_AC5 home-screen and 512px icons are off-white edge to edge, no transparency`.
- AC6 `CR11_AC6 the design folder holds the same five icons as the site` (byte for byte).
- File checks (AC1, 3–6) run once, on desktop; they don't depend on screen size.

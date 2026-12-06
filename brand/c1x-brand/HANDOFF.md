# C1X brand handoff (for the front-end agent)

Apply the C1X brand to the Angular app in `web/`. Read `BRAND.md` first: it covers voice, colour rules, logo usage, drawing and 3D-viewer styling, and layout.

## Files
| File | Use |
| --- | --- |
| `BRAND.md` | The brand guide. Source of the rules below. |
| `c1x-tokens.css` | CSS custom properties (colours with light and dark themes, spacing, radius, font stacks), Google Fonts import, `.type-*` classes. |
| `tokens.json` | The same tokens as data, with a usage note on each (e.g. for three.js materials). |
| `logos/cut-once-logo.svg` | Brand mark on light grounds (site header, hero). |
| `logos/cut-once-logo-on-dark.svg` | Brand mark on dark grounds. |
| `favicon/*` | `favicon.svg`, `favicon-32.png`, `apple-touch-icon.png` (180), `icon-512.png` (web manifest). |

## Suggested placement
- `c1x-tokens.css` → `web/src/styles/c1x-tokens.css`, imported first in `styles.css` (or `angular.json` styles array).
- `logos/` → `web/public/brand/` (or `src/assets/brand/` on older Angular layouts).
- `favicon/` → `web/public/`; link them in `index.html`:
  `<link rel="icon" href="favicon.svg" type="image/svg+xml">`, `<link rel="icon" href="favicon-32.png" sizes="32x32">`, `<link rel="apple-touch-icon" href="apple-touch-icon.png">`.
- Tab title: `C1X`; page titles `<Plan> · C1X`.

## Non-negotiables
- Use the tokens (`var(--orange)`), never hard-coded hex values.
- Text on an orange fill is `--on-orange` (black), never white. Orange text uses `--orange-ink`.
- `--cut-red` is only for the cut line (always dashed) and errors (always with an icon and words).
- `--pine` is for lumber in drawings and the 3D model; `--graphite` is for linework.
- Every measurement uses `.type-dimension` (IBM Plex Mono, tabular figures), fractions to 1/16 in.
- Flat: no gradients, no drop shadows. Separate surfaces with a 1px `--hairline` border. Square corners by default; controls get `--radius-2`.
- The saw-blade logo is the header mark. The C1X icon is only for the favicon and small icons.
- It should look original and made by a woodworker, not like a stock template.

# C1X design handoff

Approved brand and screen designs for the C1X front end. Unzip into the repo at `docs/design/`.

## Read in this order
1. `brand/BRAND.md`: voice, colours, type, logos, corners, navigation and motion rules.
2. `SPEC.md`: every screen and behaviour to build (header, phone menu, home, 3D viewer, configurator).
3. `mockups/`: the approved designs as HTML, the source of truth for spacing, sizes and copy (see "Reading the mockups" in SPEC.md).
4. `reference/parts-viewer.js`: a working three.js viewer to port into an Angular component.

## Files
| Path | Use |
| --- | --- |
| `brand/c1x-tokens.css` | All tokens as CSS custom properties, the Google Fonts import and `.type-*` classes. Goes in `web/src/styles/` and is imported first. |
| `brand/tokens.json` | The same tokens as data, each with a usage note (handy for three.js materials). |
| `brand/logos/` | `cut-once-logo*` (saw blade: home hero), `cut-once-banner*` (header mark), `c1x-banner*` (short form). `-on-dark` versions for dark grounds. |
| `brand/favicon/` | `favicon.svg`, `favicon-32.png`, `apple-touch-icon.png` (180), `icon-512.png` (web manifest). Goes in `web/public/`. |

## How to build it (fits the CLAUDE.md workflow)
- **M0 placeholder:** tokens, fonts, favicon and the header only.
- **M3 UI:** the home page, the shared `PartsViewerComponent`, and the configurator wired to the configure endpoint. The viewer draws the API's Part list; never hard-code plan geometry in the front end.
- Say where each file goes and why before writing it, and walk Robert through each change, per CLAUDE.md.

## Update CLAUDE.md
Its brand line still describes the old yellow and red logo. Replace it with:

> **Brand:** see `docs/design/` (start with `README.md`). Short name C1X; saw-blade "Cut Once" logo for the hero, banner logo for the header, C1X icon for the favicon. Orange #F47A3C on off-white #FBFBF8, pill-rounded controls. Always use the tokens in `docs/design/brand/c1x-tokens.css`.

# C1X design handoff

Approved brand and screen designs for the C1X front end. Unzip into the repo at `docs/design/`, replacing any earlier handoff there.

## Read in this order
0. **Newest:** the ink look (EP-Site-Shell SS-D27), in `web/src/styles/ink.css`, on every page but the plan and build pages. The older look below still applies to those.
0. **Newer than everything below:** `system/DESIGN-SYSTEM.md` (the design system, approved 2026-12-14) and `revised/` (the revised page boards that 0.5.0 builds). Where they differ from the files below, they win.
1. `brand/BRAND.md`: voice, colours, type, logos, corners, navigation and motion.
2. `SPEC.md`: the header, the three screens (Home, Configurator, Show us your build) and the 3D viewer.
3. `mockups/`: the approved designs as HTML, the source of truth for spacing, sizes and copy (see "Reading the mockups" in SPEC.md).
4. `reference/parts-viewer.js`: a working three.js viewer to port into an Angular component.

## Files
| Path | Use |
| --- | --- |
| `brand/c1x-tokens.css` | Every token as a CSS custom property, plus the Google Fonts import and `.type-*` classes. Goes in `web/src/styles/` and is imported first. |
| `brand/tokens.json` | The same tokens as data, each with a usage note (handy for three.js materials). |
| `brand/logos/` | `cut-once-logo*` (saw blade: site header), `c1x-banner*` (footer), `cut-once-banner*` (spare). `-on-dark` versions for dark grounds. |
| `brand/favicon/` | `favicon.svg`, `favicon-32.png`, `favicon.ico`, `apple-touch-icon.png` (180), `icon-512.png`, all made from the C1X banner logo (EP-Model-Viewer/CR-11). Goes in `web/public/`. |
| `mockups/home.mockup.html` | Home: grid opener with the plan switcher, "What you take to the shop", the "Built with C1X" strip, About with the tip card, the footer, the header and the phone menu. |
| `mockups/configurator.mockup.html` | The open plan folder: settings, the 3D view, outputs. |
| `mockups/share-your-build.mockup.html` | The "Show us your build" page, its other screens, and the offer around the site. Open it in a browser and click through. |

## How to build it (fits the CLAUDE.md workflow)
- **M0 placeholder:** tokens, fonts, favicon and the site header.
- **M3 UI:** the home page, the shared `PartsViewerComponent`, and the configurator wired to the configure endpoint. The viewer draws the API's Part list; never hard-code plan geometry in the front end.
- **Later:** the share form (a static form plus an email hand-off is enough to start), then the "Built with C1X" strip once there are approved builds, and the tip link once Robert has an account.
- Say where each file goes and why before writing it, and walk Robert through each change, per CLAUDE.md.

## Update CLAUDE.md
If its brand line still describes the old yellow and red logo, replace it with:

> **Brand:** see `docs/design/` (start with `README.md`). Short name C1X; saw-blade "Cut Once" logo top-left in the site header, C1X banner in the footer and as the favicon. Orange #F47A3C on off-white #FBFBF8, charcoal plan folders, pill-rounded controls, a drafting-grid home opener. Always use the tokens in `docs/design/brand/c1x-tokens.css`.

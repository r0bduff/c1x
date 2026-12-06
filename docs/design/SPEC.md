# C1X front-end design spec

What to build in `web/` (Angular). Visual rules (colours, type, radius, logos) are in `brand/BRAND.md` and `brand/c1x-tokens.css`; this file covers screens and behaviour. `mockups/` holds the approved designs as HTML (see "Reading the mockups").

## Global

- **Tokens only.** Import `brand/c1x-tokens.css` first; use `var(--…)`, never hex values. Rounded is the house style: pill buttons (`--radius-pill`), 32px frames (`--radius-lg`), 24px inner sheets (`--radius-md`), 12px inputs (`--radius-sm`), rounded-top tabs (`--radius-tab`). Flat: no shadows, no gradients.
- **Breakpoint:** one, at **900px** container width. Wide = desktop layout; narrow = phone layout.
- **Motion:** honour `prefers-reduced-motion` everywhere (no spin, no assembly, no slide; swap for instant or a fade).
- **Accessibility:** real `<button>` / `<a>` / `<label>`, 44px minimum touch targets, text contrast 4.5:1 (the token usage notes list the safe pairs). Text on orange is black (`--on-orange`), never white.

## Header (all pages)

Wide:
- Left: "C1X" (Barlow Condensed 800, 26px) linking home, then the main links (Home, Plans, How it works, About) inside a `--paper-tint` pill bar. The current page shows as `--orange-ink` text on a `--paper` inner pill.
- Right: one orange pill call to action, "Configure a plan".
- **Hide on scroll:** past ~80px of scroll, the logo and link bar fade out and slide up ~24px (240ms); the call to action stays pinned top-right. Scrolling back near the top brings them back. The header has no background bar.

Narrow (phones):
- "C1X", a short orange pill "Configure", and a 48px round menu button (`--paper-tint`).
- **Menu:** full-screen `--paper` sheet. Top row: "C1X" and a round close button. Links numbered 01–04 in `--orange-ink` mono, labels Barlow Condensed 800, 36px, uppercase, hairline between rows. Bottom: full-width orange pill "Configure a plan" and "Free. No account." Tapping a link closes the sheet. Trap focus, close on Escape, lock page scroll (Angular CDK Overlay + FocusTrap).

## Home (`/`)

Order on phones: hero → steps → 3D model → "What you take to the shop". Desktop: hero and steps on the left, model on the right, the "take to the shop" section full width below.

1. **Hero (left column):** saw-blade "Cut Once" logo (max 440px wide), H1 "PLANS SIZED TO YOUR SPACE" (Barlow Condensed 800, 64px, uppercase, centred, max 406px wide), lead paragraph (20/30), then three numbered steps (01 Pick a plan / 02 Adjust it / 03 Download) with mono orange numbers. Step 01's copy still says "from the folders": update it, since the home page no longer shows folders.
2. **Featured model (right column):** label "MOST BUILT" (orange-ink) and "Plan 01" (mono). Below it, a white frame with `--radius-lg` corners and a hairline border, aspect 5:4 (max 640px tall), holding the live 3D viewer in `mode: 'scroll'`. The whole frame links to the configurator. Overlays: "SCROLL TO TURN IT" label top-left; orange pill "Configure it →" bottom-right. Under the frame: H2 "Tote storage wall", a mono stats line (114 in wide · 5 bays × 5 rows · 25 totes), and a black pill "Open this plan".
   - Desktop: the model column stays pinned (`position: sticky; top: 96px`) while the page scrolls. Phones: not sticky.
3. **What you take to the shop:** full-width section. Orange-ink eyebrow "EVERY PLAN COMES WITH", H2 uppercase 56px, then four items in an auto-fit grid (min 240px): Cut list, Shopping list, Build steps, Share link, each with a hairline top border, orange mono letter (A–D), Barlow Condensed 28px title and a graphite description.

## 3D viewer (shared component)

`reference/parts-viewer.js` is a working three.js reference: port it into one Angular component (for example `PartsViewerComponent` with `@Input() boxes`, `@Input() mode`). Key behaviour:
- **Generic:** it draws boxes from the API's Part list via one adapter. No plan-specific code in the viewer (ADR 1).
- **Assembly on load (~2s):** uprights grow from the floor, rails drop in, totes slide in from the front, staggered.
- **Spin:** slow auto-rotation (0.18 rad/s). `scroll` mode adds rotation as the page scrolls. `drag` mode rotates by pointer drag and stops auto-spin after the first touch; `setView('iso' | 'front' | 'side')` drives the configurator's view buttons.
- **Look:** pine lumber with graphite edges, charcoal tote bodies with orange lids, an orange floor dimension line, a faint floor grid, transparent background.
- **Performance:** load three.js lazily (dynamic import when the viewer nears the viewport), pause rendering when off-screen (IntersectionObserver), cap pixel ratio at 2, dispose on destroy.
- The demo data in `demoToteWallBoxes()` is for design preview only. Rack depth, rail size after the rip and upright height are open requirements in `docs/requirements/tote-wall.md`.

## Configurator (`/tote-wall`, the open folder)

Layout approved as-is (see `mockups/configurator.mockup.html`).
- Header: banner logo ("Cut Once" on a charcoal slab) linking home, and an "All plans" link. (Bringing the home header pattern here is an open decision.)
- **Folder tabs:** a row of rounded-top tabs (`--radius-tab`), flush with the folder's left edge. Each tab takes its folder's colour: live plan `--pine` (black text), coming plans `--blade` (paper text), "+ Suggest a plan" `--orange`. The active tab is taller (52px against 44px) so it reads as attached.
- **Folder:** `--pine` body, `--radius-lg` corners except the top-left (square, where the tabs sit), 16px padding, holding a `--paper` sheet with `--radius-md` corners.
- **Sheet, left panel (max 360px):** H1 plan name; Bays and Rows steppers (−/value/+, 48px buttons, `--radius-sm` frame); Floor gap and Tote gap inputs; Tote select; an advisory warning box (triangle icon in `--orange-ink`, bold "Heads up:", the value in mono). Warnings are advisory and errors block, both from the API's validation messages (ADR 7).
- **Sheet, right panel:** pill toggle group 3D / Front / Side (active = black pill, paper text); a mono summary (114 in wide · 25 totes); the 3D viewer in a white frame with `--radius-lg` corners and a 16:10 aspect, `mode: 'drag'`, "DRAG TO TURN" label; then two columns: a "Rail heights" table (Row / Rail top, mono values) and "Take it to the shop": an orange pill "Download cut list", outlined pills "Shopping list" and "Build steps", and "Share this build" with the URL in mono and an outlined pill "Copy link".
- All values come from the configure endpoint; settings live in the URL query (ADR 6).

## Reading the mockups

`mockups/*.mockup.html` were exported from the design canvas. They are the source of truth for spacing, sizes and copy, written as inline-styled HTML. Ignore the design tool's own plumbing: the `<x-dc>`, `<helmet>`, `<sc-for>`, `<sc-if>` and `<dc-import>` tags, the `{{ … }}` holes, the `DCLogic` class and `/_blob/…` URLs (those are the logo and three.js files, which live in `brand/` and npm here). Hex values in them map one-to-one to tokens: use the tokens.

## Out of scope for now

Other plans (Workbench and Lumber Cart are placeholder names), the suggestion form backend, accounts, PDF export, dark theme screens.

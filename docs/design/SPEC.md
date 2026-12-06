# C1X front-end design spec

What to build in `web/` (Angular). Visual rules (colours, type, corners, logos) are in `brand/BRAND.md` and `brand/c1x-tokens.css`. This file covers screens and behaviour. `mockups/` holds the approved designs as HTML (see "Reading the mockups").

Three screens: **Home** (`/`), **Configurator** (`/tote-wall`), **Show us your build** (`/share`).

## Global

- **Tokens only.** Import `brand/c1x-tokens.css` first and use `var(--…)`, never hex values. Rounded is the house style: pill buttons and nav (`--radius-pill`), 32px frames (`--radius-lg`), 24px inner sheets (`--radius-md`), 12px inputs (`--radius-sm`), rounded-top tabs (`--radius-tab`). Flat: no shadows, no gradients.
- **Breakpoint:** one, at **900px** wide. Wide = desktop layout; narrow = phone layout.
- **Motion:** honour `prefers-reduced-motion` everywhere (no spin, no assembly, no slides).
- **Accessibility:** real `<button>` / `<a>` / `<label>`, 44px minimum touch targets, text contrast 4.5:1 (the token usage notes list the safe pairs). Text on orange is black (`--on-orange`), never white.

## Site header (every page)

- **Top-left:** the saw-blade Cut Once logo (`brand/logos/cut-once-logo.svg`), about 150px wide, linking home.
- **Desktop, top-right:** the main links in a `--paper-tint` pill bar with 4px inner padding: Home, Plans, How it works, Show us your build, About. 15px, weight 600, 40px tall links with 16px side padding. The current page shows as `--orange-ink` text on a `--paper` inner pill. There's no menu button on desktop. On the home page the bar is `position: fixed` and always visible; on the configurator and share pages it sits in the normal header and scrolls away with it.
- **Phones:** the same logo, and a "Menu ☰" pill top-right (`--paper-tint`, 48px tall). It opens a full-screen `--paper` sheet: the logo and a round close button at the top, then links numbered 01–04 in `--orange-ink` mono with Barlow Condensed 800 labels (40px, uppercase, hairline between rows), and a full-width orange pill "Configure a plan" with "Free. No account." at the bottom. Tapping a link closes it. Trap focus, close on Escape, and lock page scroll (Angular CDK Overlay + FocusTrap).
- Same header on every page; the configurator and share-form mockups show it in place.

## Home (`/`), see `mockups/home.mockup.html`

### 1. Grid opener (first screen)
- **Background:** a drafting grid over `--paper`. Fine lines every 24px (`#eceae4`), stronger lines every 120px (`--hairline`). Four layered 1px CSS line patterns are fine for this.
- **Desktop:** the opener is 860px tall and `position: sticky; top: 0`. The 3D viewer canvas fills it, transparent, with the model shifted right of centre (`setOffsetX(48)`). On the left, vertically centred and aligned to the 1320px content column:
  - Eyebrow "WOODWORKING PLANS, SIZED TO YOU" (`--orange-ink`, 13px uppercase label).
  - H1 "BUILD IT / TO FIT." (Barlow Condensed 800, 120px, line-height 0.9, uppercase, two lines).
  - The three steps, with a hairline above: `01` **Pick a plan** to start your build. / `02` **Adjust it** to your wall, ceiling and stock. / `03` **Download** the cut list, shopping list and steps. Mono orange-ink numbers, 17/26 text, the verb in bold.
  - An orange pill "Configure the tote wall" (52px). It changes with the plan switcher (below).
- **Plan switcher:** centred under the model (horizontally at about 50% + 120px, 84px above the opener's bottom edge): a 44px round `--paper-tint` "‹" button, three dots, a "›" button, and a live caption under them in mono ("01 / 03 · Tote wall"). Dots sit in 44px-tall hit areas. The current plan's dot is a 28px `--orange` bar; others are 10px dots (`--blade` for live plans, `--border-strong` for coming ones), with width and colour easing over 220ms. Arrows wrap around.
  - Picking a coming plan scales the model away and shows a dashed-border `--paper` card with 32px corners where it was: "IN THE SHOP" (orange-ink label), the plan name (Barlow Condensed 800, 44px, uppercase) and "Plan being drawn up now." The orange button becomes a dashed outline pill: "Workbench is in the shop."
  - In production the list comes from the plan catalogue API; each live plan shows its own demo model, and `aria-live` announces the caption.
- **Phones:** the opener isn't sticky. The text block comes first (H1 at 72px), then the model in a 360px-tall canvas below it, so it never sits under the words.

### 2. The sheet (everything after the opener)
- A `--paper` block with 32px top corners (`--radius-lg`) that overlaps the opener by 32px and slides up over the pinned grid as you scroll.
- **"What you take to the shop"** (this is the "how it works" section): orange-ink eyebrow "EVERY PLAN COMES WITH", H2 uppercase 56px (Barlow Condensed 800), then four items in an auto-fit grid (min 240px): A Cut list, B Shopping list, C Build steps, D Share link. Each has a hairline top border, an orange mono letter, a 28px Barlow Condensed title and a graphite 16/24 description. Copy is in the mockup.
- **"Built with C1X" strip:** orange-ink eyebrow "FROM YOUR SHOPS", H2 "BUILT WITH C1X", and a black pill "Show us your build" on the right of the heading. Below it, a full-width row of 280px build cards (white, hairline border, `--radius-lg`): a 4:3 photo, five `--orange` stars, the quote, and "[First name L.] · Tote Wall · 5 × 5" in mono. The row scrolls sideways on a loop (60s per cycle, list duplicated for a seamless loop with the copy `aria-hidden`), pauses on hover, and stays still under reduced motion.
  - The mockup cards are bracketed placeholders. In production they come only from approved "Show us your build" submissions: hide the strip until there are a few (or show one "Be the first" card), and never seed fake reviews.
- **About** (`id="about-c1x"`, the nav's About target): two columns.
  - Left: orange-ink eyebrow "ABOUT", H2 "MEASURE TWICE. / CUT ONCE.", then Robert's short story (copy in the mockup; Robert will finalise it) and a "[Your name]" sign-off.
  - Right: a `--blade` card with `--radius-lg` corners and 32px padding: an orange outline coffee-cup icon, "Free to use. Fueled by coffee." (Barlow Condensed 700, 32px, paper), one line of copy in `--hairline`, an orange pill "Buy me a coffee", and the tip link. The button stays in C1X colours, so it works with whichever tip service Robert picks (Buy Me a Coffee, Ko-fi, Stripe). The URL is config, not hard-coded.
- **Footer:** hairline top border; the C1X banner logo (`brand/logos/c1x-banner.svg`, 44px tall) on the left and an outlined pill "Show us your build" on the right.

## 3D viewer (shared component)

`reference/parts-viewer.js` is a working three.js reference: port it into one Angular component (for example `PartsViewerComponent` with `@Input() boxes` and `@Input() mode`).
- **Generic:** it draws boxes from the API's Part list through one adapter, with no plan-specific code in the viewer (ADR 1). Coordinates follow CLAUDE.md.
- **Assembly on load (~2 s):** uprights grow from the floor, rails drop in, totes slide in from the front, staggered.
- **`mode: 'hero'`** (home; `setOffsetX(48)` on desktop, 0 on phones): slow auto-spin (0.18 rad/s), scrolling adds spin, and dragging with a mouse or finger turns it. Auto-spin pauses while dragging and resumes 3 s after release. `touch-action: pan-y`, so vertical swipes still scroll the page. No 3D floor grid, since the page background is the grid.
- **`mode: 'drag'`** (configurator): auto-spin until the first drag, then it stays put. `setView('iso' | 'front' | 'side')` drives the view buttons. Shows a faint floor grid.
- **Look:** pine lumber with graphite edges, charcoal tote bodies with orange lids, an orange floor dimension line, transparent background.
- **Performance:** load three.js lazily (dynamic import), pause rendering off-screen (IntersectionObserver), cap pixel ratio at 2, dispose on destroy.
- `demoToteWallBoxes()` is design-preview data only. Rack depth, rail size after the rip and upright height are open requirements in `docs/requirements/tote-wall.md`.

## Configurator (`/tote-wall`), see `mockups/configurator.mockup.html`

Layout approved.
- **Folder tabs:** a row of rounded-top tabs (`--radius-tab`), flush with the folder's left edge. The open plan's tab is `--blade` with `--paper` text and is taller (52px against 44px) so it joins the folder; coming plans are `--graphite` with `--paper` text; "+ Suggest a plan" is `--orange` with black text. Workbench and Lumber Cart are placeholder names.
- **Folder:** `--blade` body, `--radius-lg` corners except the top-left (square, under the tabs), 16px padding, holding a `--paper` sheet with `--radius-md` corners.
- **Left panel (max 360px):** H1 plan name; Bays and Rows steppers (−/value/+, 48px buttons, `--radius-sm` frame); Floor gap and Tote gap inputs; Tote select; an advisory warning box (triangle icon in `--orange-ink`, bold "Heads up:", the value in mono). Advisory warnings and blocking errors both come from the API's validation messages (ADR 7).
- **Right panel:** a pill toggle group 3D / Front / Side (active = black pill with paper text); a mono summary (114 in wide · 25 totes); the viewer in a white `--radius-lg` frame at 16:10 in `mode: 'drag'`, with a "DRAG TO TURN" label; then two columns: "Rail heights" (Row / Rail top, mono values) and "Take it to the shop": an orange pill "Download cut list", outlined pills "Shopping list" and "Build steps", and "Share this build" with the URL in mono and an outlined pill "Copy link".
- All values come from the configure endpoint, and settings live in the URL query (ADR 6).

## Show us your build (`/share`), see `mockups/share-your-build.mockup.html`

- **Left column (max 480px):** eyebrow "BUILT ONE?", H1 "SHOW US YOUR BUILD" (64px), one paragraph, then a "How it will look" preview card: a white `--radius-lg` card with a 4:3 photo slot, star rating, the quote, and "[First name L.] · Tote Wall · 5 × 5" in mono. Below it: "Every submission is read before it goes up…"
- **Right column:** a `--blade` folder (same shape as the configurator's) with a `--blade` "Your build" tab in `--paper` text, holding the form on a `--paper` sheet:
  - Photos: a dashed `--radius-md` drop zone, up to 3 files (JPG, PNG or HEIC), and three preview slots.
  - Which plan (select, required) and Your build link (prefilled from the configurator's URL).
  - "How did it go?": a 5-star rating built as 5 buttons with `aria-pressed`, filled stars in `--orange`.
  - Tell us about it (textarea, required).
  - Name to show (first name and last initial, required) and Where you built it (optional).
  - Email (required, never shown) and Instagram or other handle (optional, for credit).
  - Consent on a `--paper-tint` panel: "I took these photos and they're mine to share." (required); "C1X can show my photos, name and review on this site and its social accounts. I can ask for them to come down at any time." (required); "Email me when new plans are ready." (optional).
  - An orange pill "Share my build".
- **Backend (not designed yet):** for launch, the form can simply email the submission to Robert for manual approval. Never publish anything automatically. Reviews and photos only go up once approved, and fake reviews are never seeded.

## Reading the mockups

`mockups/*.mockup.html` were exported from the design canvas. They're the source of truth for spacing, sizes and copy, written as inline-styled HTML. Ignore the design tool's own plumbing: the `<x-dc>`, `<helmet>`, `<sc-for>`, `<sc-if>` and `<dc-import>` tags, the `{{ … }}` holes, the `DCLogic` class, links ending `.dc.html` (they're the routes above), and `/_blob/…` URLs (the logos in `brand/` and the three.js npm package). Hex values in them map one-to-one to tokens; use the tokens.

## Out of scope for now

Other plans' geometry, the suggestion form backend, review moderation tooling, the tip-service account, accounts, PDF export, dark theme screens.

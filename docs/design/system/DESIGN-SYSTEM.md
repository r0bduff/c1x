---
name: c1x-design-system
description: The C1X (Cut Once) look and the rules for using it. Load this before you build, change or review any C1X screen, page, component, email, print sheet or 3D view, so new work uses the same colours, type, spacing, components and garage mode as the rest of the site.
---

# C1X design system

Load this before you touch C1X UI. It tells you which token to use, what each component looks like down to the pixel, when to use it and when not to, and how garage mode changes things. Run the checklist at the end before you hand work back.

**Status: the C1X standard. Approved by Robert, 2026-12-14** ("Design system seems good"), with the defaults in section 14 adopted. Build to it. Paid plans follow the product page then build page layout Robert picked on Dec 14 (§10). Items marked **Decided (Robert)** came from his earlier decisions.

**Verdict line.** When you review UI against this file, end with one line: `Design system: pass` or `Design system: N issues` followed by the list.

## When to use

- Any change to `web/` (Angular), the design canvases, the step player, print sheets, emails or 3D colours.
- Writing a front-end story: copy the relevant component rows into the story's acceptance criteria.
- Reviewing a PR or a design: check it against section 11.

Don't use it to decide *what* a page says or which features exist. That comes from stories Robert has approved ("We don't write stories until I have approved").

## 1. Where this comes from, and what wins

| Source | What it is | Weight |
|---|---|---|
| Robert's **"C1X site"** design artifact (his original canvas) | His designs. **Final: wins over `docs/design/` and the handoff zip** (Decided (Robert), Dec 11–12). Its embedded `ds/c1x/tokens.json` (square 0/2/4 px corners) is older than its boards: ignore it, and build pills and 32 px corners as the boards and the repo brand tokens do. | Wins |
| `docs/design/brand/` tokens and BRAND.md (= his Dec 6 "C1X" design system) | His palette, type, spacing, radius | Wins where the design artifact is silent |
| Decision records in `docs/requirements/` (SS-, HA-, PP-, MV- …) | Approved decisions | Win over both designs where they speak |
| **"C1X site, revised"** canvas (the design task's copy) | Proposed improvements: paid plan pages, step player, garage mode, store toggle | Used where Robert has approved it or it is plainly better; otherwise his original wins |
| Live site (`web/`, release 0.3.x) | What's built today | Shows drift only; never the standard |

Rule Robert set on Dec 14: **restore his original unless the change is clearly better.** If you can't tell, use his original and ask.

### 1.1 Decided by Robert (build these as written)

| Decision | When | Where it shows up here |
|---|---|---|
| The "C1X site" design artifact is final and wins over `docs/design/` and the handoff zip. Pills and 32 px corners; ignore its older square-corner tokens file. | Dec 11–12 | §1, §3.4 |
| Phones first: one breakpoint at 900 px, 44 px touch targets, no sideways scroll at 360 or 375 px, vertical swipes always scroll the page. | Dec 7 | Rule 9, §12, checklist 8 |
| Drawing style: dimensions orange 1.5 px with 45° end ticks and a `type-dimension` label on a paper gap; cut parts `--pine` with 1 px `--graphite` lines; reference parts (totes) dashed outlines, no fill; over-limit lines `--cut-red` with the word "over"; labels 12 px at every size. | Dec 11–12 | §9.2 |
| Header: Home, Plans (with menu), About, then the orange "Plan your build" button. Footer: C1X banner and tagline, "Buy me a coffee", Plans / Site / Legal columns, safety line. Phone menu opens under the header bar. | Dec 11–12 | §6 |
| Max height and max width only warn, never block (PP-D13, TW-D32, TW-D33). | Dec 12 | §7.2, §9.3 |
| Tip link: never a placeholder. Until the link exists, the button is replaced by the line "The tip jar opens soon." (HA-D8). | Dec 12 | §6, §8.1 |
| Payments: Stripe (Managed Payments). Any Lemon Squeezy wording is out of date. | Dec 12 | §10 |
| Paid plans are a **product page, then a build page**: the product page has the 3D model, sizes, a what-you-get checklist, price and Buy; the build page opens after purchase with the cut list, shopping list and steps. No locks, no cut sizes before buying. | Dec 14 | §10 |

How this was checked: every value here was read from the code of the three sources (inline styles, CSS, scripts). Nothing was checked on a real screen yet. Contrast numbers were calculated, not eyeballed.

## 2. The ten rules (memorise these)

1. **Use tokens, never raw hex.** Every colour, space and radius comes from `c1x-design-tokens.css`. A raw colour in a component is a bug (EP-Site-Shell ST-02 plans an automated check).
2. **Orange is the action colour.** One orange primary button per screen or card. Text on orange is always black.
3. **Orange text is orange-ink (#a84a1a), never orange.** Orange #f47a3c on paper is 2.6:1 and fails. On dark (garage), orange text is fine (5.8:1).
4. **Cut-red means a cut line or an error, nothing else.** Errors always pair red with an icon and a plain sentence in error-ink.
5. **No gradients, no shadows.** Edges are hairline borders. (The one gradient allowed is the drafting-grid line pattern.)
6. **Pills for anything you press** (buttons, nav, toggles, chips). **32 for frames, 24 for cards, 12 for inputs.**
7. **Two kinds of heading.** Page and section titles: Barlow Condensed 800, uppercase. Card, panel and step titles: Barlow Condensed 700 or Barlow 600, sentence case.
8. **Numbers and sizes are IBM Plex Mono 500 with tabular figures.** Fractions to the nearest 1/16 in.
9. **Phones first.** One breakpoint at 900 px. Every target at least 44 × 44. Nothing that only works on hover. No sideways scroll at 360 or 375 px. Vertical swipes always scroll the page, even over a 3D model.
10. **Paid plans show no cut size before buying, and nothing ever looks locked.** No part dimension, cut length or step measurement before purchase; no padlocks, lock tags, dashed locked cards, masked sizes or blur.

## 3. Tokens

The source files are `c1x-design-tokens.css` (import it) and `tokens.json` (same values as data) next to this file. They match `docs/design/brand/c1x-tokens.css` plus additions approved with this system on Dec 14.

### 3.1 Colour

Contrast is against the token's normal background, WCAG ratio. AA needs 4.5 for text, 3 for large text and control edges.

| Token | Light | Garage (dark) | Use for | Don't use for |
|---|---|---|---|---|
| `--paper` | #fbfbf8 | #232325 | Page background; text on blade; pressed segment fill | Cards that need to lift off the page (use surface-raised) |
| `--surface-raised` | #ffffff | #2e2f32 | Cards, inputs, model frames, tables | The page itself |
| `--paper-tint` | #ece8df | #2e2f32 | Quiet fills: nav track, steppers, chips, tip boxes, bands | Text; anything that must read as a button edge |
| `--blade` | #232325 | #232325 | Dark slabs: paid plan buy card and owned banner, phone estimate bar, pressed view buttons, letter badges, garage background | Body text background for long reading on light pages |
| `--ink` | #000000 | #fbfbf8 | Text, outline-button borders, table header rule, text on orange | Large fills |
| `--graphite` | #55575b | #a3a5aa | Secondary text, help lines, captions (7.0:1 on paper) | Primary text, disabled look (use opacity) |
| `--orange` | #f47a3c | #f47a3c | Primary buttons, current phase, progress fill, new-this-step 3D parts, dimension lines, switch on | Text on light (2.6:1 fails); large backgrounds |
| `--orange-ink` | #a84a1a | #f47a3c | Orange text: links, eyebrows, part letters, size stamps, current nav label (5.5:1 on paper) | Fills |
| `--on-orange` | #000000 | #000000 | Text and icons on orange (7.7:1) | Anything not on orange. White on orange is 2.6:1: never |
| `--cut-red` | #e8192c | #e8192c | The cut line, kerf lines, over-limit lines (with the word "over"), error icons and badges | Decoration, emphasis, "sale" |
| `--error-ink` | #b3121f | #ff7a7a | Error sentences (6.7:1 light, 6.2:1 dark) | Warnings (warnings are orange) |
| `--pine` | #c9a46a | #c9a46a | Wood: 3D built parts, cutting-diagram pieces, "built so far" swatch | UI chrome |
| `--hairline` | #d9d7d0 | #3a3b3f | Card borders, dividers, progress track | Input borders (too faint: 1.4:1) |
| `--border-strong` | #8a8c90 | #7a7c81 | Input and control borders (3.3:1), dashed "coming later" chips | Body text |

**Additions** (approved Dec 14; values already used in the designs as raw colours; making them tokens keeps the no-raw-colour rule):

| Token | Light | Garage | Use for | Seen in |
|---|---|---|---|---|
| `--grid-major` | #d9d7d0 | rgba(251,251,248,.12) | Drafting grid, 120 px lines | every grid box; garage 3D backdrop |
| `--grid-minor` | #eceae4 | rgba(251,251,248,.05) | Drafting grid, 24 px lines | every grid box; garage 3D backdrop |
| `--treated` | #9a9a6a | #9a9a6a | Pressure-treated lumber in 3D and cutting diagrams | revised wall lib, cutting diagram |
| `--scrim` | rgba(35,35,37,.55) | rgba(35,35,37,.55) | Dialog overlay | share dialog |

### 3.2 Type

Fonts: **Barlow Condensed** 700/800 (display), **Barlow** 400/600 (text), **IBM Plex Mono** 500 (numbers). Loaded from Google Fonts with `display=swap`.

| Class | Font | Size / line | Weight | Case | Use for |
|---|---|---|---|---|---|
| `.type-hero` | Barlow Condensed | 72/68 (Home 120/108, phone 72), ls .5 | 800 | UPPER | One per page: the page's big title |
| `.type-h1` | Barlow Condensed | 44/44 | 700 (800 for a page title) | Set by rule 7 | Page title on inner pages, phone hero |
| `.type-h2` | Barlow Condensed | 28/31 | 700 (800 for a section title) | Set by rule 7 | Section and card titles |
| `.type-lead` | Barlow | 20/30 | 400 | Sentence | Intro paragraph under a page title, graphite, max 640 wide |
| `.type-body` | Barlow | 16/24 | 400 | Sentence | Everything else |
| `.type-small` | Barlow | 14/20 | 400 | Sentence | Help lines, hints, fine print (graphite) |
| `.type-label` | Barlow | 13/16, ls .6 | 600 | UPPER | Field labels, eyebrows (orange-ink), table heads (graphite) |
| `.type-dimension` | IBM Plex Mono | 14/20 tabular | 500 | as is | Sizes, quantities, prices, counts, step numbers |

Sizes the designs use between steps, and which are allowed:
- **Button text** 15 (compact), 16 (standard), 17 (large), 18 (step-player nav). Allowed.
- **Card title** Barlow Condensed 800 32/32 on plan cards, 700 30/31 on build steps. Allowed.
- **Display sizes** above 72 (104, 120) only for the Home and Plans page heroes.
- Anything else off this list: snap to the nearest step.

Copy rules that go with type: plain words, short sentences, no exclamation marks, no AI-style filler. Use Robert's original wording unless a change is plainly better.

### 3.3 Spacing

Scale: `--space-4` 4, `--space-8` 8, `--space-16` 16, `--space-24` 24, `--space-40` 40, `--space-64` 64.

Additions (approved Dec 14), because all three designs use them everywhere: `--space-12` 12 (row padding, small gaps), `--space-20` 20 (card padding on phones, card padding inside lists), `--space-32` 32 (section gaps, page side padding). Anything else (5, 6, 9, 10, 14, 18, 22, 28) snaps to the nearest step. Button side padding (18, 22, 26, 32) is part of the button spec, not general spacing.

Layout:
- Page widths: content max 1320; text pages max 760; Build article max 960.
- Page side padding: `clamp(16px, 4vw, 32px)`.
- Section gap: 64 desktop, 40 phone.
- Card padding: 24 desktop, 20 16 phone.

### 3.4 Radius

| Token | Value | Use for |
|---|---|---|
| `--radius-sm` | 12 | Inputs, selects, popovers, issue rows, small canvases |
| `--radius-md` | 24 | Cards, panels, tables, inner sheets, caution boxes |
| `--radius-lg` | 32 | Frames: model frame (desktop), bands, blade tip card, featured plan cards |
| `--radius-tab` | 22 | Folder tabs (top corners only) |
| `--radius-pill` | 999 | Buttons, nav, toggles, chips, badges |
| `--radius-item` | 16 | Rows inside a card: common-size buttons, dropdown rows, photo slots, small grid boxes (EP-Site-Shell ST-02 already proposes this) |

Radius 20 (next-build cards) and 3 (legend swatches) are off-scale: use 24 and 0.

### 3.5 Motion

- Respect `prefers-reduced-motion`: no drops, spins, sways or tweens; show the end state.
- Short and plain: 150 ms for switches, 200 ms for disclosure icons, 350 ms ease-out for a part dropping in.
- No bouncing, no parallax, no autoplaying video.

## 4. Logos and icons

- **Saw-blade "Cut Once" logo** top-left of the header (150 px desktop, 112 px phone). On dark use the `-on-dark` file.
- **C1X banner** in the footer. **C1X icon** is the favicon and app icon.
- Never redraw, recolour, stretch or add effects to a logo. Files: `web/public/brand/` and the Logos group of this design system.
- Don't tell the story of how C1X got its name in marketing or product copy (Robert, Dec 13).
- **Icons:** inline SVG line icons on a 24 px box, `stroke: currentColor`, **stroke 2**, round caps and joins, no fill (except warning triangles: orange fill, black stroke). The designs vary between 1.4 and 2.2; use 2. Icon sizes: 14 in tags, 18 in buttons, 20 in check and caution lines, 24 standalone. An icon button always has an `aria-label`.

## 5. Buttons and links

All buttons are pills: `display:inline-flex; align-items:center; gap:8px; border-radius:999px; font-weight:600` (Barlow).

### 5.1 Size ladder

| Size | Min height | Side padding | Text | Use for |
|---|---|---|---|---|
| Compact | 44 | 18 | 15 | Header, card tools (Reset view, Print), toggles, footer, small links-as-buttons |
| Standard | 48 | 22 | 16 | Card and band actions, dialogs, forms, phone sticky bar |
| Large | 52 | 26 | 17 | Home hero CTA, Unlock button |
| Extra | 56 | 32 | 18 | "Walk through it in 3D" only |
| Step-player nav | 64 (phone 68) | n/a, flex | 18 (garage 20) | Back and Next in the step player only |

### 5.2 Variants

| Variant | Look | Use when | Don't use when |
|---|---|---|---|
| **Primary** | `--orange` fill, `--on-orange` text, no border | The one next step on a screen or card: "Plan your build", "Start building →", "Unlock this plan · $10", "Email me", "Print at 100%" | There is already a primary in view; for a secondary action; on a coming-later card |
| **Outline** | transparent, 1px `--ink` border, `--ink` text (garage: 1px `--border-strong`, paper text) | Secondary actions: Share link, Edit plan, Print, Email it, "See the concept in 3D →", "Watch it build" | As the main action; two outlines can't replace a primary |
| **Quiet** | `--paper-tint` fill, `--ink` text | Utility: Menu pill, round icon buttons (44 × 44), stepper ±, dialog close | Anything that moves the user forward |
| **Dark** | `--blade` fill, `--paper` text | Rare: a strong action on a light page that must not compete with orange ("Show us your build" on Home) | Next to an orange primary |
| **Dashed** | transparent, 1px dashed `--border-strong`, `--graphite` text | Shows an action that becomes available later: "+ Set a max", "In 3D with the plan" | Anything that works now and isn't an "add" |
| **Unlock** | Primary, Large, full width in the blade buy card on a paid plan's product page; label "Unlock this plan · $N" | Buying a paid plan | Anywhere the price isn't shown next to it |

### 5.3 States

The designs and the live site have no hover, pressed or disabled styles. These follow the precedents that exist:

| State | Rule |
|---|---|
| Focus | `outline: 2px solid` + `outline-offset: 2px`. Ink on light; orange on dark slabs and in garage mode. On an orange button in garage, use a paper ring. (EP-Site-Shell ST-02; the live site still has offset 3.) |
| Hover | Outline and quiet buttons: fill `--paper-tint` (the Build outline nav does this). Primary: add a 1px `--ink` border (keep a transparent 1px border at rest so nothing shifts). Links: orange-ink → ink. Never rely on hover to reveal anything. |
| Pressed / on (toggles) | Use `aria-pressed`. See 7.1 for the one look per control type. |
| Disabled | opacity .45, `aria-disabled="true"`, `cursor: not-allowed`. Say why next to it in a help line. Prefer hiding over disabling when the reason can't fit on screen. |
| Busy | Keep the label, add "…", set `aria-busy`. No spinners on buttons. |

### 5.4 Links

- Inline links: `--orange-ink`, underlined, hover `--ink`. In garage mode: orange, hover paper.
- Standalone links ("All plans →", "Back to all plans"): 600, orange-ink, no underline, min-height 44, arrow `→` at the end.
- Store links open a new tab: `target="_blank" rel="sponsored noopener"` with a hidden "(opens in a new tab)" and a `↗`.

## 6. Header, footer and navigation

- **Header (desktop):** logo left; nav on the right as a pill bar: track `--paper-tint`, padding 4, gap 4. Items min-height 44 (live site 40: raise it), padding 0 16, 15/600. Current page: `--paper` fill, `--orange-ink` text, `aria-current="page"`. Items: Home, Plans ⌄ (dropdown), About, then the orange "Plan your build" (Standard), which goes to Plans (SS-D6, SS-D3).
- **Plans dropdown:** 360 wide, `--paper`, 1px hairline, radius 24, padding 8. Rows min-height 52, padding 0 14, radius 16 (`--radius-item`), plan name Barlow Condensed 800 22 uppercase, price chip on the right. Footer row "All plans →". Escape closes; chevron button has `aria-expanded`.
- **Header (phone, < 900):** bar 64 tall, padding 0 16, paper, hairline bottom; logo 112; quiet Menu pill (44, icon 18). The menu opens **under the header and pushes content down** (SS-D4), not as a full-screen sheet.
- **Skip link** first in the page: blade pill, 44, paper text, shown on focus.
- **Footer:** C1X banner and one-line tagline; "Buy me a coffee" outline (Compact), or the line "The tip jar opens soon." while there is no tip link; Plans / Site / Legal columns with `type-label` orange-ink headings and links 16 px, min-height 44; bottom bar 14/20 graphite with "About store links", the safety line and © in mono 12.
- **Phase stepper (Plan → Build):** current: `--blade` pill, paper text, 24 px orange disc with the number (mono 12). Done: `--paper-tint` pill, 24 px paper disc with ✓. Connector 28 × 2 `--border-strong`.
- **In-page outline (Build):** sticky 220 px column on desktop; links min-height 44, padding 0 12, pill, 15 px, hover tint. On phones it becomes a sticky horizontal pill row on `--paper-tint`.

## 7. Forms and controls

### 7.1 Toggles: pick the right one

| Control | Look | Use when |
|---|---|---|
| **Segmented** | Track `--paper-tint`, padding 4, gap 4, pill. Segments min-height 44, padding 0 14, 600 14/18. Selected: `--paper` fill, `--orange-ink` text. Others transparent, ink. `aria-pressed`. | Two to four mutually exclusive choices shown together: Mounting (Free-standing, braced / Screwed to the wall), store (Home Depot · Lowe's) |
| **Switch** | 52 × 30 pill track inside a 60 × 44 button, `role="switch"`. On: orange track and border, 24 px black knob at left 24. Off: tint track, 1px border-strong, white knob with border-strong edge at left 2. 150 ms. | One on/off option that changes the plan: Rip rails, Treated bottom stringers |
| **Pressed pill** (view buttons) | Pill 44, padding 0 14, 600 14. On: `--blade` fill, paper text. Off: white, ink, 1px hairline (border-strong if it sits on white). Garage: inverted. | A set of camera or view modes on a model: Built / Exploded / Steps; Front / Side / Top |
| **Common-size button** | min-height 52 to 56, padding 8 12, radius 16. Selected: 2px `--ink` (paper plan) or 2px `--orange` (free plan) on `--paper`. Others 1px border-strong on white. Name 600 + size in mono 12/13. | Preset sizes above the steppers |

Selection colour is the one place the designs disagreed three ways (orange-ink text, blade fill, 2px border). Keep each control type to the look above and don't mix them inside one control. Common-size buttons use a 2px `--ink` border on every plan (decided Dec 14).

### 7.2 Inputs

- Text, email, select: 16 px Barlow (numbers: mono 14), min-height 48 (compact forms 44), padding 0 14, 1px `--border-strong`, radius 12, `--surface-raised`. Text in an input is never under 16 px on phones (stops iOS zoom).
- Label above: `type-label` or 15/22 600 for full-sentence labels. Help line below: 14/20 graphite. Required mark `*` in orange-ink.
- Error: border `--cut-red`, then an error line: × icon + plain sentence in `--error-ink` 14/20. Never colour alone. Use it only for an answer the plan can't build (for example a tote lip that isn't below the tote's height).
- **Max height and max width only warn** (Decided (Robert), Dec 12). A build over either still builds and still shows: its check shows a red ×, the model shows the red limit box (§9.3), and nothing is blocked, greyed or dimmed. Don't give these inputs an error border.
- **Stepper:** quiet round buttons 44 × 44 with a 20 px glyph, value mono 15 centred, min-width 64. Disabled end: opacity .45.
- **Checkbox:** native, 22 × 22, `accent-color: var(--orange)`. In a checklist, the whole row is the label, min-height 52; checked rows go graphite with a line-through.
- **Info button:** 24 × 24 visible circle (hit area 44), 1px border-strong, mono 12 "i". Its popover: white, 1px hairline, radius 12, **no shadow**.
- **Range slider** (motion): height 44, `accent-color: var(--orange)`.

### 7.3 Affiliate disclosure

One line, 14/20 graphite: "C1X earns a small commission from these store links." It sits **directly under the store toggle**, once per list, and nowhere else on the page. The footer only links "About store links". (Robert, Dec 14: one line, legally required.)

## 8. Content components

### 8.1 Cards

| Card | Look | Use for |
|---|---|---|
| **Card** (default) | `--surface-raised`, 1px `--hairline`, radius 24, padding 24 (phone 20 16), gap 12 to 16 | Any grouped content: size card, Before you start, tools |
| **Featured / paid plan card** | as card, radius 32, padding 20, figure in a grid box radius 24 | A plan on the Plans page |
| **Home plan card** | as card, overflow hidden; media drafting grid 4:3; price chip top-left over the media; body padding 24; title Barlow Condensed 800 32; orange "Plan your build →" Standard | The three 1.0 plans on Home |
| **Coming-later card** | as card, radius 24, padding 20; dashed "Coming later" chip + price in mono; title 800 28; outline "See the concept in 3D →" | Future plans only (garage, woodshop, garden…). **Never** for the three 1.0 plans, which are for sale. No orange on these. |
| **Band** | `--paper-tint`, radius 32, padding 40 (phone 24 16) | One wide call to action inside a page (email the PDF) |
| **Blade card** | `--blade`, paper text, radius 32, padding 32 | The coffee card (anchor `#coffee`, orange "Buy me a coffee"; with no tip link the button is replaced by "The tip jar opens soon.", never a placeholder) |
| **Caution box** | white, border-left 4px `--orange`, padding 20 24 (in step text: tint fill, radius 24, 20 px orange triangle) | Something to check before acting |
| **Promise line** | border-left 4px orange, padding-left 16, 18/28 600 | One sentence the reader should remember |

Next-build cards in the step player use radius 20: use 24.

### 8.2 Chips, tags and badges

| Element | Look | Use for |
|---|---|---|
| Price chip, free | mono 14/16, padding 8 14, orange fill, black text | "Free" over a plan image |
| Price chip, paid | same, blade fill, paper text | "$10", "$15" |
| Small price chip | mono 12, padding 5 11, 1px ink, transparent (Free: orange fill) | Next to a plan name in lists and the dropdown |
| Status chip | mono 12, padding 6 12, orange fill | "Ready to build" |
| Coming-later chip | mono 12, padding 5 11, 1px **dashed** border-strong, graphite text | Plans not drawn yet |
| Part letter pill | 28 × 28 blade circle, paper mono 13 | Part letters in cut list rows and step "adds" chips |
| Part letter text | mono 14 orange-ink | Part letters in tables and lists |
| Meta pill | tint, min-height 28 to 32, padding 0 12, mono 14 (or 15 600 with a 16 px icon) | ×N, "2 people", "D · Rail ×2" |
| Issue badge | 26 × 26 circle, 700 14: ok ✓ tint; warning ! orange/black; error × cut-red/white | Inline issues in the size card |

Part labels are **letters** (A, B, C…), not part numbers, everywhere a person reads them.

### 8.3 Tables and lists

- **Cut list table:** wrapper white, 1px hairline, radius 24, padding 8 12, scrolls sideways on phones (min-width 560). `th` 13 600 ls .6 uppercase graphite, padding 10 12, bottom 1px `--ink`. Part cell mono 14 orange-ink; name 16/22 + note 13/18 graphite; Qty and Length mono 14 right-aligned, tabular.
- **Shopping list:** rows padding 12 0, top hairline. Qty mono 16; item 600 16/22 + use line in help style; price input (editable guess, 96 wide, right-aligned); total mono 14; store link 600 15 orange-ink. Phone: three-row grid (item / qty price total / store). **Estimate row:** top 1px ink, value mono 22.
- **At a glance / facts:** `dl` grid in a card, cells padding 16 20, hairline separators; `dt` in `type-label`; value 17/24 600 for words, mono 16 to 18 for numbers; note 13/18 graphite.
- **Checklist ("Do you have everything?"):** see 7.2 checkbox; live count in mono 13 ("3 of 9 ready").
- **FAQ:** `details` rows, summary min-height 56 600 17/24, quiet 32 px plus icon that turns 45°.

### 8.4 Dialogs and sheets

- Overlay `--scrim`. Panel `--paper`, radius 32, padding 24; on phones a bottom sheet with radius 24 24 0 0. Title Barlow Condensed 700 32. Close: quiet round 44 × 44 top-right. Focus moves in and is trapped; Escape closes.
- Popovers (info, tote popup): white, 1px hairline, radius 12, **no shadow**. Under 900 px they may become a bottom sheet; don't add a second breakpoint for it.

### 8.5 Phone sticky estimate bar

Blade bar at the bottom, radius 24 24 0 0, padding 12 16. Label "Your estimate" 12 600 uppercase hairline-coloured; value mono 20; orange "Start building →" Standard. Phones only.

## 9. Drawings, 3D and the step player

### 9.1 Drafting grid

Background `--paper` (or white inside cards) with two line patterns: `--grid-major` every 120 px and `--grid-minor` every 24 px, `background-position: -1px -1px`. Use it behind every model, still and drawing. Never behind text-only content.

### 9.2 Drawings and print

Decided (Robert), Dec 11–12:

- **Dimension lines:** `--orange`, 1.5 px, 45° ticks at both ends. Label in `type-dimension` (IBM Plex Mono 500, `--orange-ink`) on a `--paper` gap that breaks the line.
- **Cut parts:** filled `--pine` with 1 px `--graphite` lines.
- **Reference parts** (totes and anything the plan doesn't cut): dashed `--graphite` outline, **no fill**.
- **Over-limit lines:** `--cut-red`, with the word "over" beside them.
- **Labels are 12 px at every size.** Don't scale them with the drawing.
- **Cut line:** `--cut-red`, dashed.
- **Cutting diagram:** pieces pine (treated: `--treated`) with blade stroke 1.25; kerf cut-red 1.5, dash 6 4; labels "A · 81 1/2" in mono.
- **Print sheets (story stick, PDF):** black ink only, so they print on any printer and survive greyscale. Real size, `@page` margins set, no buttons.

### 9.3 Model viewer

- Frame: drafting grid, radius 32, aspect 16/10 desktop; 1:1 radius 24 on phones. "Drag to turn" label; live size pill (mono 14, paper, 1px hairline, pill) top-right, bottom-left on phones.
- Materials: built wood `--pine` (roughness .85); treated `--treated`; **new this step `--orange`** (roughness .6); future parts hidden, or 0.14 opacity with "Show finished"; tote body blade, lid orange; edges graphite. Lights: hemisphere (white, hairline, .95) + directional .55.
- Overlays: part letter badges 24 px blade circles with paper mono 13; size labels paper pill with 1px orange edge, mono 13.
- **Limit box** (max height / max width): dashed edges with "max height X" and "max width X" labels; `--graphite` when the build fits, `--cut-red` with the word "over" when it doesn't. It only warns (§7.2).
- **Drag-to-resize handle:** 44 × 44 orange circle with 2px black border, 24 px double arrow, `role="slider"` with `aria-valuetext` ("4 bays, 91 1/2 in wide"); arrows, Page Up/Down, Home/End work. Pauses idle motion while used.
- **"Watch it build":** outline Compact on paper with a 14 px play triangle; label becomes "Skip to the end" while playing; an `aria-live` line reads the step.
- Model must draw within 3 s on a phone. No-WebGL fallback: a still or SVG plus a one-line note.
- 3D colours are written in hex in three.js today. They must come from the tokens (read the CSS variables at start-up) so a theme change and a palette change reach them.

### 9.4 Step player

- Full screen (`100dvh`, min 560). Top bar: quiet outline "Build guide" close link with × (Compact), plan name 800 22 uppercase (hidden on phones), Garage mode toggle right.
- **Phase strip:** one pill per phase, flex 1, min-height 52 (phone 48), 16 (phone 14). Current: orange fill, black text, `aria-current="step"`. Others: tint fill. Sub line mono 12 "k/n" or "✓ done".
- **Progress:** "Step 8 of 15 · Rails" mono 14; track 4 px hairline, fill orange, `role="progressbar"`.
- **Panel:** title Barlow Condensed 800 36 uppercase (phone 26); meta pills; caption 17/26; check line with 20 px circle-check; caution box. **"Done with this step":** outline 52 → when done blade fill, paper text, "Done · tap to undo"; ticking it moves on.
- **Nav:** Back (outline, flex 1) and Next (primary, flex 2), 64 tall (phone 68), 18 px. Back disabled on step 1. Swipe and arrow keys move steps. Keep the screen awake.
- **Finish:** "Show us your build" outline; "Your next build" cards (radius 24) with orange "See the plan".

## 10. Paid plan: product page, then build page

Decided (Robert), Dec 14: a paid plan has a **product page** (what you're buying) and a **build page** (what you build from), which opens after purchase. Nothing on either ever looks locked. Source: "Option A" on the revised design's "Paid plan · two options to compare" page. It replaces the earlier locked preview (Unlock card, locked cards, lock tags, masked rows, sample step), which Robert rejected: don't build any of those.

Rules:
- **Product page, no cut sizes:** no part dimensions, cut lengths or step measurements in text, drawings, 3D labels or alt text. The plan's overall size (common-size buttons, the model's size pill) is fine; it describes the product, not the cuts. Show what the plan holds as counts.
- **Nothing looks locked:** no padlocks, lock tags, dashed or greyed cards, blurred rows or "With the plan" placeholders on either page.
- **The build page is for building:** after purchase it opens from the buy flow and from the link in the receipt email, on any phone or computer. It has no Questions or More plans sections.
- **Price is always beside the buy button.** The three 1.0 plans are for sale on launch; never "when it's ready".
- Before Robert approves the payment flow, the buy button goes nowhere.

**Product page (before buying):**
- Label `type-label` "Paid plan · {category}", page title, lead. **At a glance** list (Size, Holds, Material, Hangs on): label 13/16 600 uppercase graphite; values 16/24, or mono 18/26 for numbers.
- 3D model with **Built** and **Exploded** views only. Beside it on desktop (a 380 px side column; under it on phones): the size card "Common sizes" ("Tap one to see it in 3D. The plan sizes it to your space."), then the **buy card**.
- **Buy card:** `--blade`, paper text, radius 24, padding 24 (phone 20 16), gap 14. Top row: "The plan" 18/24 600 and the price in mono 28. Then the **what-you-get checklist**: 15/22 lines, each with an 18 px orange check icon (stroke 2), e.g. "Sized to your wall and the drills you own", "Shopping list for your size, with Home Depot or Lowe's prices", "Cut list for all N parts, lettered to the 3D model", "N build steps, each one played in 3D", "Story stick and the PDF to print". Then the **Unlock** button (§5.2), full width. Fine print 13/18 secondary: "Stripe sells the plan for C1X and handles the payment and any sales tax. US and Canada for now. If the plan isn't what you expected, email within 30 days for a full refund." Last: "Bought it already? Resend my link" 15/22, the link paper 600 with a 44 px tap height.
- **What's in the plan:** h2 (Barlow Condensed 700 28/32 uppercase), then a grid of four stat tiles (4 across at 900 px and up, 2 across below), gap 16. Tile: white, 1px hairline, radius 24, padding 16, gap 6; big figure mono 28 (phone 22); text 15/22 graphite. The four: parts and kinds, build steps, boards to buy, cost of wood and hardware at this size.
- Then Tools, Finishing, Questions and More plans as on any plan page.

**Build page (after buying):**
- Label "Your plan · {category}"; lead "Everything below is worked out for the size you pick. Change the size any time and every list follows."
- **Owned banner** in place of At a glance: `--blade`, radius 24, padding 20 24 (phone 16), gap 12. Line 16/24 paper: "Your plan, at your size. Your link to this page is in your email, so it opens on any phone or computer." Orange Compact "Download the PDF". (The design's "Back to the product page" ghost button only switches the mockup; don't ship it.)
- 3D adds the **Steps** view and the step player (Back / Next step). Size card becomes "Your size": "Pick the one that fits. Every list below updates."
- **Shopping list** and **Cut list** cards side by side (5 : 7 at 900 px and up, gap 24; stacked below). Shopping rows: item and mono quantity; Hardware rows: name 600 and use in help text; board count big line (mono 18/26) last. Cut list rows: 28 px letter pill, name 600 over stock (help), size mono 13 ink, count mono 15 graphite (grid 28 / 1fr / auto / 48, padding 10 0, 1px hairline on top).
- Tools, then **Build steps** grid of step cards (white, 1px hairline, radius 24, padding 16 20 20, gap 8): "Step N" mono 13 orange-ink, title, text 15/22, outline Compact "Show it in 3D". Then Finishing. No Questions or More plans.

## 11. Garage mode

Garage mode is a dark, bigger-text look for reading a phone propped on a bench in a dim garage. Today it exists **only in the revised step player**. Robert said site-wide garage mode is for later, so: build it in the step player; other pages get it later, by the same rules.

### 11.1 The toggle

- In the step player's top bar, right side. A `<button aria-pressed>` with an 18 px moon icon and the words "Garage mode". Compact pill (44, padding 0 16, 600 15).
- Off: outline (1px ink). On: orange fill, black text.
- Remember it in `localStorage` key `c1x-garage` (`'1'` / `'0'`), read inside try/catch. If it is on, every page that supports garage mode starts in it.
- Turning it on sets the dark theme on the root: `data-theme="dark"` (the token file's existing block). The revised step player uses a `.c1x-dark` class; the token file supports both until one is chosen.

### 11.2 What changes

| Thing | Rule |
|---|---|
| Background | `--blade` #232325. Text `--paper`. |
| Secondary text | `--graphite` (dark value #a3a5aa). Decided Dec 14: keep #a3a5aa, not the revised step player's #d9d7d0. |
| Dividers | `--hairline` dark value. |
| Outlines and control edges | `--border-strong` dark value. |
| Tint fills (pills, phase buttons, tip box) | Become transparent with a 1px `--border-strong` outline. |
| Cards and overlays | `--surface-raised` dark value #2e2f32 (not #2b2c2f), 1px border-strong. |
| Caution box | No fill, 1px orange border. |
| Pressed states (view buttons, Done) | Invert: paper fill, black text. |
| Orange | Stays orange: primary buttons, current phase, progress fill, new parts. |
| Links | Orange, hover paper. |
| Focus ring | Orange; on an orange control, paper. |
| 3D | Materials never change. Only the backdrop does: blade with `--grid-major` / `--grid-minor` dark values. Small preview canvases stay light. |
| Type | Steps up about 2 px (table below). |
| Targets and spacing | Unchanged. |

| Text | Light | Garage |
|---|---|---|
| Step title | 36 (phone 26) | 44 (phone 32) |
| Caption | 17/26 | 20/28 |
| Check line, caution | 16/24 | 18/26 |
| Meta pills | 14 / 15 | 16 / 17 |
| Progress label | 14 | 16 |
| Done button | 16 | 18 |
| Back / Next | 18 | 20 |
| Next-build title | 24 | 30 |

### 11.3 Don't

- Don't invert images or logos; swap to the `-on-dark` logo.
- Don't make orange darker or use orange-ink fills in garage.
- Don't let garage mode change any measurement, part colour or step content.
- Don't turn it on from the phone's dark setting. Only the toggle turns it on (decided Dec 14).

## 12. Phone vs desktop

- One breakpoint, 900 px, measured on the component (ResizeObserver) or as `max-width: 899.98px`. No other breakpoints.
- Under 900: grids go to one column; model frame 1:1 radius 24; page titles 72 → 44 to 48; card padding 20 16; outline nav becomes a pill row; tables and cutting diagrams scroll sideways inside their own frame; the estimate bar sticks to the bottom; step-player panel sits under the 3D.
- Test at 375 × 812 (and nothing breaks at 360) and at 1280 × 800.

## 13. Checklist before you ship

Run this on every UI change. Each line is yes or no.

1. Every colour, space and radius is a token. No raw hex, no rgba, no shadow, no gradient (grid lines excepted).
2. Exactly one orange primary in each screen or card. Text on orange is black.
3. Orange text uses orange-ink. Cut-red only for cut lines and errors, and every error has an icon and a sentence.
4. Headings: page and section titles uppercase 800; card and step titles sentence case.
5. Numbers, sizes, prices and counts are in IBM Plex Mono with tabular figures; sizes round to 1/16 in.
6. Every control is a pill, at least 44 × 44, has a visible 2 px focus ring with 2 px offset, and works by keyboard.
7. Toggles use `aria-pressed` or `role="switch"`, and each control type uses its one selected look (7.1).
8. Works at 360, 375 and 1280 wide, with the single 900 px breakpoint and no sideways page scroll; vertical swipes scroll the page, even over a 3D model.
9. Reduced motion: nothing moves; the end state shows.
10. Paid plan pages show no cut size before buying, and nothing on them looks locked.
11. Store lists have one disclosure line directly under the store toggle; store links have `rel="sponsored noopener"`.
12. Garage mode (step player, and any page that adopts it): blade background, tints become outlines, orange stays, type +2, 3D materials unchanged.
13. Contrast: text 4.5:1, large text and control edges 3:1, in light and garage.
14. Copy is Robert's wording or plainly better; no filler, no exclamation marks, no family story.

## 14. Questions Robert settled (Dec 14)

Robert approved the system with these defaults. They are decisions now.

| # | Question | Decision |
|---|---|---|
| Q1 | Add spacing steps 12, 20 and 32, and radius 16 (`--radius-item`)? The designs use them everywhere. | Yes |
| Q2 | Garage secondary text: your tokens say #a3a5aa (6.4:1), the revised step player uses #d9d7d0 (10.9:1, easier to read at a distance). | Your tokens (#a3a5aa) |
| Q3 | Garage mode site-wide: when it arrives, should it follow the phone's dark setting, or only the toggle? | Only the toggle |
| Q4 | Button hover: outline/quiet get a tint fill, primary gets a 1px ink border. OK? | Yes |
| Q5 | One selected look for choice buttons: the common-size buttons use a 2px orange border on the free plan and 2px black on paid plans. | 2px ink everywhere (orange is kept for actions) |
| Q6 | Build page warnings box (3 short warnings with triangles): keep it, given you rejected a Checks section? | Keep it, inline and only when a warning applies |
| Q7 | ~~Tip anchor and label~~ | **Settled by your earlier decisions:** `#coffee`, "Buy me a coffee", and "The tip jar opens soon." until the link exists |
| Q8 | ~~Payment provider~~ | **Settled:** Stripe (Managed Payments), decided Dec 12. The Legal page's Lemon Squeezy line is out of date. |
| Q9 | Icon stroke: 2 px everywhere? | Yes |
| Q10 | Your Dec 6 "C1X" design system page: keep it as the brand-only page and use this one as the full system, or retire it? | Keep both; this one links back |

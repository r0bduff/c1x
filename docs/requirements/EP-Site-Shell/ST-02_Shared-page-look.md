# ST-02: Shared page look: tokens and building blocks

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | none |
| Design refs | [decisions.md](decisions.md) SS-D1; `web/src/styles/c1x-tokens.css` and `web/src/styles.css`; the design artifact's Header, Footer, Legal and 404 boards; requirements README "Phones first" |

## Intent
To put the brand's colours, type, shapes and the few repeated pieces of the new design (buttons, status chips, links, page widths and the text-page frame) in one place, so the user sees one consistent look on every page and the other 0.4.0 epics reuse these pieces instead of copying them, because the finished design repeats the same handful of parts on every board.

## Definition of done
This story is complete when every colour, font, corner and space the shell's boards use comes from a brand token, the repeated pieces exist once in the shared styles with the design's sizes, and the repo has a check that stops a raw colour creeping back in.

## Verified when
1. A shared "Ready" chip, an "In the shop" chip, the orange, black and outlined pill buttons, and a text-page frame can each be used from any page without new styling.
2. Searching `web/src/` for a hex colour finds it only in the token file (and the index page's browser `theme-color`).
3. Text links are `--orange-ink` and turn black on hover or focus, on every page.

## Requirements
1. **Token audit.** Compare every colour, font, radius and space used in the artifact boards Header, Footer, Legal and 404 with `web/src/styles/c1x-tokens.css`. Colours and fonts already match (paper `#fbfbf8`, paper-tint `#ece8df`, ink, graphite `#55575b`, orange `#f47a3c`, orange-ink `#a84a1a`, hairline `#d9d7d0`, border-strong `#8a8c90`, blade `#232325`; Barlow Condensed, Barlow, IBM Plex Mono). Anything the boards use that has no token is added to the token file with a usage note, not written as a literal. Known gap: the Plans menu rows use 16 px corners, which is not a radius token; add `--radius-item: 16px` (Claude's call; Robert may prefer rounding to `--radius-sm`).
2. **Shared pieces**, in the global styles (some already exist; reuse and extend, do not duplicate):
   - Pill buttons: orange (black text), black, and outlined (1 px ink border, transparent), 48 px tall, with a 44 px compact size. Text on orange is always `--on-orange`.
   - Status chips, mono 12 px, pill-shaped: **Ready** (`--orange` fill, black text) and **In the shop** (1 px dashed `--border-strong` outline, `--graphite` text). Chips carry their words; colour is never the only signal.
   - Text links: `--orange-ink`, `--ink` on hover and on keyboard focus; a visible focus ring on every link, button and control (2 px, offset 2 px, `--orange-ink`).
   - Eyebrow label (the existing `.type-label` in `--orange-ink`) and the display headings (Barlow Condensed 800, uppercase) used by the Legal, Support and 404 boards.
   - **Page widths:** a wide column (max 1320 px) and a narrow reading column (max 760 px), both with side padding `clamp(16px, 4vw, 32px)`.
   - **Text-page frame:** eyebrow, big heading, optional meta line, optional row of jump pills (`--paper-tint`, 40 px tall), then sections separated by a hairline, each with a condensed 44 px heading and 17/27 body text in `--graphite`. Used by Legal (ST-06) and Support (ST-07).
3. **No raw colours.** Add an automated check: a tiny script run by `npm test` that fails when a hex or `rgb(` colour appears in any file under `web/src/` other than the token file, `index.html`'s `theme-color` and the SVG artwork in `web/public/`. Fix any existing violation it finds in the files this epic touches; list the others in the PR for Robert (they are not fixed here).
4. Fonts keep loading from the existing `index.html` link; text must not jump when they load beyond the browser's normal swap.
5. Not in this story: the header, footer and pages themselves (ST-03 onward), dark theme, and re-skinning the pages other epics own.

## Assumptions
- `c1x-tokens.css` is the generated brand file the front end already imports; adding tokens to it follows the repo's brand process (also update `docs/design/brand/c1x-tokens.css` and `tokens.json`, which the build agent may edit).

## Acceptance criteria
1. **ST-02.AC1** Given the token file, when every colour, font family and radius used in the shell boards' markup (Header, Footer, Legal, 404) is looked up, then each is a token; the audit table (design value → token) is in the PR.
2. **ST-02.AC2** Given a test page or component test, when a Ready chip and an In the shop chip render, then Ready has an orange fill with black text and In the shop has a dashed outline with graphite text, both 12 px mono, and each reads as its words to a screen reader.
3. **ST-02.AC3** Given an orange, a black and an outlined button at phone and desktop size, when measured, then each is at least 44 px tall (the standard size 48 px) and the text on orange is black.
4. **ST-02.AC4** Given a text link, when it is hovered or focused with the keyboard, then it turns black and shows the focus ring; unfocused it is `--orange-ink` (contrast at least 4.5:1 on paper).
5. **ST-02.AC5** Given a page using the text-page frame at 1280 px and at 375 px, when it renders, then the column is at most 760 px wide, side padding is 32 px (desktop) or 16 px (phone), sections have a hairline above them, and nothing scrolls sideways.
6. **ST-02.AC6** Given the no-raw-colours check, when a hex colour is added to a component stylesheet, then the check fails naming the file and line; on the shell's files it passes.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes

**Built** (all in `web/src/styles.css` unless noted; no page uses the new pieces yet, ST-03 onward do):
- Pill buttons: the existing `.btn-orange`, `.btn-black`, `.btn-outline` now keep the outlined button's 1 px border inside its 48 px; new `.btn-compact` (44 px).
- Status chips `.chip` with `.chip-ready` and `.chip-shop` (mono 12 px; same box size either way).
- Text links: any link without a class is `--orange-ink`, black on hover and keyboard focus. Focus ring for everything is 2 px, offset 2 px (was 3 px).
- `.eyebrow`, `.display` with `.display-xl`/`-lg`/`-md`, page widths `.page-wide` (1320 px) and `.page-narrow` (760 px, padding `clamp(16px, 4vw, 32px)`), and the text-page frame (`.text-page`, `.text-page-head`, `.text-page-meta`, `.jump-pills`/`.jump-pill`, `.text-page-section`).
- Tokens added to `web/src/styles/c1x-tokens.css`, `docs/design/brand/c1x-tokens.css` and `tokens.json`: `--grid-fine` (#eceae4), `--space-32`, `--radius-item` (16 px, Claude's call per the story).
- No-raw-colours check: `web/scripts/no-raw-colours.test.mjs`, run by `npm test` and by `npm run api:test` (which CI runs). Skips the token file, the `theme-color` line of `index.html` and `*.spec.ts` (browser tests compare computed `rgb()` values). `home.css` no longer declares its own `--grid-fine` (uses the token); the viewer pop-up shadow in `parts-viewer.ts` was the one existing raw `rgb()`, now `color-mix` on `--ink`.

**Decisions the story left open**
- Link rule is `a:where(:not([class]))` so buttons, chips and component-styled links (nav, footer) keep their own colours.
- Chip padding 4 px 9 px with a 1 px border on both kinds, so a row of both lines up.
- Heading sizes (`.display-xl` 56 to 88 px, `-lg` 44 to 72 px, `-md` 44 px) and the text-page spacing (48 px top, 96 px bottom, 32 px gaps) are my reading of the Legal, Support and 404 boards from the repo's mockups, not measured from the artifact.

**Not done, and why**
- AC1 audit: I could not open the design artifact from the build session, so the audit compares the repo's mockups and `SPEC.md` with the tokens. Every colour and font matches a token; `#a3a5aa` is the dark-theme graphite. Gaps found and added: fine grid line, 32 px space, 16 px item radius. One left: a 28 px corner appears once in `home.mockup.html` (not a shell board, not tokenised). Robert or the designer should re-check the four shell boards against the artifact when ST-03 to ST-08 are built.
- Raw colours elsewhere: none found under `web/src/` besides the two fixed above.

**Proof by acceptance criterion**
- AC1: audit above; the token files list the three additions.
- AC2: `ST02_AC2 Ready chip is orange with black text, In the shop chip is dashed with graphite text` (`web/e2e/shared-look.spec.ts`; the chips are text, so a screen reader reads the words).
- AC3: `ST02_AC3 orange, black and outlined buttons are 48 px (44 px compact), text on orange is black`.
- AC4: `ST02_AC4 a text link is orange-ink, turns black on hover and on keyboard focus, and shows the ring` (includes the 4.5:1 contrast check).
- AC5: `ST02_AC5 the text-page frame is at most 760 px, pads 32 px (16 on a phone), rules its sections, no sideways scroll`; screenshots `web/test-results/shots/phone-shared-look.png` and `desktop-shared-look.png`.
- AC6: `ST02_AC6 …` (4 tests in `web/scripts/no-raw-colours.test.mjs`).
All e2e tests run at phone (375×812, touch) and desktop (1280×800).

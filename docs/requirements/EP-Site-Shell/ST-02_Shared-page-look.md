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
(filled in by the build agent)

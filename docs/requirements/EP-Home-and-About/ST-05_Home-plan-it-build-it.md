# ST-05: Home: "Plan it. Then build it."

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | Drawings part 1 epic: its elevation figure (this story places that figure on Home); EP-Site-Shell tokens |
| Design refs | Canvas boards `Home`, `HomePhone` (the "How it works" and "Plan / Build" sections); HA-D3, HA-D4; MV-D5 |

## Intent
To explain in one scroll what C1X does, a plan sized to the user's space and then a guide to build it, with a real drawing of the default build beside it, so the user can tell what they get before they pick a plan, because the home page has to say what the site is for and must not promise what isn't built yet.

## Definition of done
This story is complete when the home page, below the opener, shows the "Plan it. Then build it." explainer with two numbered halves, an engine-drawn elevation of the default tote wall and an example cutting diagram, and every row that isn't live yet says so.

## Verified when
1. Below the opener: "How it works", two paragraphs, and the big "Plan it. Then build it." (the second half in orange).
2. A sand-coloured band holds 01 Plan with FIG_01 and 02 Build with FIG_02, joined by the dashed "Your custom plan becomes your build guide" line.
3. FIG_01 reads 91½ in by 84½ in, the default tote wall's size; FIG_02's caption says it is an example; rows for features not built yet carry a "Soon" tag; no "See a build guide" link exists.

## Requirements
1. **Intro.** Eyebrow "How it works"; "C1X gives you woodworking plans that fit **your** space. Enter your wall, your ceiling height and the stock you have, and the build resizes to match." (24/34) and "See it in 3D before you buy a board, then build it from a guide drawn to your exact numbers. No math, no guessing, no extra trips to the store." (18/28, muted); at right, the `h2` "Plan it. / Then build it." (the second line orange), right-aligned on wide screens, one block with the text on phones.
2. **The band** (sand background, content column 1320 px): two halves with a dashed orange line and a charcoal pill "Your custom plan becomes your build guide" between them. Each half has a large orange number (01, 02), an `h3` ("Plan", "Build"), a sentence, five feature rows (name left, short note right in mono, hairline between) and one button. On wide screens Plan has text left, figure right; Build has figure left, text right. On phones each half is text then figure, one column.
3. **Plan half.** Sentence: "Size the build to your space. Change the bays, rows, gaps and ceiling height, and the 3D model and drawings redraw as you go." Rows: *Size it* (bays, rows, gaps) · *3D model and drawings* (update live) · *Problems caught early* (before you buy) · *Shopping list and estimate* (your prices) · *Save or share* (one link). Button: orange "Plan your build →" to `/plans` (HA-D5).
4. **Build half.** Sentence: "Every cut, board and step, drawn to your numbers and ready for the shop." Rows: *Cut list* (to 1/16 in) · *Cutting diagram* (every board) · *Numbered steps* (with drawings and 3D) · *Track your progress* (check off as you go) · *Phone or print* (PDF coming soon). In place of the "See a build guide →" button, the plain line "Build guides are coming soon." (not a link) until the Build page exists (HA-D4).
5. **Honest rows (HA-D4).** Each row is either live or "Soon". For 0.4.0 the live rows are *Size it*, *3D model and drawings* and *Problems caught early* (the Plan page epic builds them); every other row shows a "Soon" pill and its note muted. The rows live in one list with a live/soon marker per row so each later release flips its rows with a one-word change and a test update, not a redesign. Rows are flipped by the stories that ship them (0.5 shopping list, estimate, saving; 0.6 cut list, cutting diagram; 0.7 steps, progress; 0.8 print). *Save or share* is "Soon" until saving exists, even though the share link ships in 0.4.0.
6. **FIG_01** is the Drawings part 1 elevation figure for the default build of the first live plan (one configure request, shared with the opener): drawn from the engine's parts, with its width and height lines labelled from the engine's extent text (default build: 91½ in × 84½ in, EP-Tote-Wall TW-GC-01). Frame: drafting-grid panel, vertical label `FIG_01`, caption "FIG_01 · overall elevation of the default tote wall" (not "redraws as you adjust"). If the build can't be drawn, the frame shows "The drawing is taking a break." (MV-D5).
7. **FIG_02** is the finished design's example cutting diagram (one board cut into uprights, one ripped and cut into rails) as a fixed picture with its approved labels, captioned "FIG_02 · example cutting diagram · red dashes are your cuts". It is a picture, not engine output, and the caption says so. Release 0.5 replaces it with the real cut layout by a CR.
8. **Accessibility.** Figures are `figure` with `figcaption`; each drawing has a plain-words label ("Front elevation of the default tote wall, 91½ by 84½ inches" using the engine's text); the vertical `FIG_` labels are decorative; the "Soon" pill is text; number glyphs "01", "02" are decorative.
9. **Phone.** Figures scale to the screen width without sideways scroll at 360 or 375 px; rows wrap their note under the name if they don't fit; buttons at least 48 px.
10. Not in this story: the opener (ST-04), the plan cards and About teaser (ST-06), the elevation figure itself, the real cut layout.

## Assumptions
- The Drawings part 1 elevation figure exists and can be placed in a frame at any width.
- Features shipped in 0.4.0 are exactly: size inputs, live 3D and drawings, Checks, share link (Plan page and Drawings epics).

## Acceptance criteria
1. **ST-05.AC1** Given the page, then "How it works", both intro paragraphs and an `h2` reading "Plan it. Then build it." appear in that order, below the opener.
2. **ST-05.AC2** Given the default-build fixture (TW-GC-01), then FIG_01 is drawn from its parts and its labels read the engine's width and height text for 91.5 in and 84.5 in (`91 1/2"` and `84 1/2"`, drawn as fractions once EP-Configurator ST-07 exists); no other numbers are typed into the page for it. (These are today's inch texts. If EP-Plan-Engine/CR-13 ships first, overall sizes come as feet and inches, for example `7' 7 1/2"`; the expected labels are then the fixture's texts, re-recorded, and rail heights stay in inches.)
3. **ST-05.AC3** Given the figure's build fails, then FIG_01's frame shows "The drawing is taking a break." and the rest of the section is unchanged.
4. **ST-05.AC4** Given the rows list, then exactly the rows *Size it*, *3D model and drawings* and *Problems caught early* are live and the other seven show "Soon".
5. **ST-05.AC5** Given the Build half, then it contains no link and no button, and the text "Build guides are coming soon." appears.
6. **ST-05.AC6** Given FIG_02, then its caption includes the word "example", and the figure has no link.
7. **ST-05.AC7** At 375 × 812 with touch each half reads text then figure, and at 1280 × 800 Plan is text-left and Build is figure-left; no sideways scroll at 360 or 375 px; targets are at least 44 px; the console is clean.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
(filled in by the build agent)

# ST-05: Home: "Plan it. Then build it."

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Story |
| Agent | Front end |
| Status | Draft rewrite to the revised design, not filed. Card #177 keeps the old text until this is filed. |
| Release | 0.4.0 |
| Depends on | ST-04 (FIG_01 follows the opener's build); EP-Drawings ST-03 (the elevation figure this story places on Home); EP-Site-Shell tokens |
| Design refs | Revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`), boards `Home`, `HomePhone`: "How it works" and the Plan / Build band. HA-D3, HA-D13, HA-D15; MV-D5 |

## Intent
To explain in one scroll what C1X does, a plan sized to the user's space and then a guide to build it, with a real drawing of the wall they just resized beside it, so the user can tell what they get before they pick a plan, because the home page has to say what the site is for.

## Definition of done
This story is complete when the home page, below the opener, shows the approved "How it works" text, the "Plan it. Then build it." heading, and the sand band with the Plan half (FIG_01, drawn by the engine) and the Build half (FIG_02, the cutting diagram), with every row shown as designed and no "Soon" tags.

## Verified when
1. Below the opener: "How it works", two paragraphs, and the big "Plan it. Then build it." with the second line in orange.
2. A sand-coloured band holds 01 Plan with FIG_01 and 02 Build with FIG_02, joined by the dashed "Your custom plan becomes your build guide" line.
3. Dragging the opener's handle to 6 bays and scrolling down, FIG_01 shows the 6-bay wall with its new width; no row carries a "Soon" tag.

## Requirements
1. **Intro (Robert's words, as in the revised design).** Eyebrow "How it works"; "C1X gives you woodworking plans for your space. Enter your wall, your ceiling height and the stock you have, and the build resizes to match." (24/34) and "See it in 3D before you buy a board, then build it from a guide drawn to your exact numbers. No guessing, no extra trips to the store." (18/28, muted); at right, the `h2` "Plan it. / Then build it." (the second line orange), right-aligned on wide screens, one block with the text on phones.
2. **The band** (sand background, content column 1320 px): two halves with a dashed orange line and a charcoal pill "Your custom plan becomes your build guide" between them. Each half has a large orange number (01, 02, decorative), an `h3` ("Plan", "Build"), a sentence, five feature rows (name left, short note right in mono, hairline between) and one button where Requirement 4 allows. On wide screens Plan has text left, figure right; Build has figure left, text right. On phones each half is text then figure, one column.
3. **Plan half.** Sentence: "Size the build to your wall. Change the bays, rows, gaps and ceiling height, and the 3D model and drawings redraw as you go." Rows: *Size it* (bays, rows, gaps) · *3D model and drawings* (update live) · *Problems caught early* (before you buy) · *Shopping list and estimate* (your prices) · *Save or share* (one link). Button: orange "Plan your build →" to `/plans` (HA-D5).
4. **Build half.** Sentence: "Every cut, board and step, drawn to your numbers and ready for the shop." Rows: *Cut list* (to 1/16 in) · *Cutting diagram* (every board) · *Numbered steps* (with drawings and 3D) · *Track your progress* (check off as you go) · *Phone or print* (PDF). The design's "See a build guide →" button links to the build guide. It is left off the page until a build guide page exists (HA-D13); the story that ships the build guide adds it. Nothing stands in its place.
5. **Rows are plain (HA-D13).** Every row shows as designed, with no "Soon" tag, no muted note and no live/soon marker. The rows are one list in the component so a later wording change is a one-line edit.
6. **FIG_01** is the EP-Drawings elevation figure of the opener's current build (one shared build from the data service, no request of its own), drawn from the engine's parts with its width and height labelled from the engine's extent text (default build: 91 1/2 in by 84 1/2 in, TW-GC-01) and the rail heights the plan declares. It redraws when the opener's handle changes the build. Frame: drafting-grid panel, vertical label `FIG_01` (decorative), caption "FIG_01 · overall elevation · redraws as you adjust". If the build can't be drawn, the frame shows "The drawing is taking a break." (MV-D5).
7. **FIG_02** is the revised design's cutting diagram for the default tote wall (one board cut into uprights, one ripped and cut into rails, with its labels), placed as a fixed picture with the caption "FIG_02 · cutting diagram · red dashes are your cuts". It doesn't change with the handle. EP-Cut-Optimizer (0.5) replaces it with the engine's real layout by a change request.
8. **Accessibility.** Figures are `figure` with `figcaption`; FIG_01 has a plain-words label built from the engine's text ("Front elevation of the tote storage wall, 91 1/2 by 84 1/2 inches"); FIG_02 has a label that says what it shows; the feature rows are a description list; the vertical `FIG_` labels and the big numbers are decorative.
9. **Phone.** Figures scale to the screen width without sideways scroll at 360 or 375 px; rows wrap their note under the name if they don't fit; buttons at least 48 px tall.
10. Not in this story: the opener (ST-04), the plan cards and About teaser (ST-06), the elevation figure itself (EP-Drawings), the real cut layout (EP-Cut-Optimizer), the build guide.

## Assumptions
- EP-Drawings ST-03's elevation figure can be placed in a frame at any width and drawn from any build the data service holds.
- ST-04 keeps the opener's current build in the shared data service where this section can read it.

## Acceptance criteria
1. **ST-05.AC1** Given the page, then "How it works", both intro paragraphs and an `h2` reading "Plan it. Then build it." appear in that order, below the opener.
2. **ST-05.AC2** Given the default-build fixture (TW-GC-01), then FIG_01 is drawn from its parts and its labels read the engine's width and height text for 91.5 in and 84.5 in; no number for it is typed into the page.
3. **ST-05.AC3** Given the opener's handle moved to 6 bays, then FIG_01 redraws from that build with the new width text, and no extra configure request is made for it.
4. **ST-05.AC4** Given the figure's build fails, then FIG_01's frame shows "The drawing is taking a break." and the rest of the section is unchanged.
5. **ST-05.AC5** Given the rows, then all ten show with their notes as listed above, and no element on the page reads "Soon" or "coming soon".
6. **ST-05.AC6** Given the Build half, then it holds no link or button while no build guide page exists, and FIG_02's caption reads exactly "FIG_02 · cutting diagram · red dashes are your cuts".
7. **ST-05.AC7** At 375 × 812 with touch each half reads text then figure, and at 1280 × 800 Plan is text-left and Build is figure-left; no sideways scroll at 360 or 375 px; targets are at least 44 px; the console is clean.

## Questions
1. FIG_02 shows the default 4-bay wall and doesn't follow the handle, while FIG_01 does. Fine until 0.5 swaps in the real cut layout? This story assumes yes.
2. The Build rows (cut list, cutting diagram, steps, progress, PDF) describe features that arrive in 0.5 to 0.7, so the live site will list them before they work. This story shows them as designed (HA-D13). Keep that, or hold the Build half back until the build guide ships?

## Implementation notes
(filled in by the build agent)

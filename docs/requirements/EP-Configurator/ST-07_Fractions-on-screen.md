# ST-07: Fractions look like fractions on screen

| Field | Value |
|---|---|
| Epic | EP-Configurator |
| Type | Story |
| Agent | Front end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | EP-Model-Viewer ST-04, ST-09, ST-10 (0.3.0). Pairs with EP-Plan-Engine CR-13 (feet and inches), same release; neither needs the other to work. |
| Design refs | EP-Plan-Engine [decisions.md](../EP-Plan-Engine/decisions.md) PE-D5, PE-D24, PE-D26; brand tokens (`--font-mono`) |

## Intent
To draw every length the engine sends as a real fraction on screen (`91½"`, `7' 7½"`, `2⁵⁄₁₆"`), so the user can read sizes at a glance the way a tape measure shows them, because `91 1/2"` in plain text looks like a spreadsheet, not a woodworking plan.

## Definition of done
This story is complete when every length the engine sends that appears on screen (summary values, dimension labels, the tote pop-up) shows its fraction drawn as a fraction, the same way everywhere, readable on phone and desktop, and any other text is shown untouched.

## Verified when
1. On `/tote-wall`, the summary width reads `91½"` with a small raised 1 over a lowered 2, not `1/2`.
2. The width line's label and a tote's pop-up show their fractions the same way.
3. A screen reader reads the plain API text (`7' 7 1/2"`), and copying it gives the plain text.

## Requirements
1. **One shared display step** in the web app (e.g. a component or pipe) turns an API length text into what's drawn. Every place below uses it; no page or viewer code draws fractions its own way.
2. **What counts as a length text:** exactly the forms the engine writes (PE-D5, PE-D24): an optional `-`, then optional feet `F'`, then optional inches `W`, `W N/D` or `N/D` followed by `"`, with a single space between parts. Anything else (counts, `sq ft`, message text, names) is shown exactly as received.
3. **Drawing** (PE-D26): the fraction `N/D` becomes a built-up fraction: numerator small and raised, a fraction slash, denominator small and lowered, in the same font and colour as the text around it. The space between the whole number and the fraction is dropped (`91½"`); the space after the feet mark stays (`7' 7½"`). Every denominator (2, 4, 8, 16) is drawn the same way, so `5/16` looks like `1/2`. Never use the ready-made fraction characters (½ ¼ ¾ ⅛ …): they stop at eighths, so sixteenths would look different (Robert, 2026-12-08).
4. **Plain text kept:** the drawn value's accessible name is the API text unchanged, and selecting and copying it gives that text.
5. **Where:**
   1. Summary single values and table number cells whose unit is `in` or `ft` (EP-Model-Viewer ST-04). Counts and `sq ft` stay as sent.
   2. Dimension line labels from `extent` (EP-Model-Viewer ST-09). Labels must be HTML (not painted into the 3D canvas) so the fraction can be drawn; if ST-09 built them otherwise, change them.
   3. The tote pop-up's sizes (EP-Model-Viewer ST-10).
6. **Phones:** at 375 × 812 the numerator and denominator are each at least 9 px tall and never overlap the next character or the inch mark; nothing reflows sideways.
7. Not in this story: input steppers and notices (ST-01 and ST-04 of this epic use this step when they are written), the cut list and guide (EP-Builds-and-Guide), PDF, metric.

## Examples
These are what the display step must draw (text in → what shows). `½` below means the built-up fraction 1 over 2, never the ready-made ½ character.

| API text | Shows | Note |
|---|---|---|
| `91 1/2"` | 91½" | space before the fraction dropped |
| `7' 7 1/2"` | 7' 7½" | |
| `7' 1/2"` | 7' ½" | PE-D24: no `0` |
| `13 3/8"` | 13⅜" | |
| `2 5/16"` | 2⁵⁄₁₆" | sixteenths drawn like every other fraction |
| `3/4"` | ¾" | |
| `8'` | 8' | no fraction: unchanged |
| `114"` | 114" | unchanged |
| `-1/2"` | -½" | |
| `20 totes` | 20 totes | not a length: unchanged |
| `15.8 sq ft` | 15.8 sq ft | not a length: unchanged |

## Assumptions
- EP-Model-Viewer ST-04, ST-09 and ST-10 are built in 0.3.0 and show the API's `text` fields.
- IBM Plex Mono (the brand's mono font) has superscript-size digits through CSS sizing; no special fraction characters are needed.

## Acceptance criteria
1. **ST-07.AC1** Given each API text in the Examples table, the display step draws exactly the "Shows" column: a built-up fraction for every `N/D`, and the text unchanged where the table says so. Unit tests take the table's cases.
2. **ST-07.AC2** Given the default fixture on `/tote-wall`, the summary's width, height, depth and every rail height draw their fractions with the display step; the tote count text is unchanged.
3. **ST-07.AC3** Given the default fixture, the three dimension labels (EP-Model-Viewer ST-09) and a tapped tote's pop-up (ST-10) draw their fractions with the same display step.
4. **ST-07.AC4** For any drawn length, its accessible name equals the API text exactly, and copying it to the clipboard gives the API text.
5. **ST-07.AC5** Browser tests (EP-Model-Viewer ST-05), both projects: on the phone project each numerator and denominator is at least 9 px tall and doesn't overlap its neighbours; no sideways scroll; no console errors. PR screenshots of the summary, a dimension label and the tote pop-up at both sizes.
6. **ST-07.AC6** No page or viewer code other than the display step contains fraction drawing (a test or a search in review checks it); EP-Model-Viewer ST-02.AC5 (no plan names in viewer code) still passes.
7. **ST-07.AC7** Manual check in UAT (release 0.4.0) on Robert's phone and a desktop: the fractions read clearly in the summary, the dimension lines and the tote pop-up.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes

**Built.** One display step, the `app-length` component (`web/src/app/length/length.ts`), takes an API length text. If it is exactly a length with a fraction it draws the fraction built up (small raised numerator, `/`, small lowered denominator, same font and colour); anything else is shown as received. It is used in three places: the summary line (`plan.html`), the dimension line labels and the tote pop-up (`parts-viewer.ts`). The pop-up now keeps its three sizes as separate texts (wide, deep, tall) so each goes through the step.

**Decisions the story left open**
- *Plain text kept by construction.* The digits and the slash are real characters in the page, and the space before the fraction is kept but drawn at zero size, so copying gives the API text exactly. The drawn value is `role="img"` with `aria-label` = the API text. The slash is the ASCII `/`, not the fraction-slash character, so copy matches.
- *Which texts count as lengths* is decided by the grammar in req 2 alone, not by the summary value's unit. `8 ft`, `20` and `15.8 sq ft` don't match it, so they stay as sent. (Same result as gating on unit `in`/`ft`, one rule less.)
- *A length never breaks across lines* (found in the phone screenshot: `31` and `½" Deep` split over two lines).
- The numerator and denominator are 0.7 em: 9.8 px at the 14 px dimension style, above the 9 px floor.

**Not done, and why**
- *Rail heights.* AC2 names "every rail height" in the summary, but the plan page shows no rail-heights table in this release: only single values are shown in the summary line, and the rail heights are written on the elevation figure (EP-Drawings), which is SVG text and not one of the three places req 5 lists. The display step is ready for table cells when a page shows them; none was added here. Follow-up card #237 (Backlog) for Robert to decide whether the figure's labels should use it.
- Req 5.2 ("labels must be HTML"): ST-09 already built them as HTML, so nothing changed there.

**Tests that prove each AC**
- AC1: `length.spec.ts` `ST07_AC1` (every row of the Examples table, plus text that is not exactly a length).
- AC2: `plan.spec.ts` `ST07_AC2`; `e2e/fractions.spec.ts` `ST07_AC2 ST07_AC5` (summary, tote count unchanged). Rail heights: see above.
- AC3: `e2e/fractions.spec.ts` `ST07_AC3 ST07_AC5` for a dimension label and for a tapped tote's pop-up.
- AC4: `length.spec.ts` `ST07_AC4` (name and copied text for every example); `e2e/fractions.spec.ts` `ST07_AC4` (a real browser selection copies `91 1/2"`).
- AC5: `e2e/fractions.spec.ts`, both projects: each numerator and denominator at least 9 px tall, raised and lowered, no overlap with the slash or the inch mark, one line, no sideways scroll, no console errors (the shared fixture fails the test on one). Screenshots: `test-results/shots/{phone,desktop}-fractions-{summary,dimension,popup}.png`.
- AC6: `web/scripts/no-fraction-drawing.test.mjs` (run by `npm test` and `npm run api:test`); the no-plan-names checks in `api:test` still pass.
- AC7: manual in UAT, Robert.

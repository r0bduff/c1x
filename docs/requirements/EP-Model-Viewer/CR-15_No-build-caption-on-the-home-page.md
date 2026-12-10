# CR-15: No build caption on the home page

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request → ST-08 (home showcase) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.3.0 |
| Depends on | ST-08 (#54, in UAT) |
| Design refs | ST-08 Requirement 3 and its implementation notes (`.build-caption`) |

## Intent
To keep the home page's hero clean by dropping the small caption under the spinning model that names each showcase build and its size (for example "Three by four · 69" wide · 12 totes"), because Robert doesn't want it there (2026-12-10: "Could we make this text go away on the home page. I dont like it.").

## Definition of done
This change is complete when the home page shows no build caption at any size, the showcase still cycles its builds every 6 seconds, and the plan switcher's caption ("01 / 03 · Tote Wall", ST-03) is unchanged.

## Verified when
1. On the UAT home page, at phone and desktop size, no caption appears under or over the model while it cycles through the tote wall builds.
2. The model still changes build every 6 seconds, smoothly and centred (ST-07, ST-08).
3. "01 / 03 · Tote Wall" and the arrows and dots under the model are unchanged.

## What changes
1. **ST-08 Requirement 3 is withdrawn:** no caption below the model; remove `.build-caption`, its pill styling and anything that exists only to fill it.
2. **ST-08 Requirement 6:** the phone requirement no longer mentions the caption; the hero still lets the page scroll through it.
3. **ST-08.AC5** no longer checks a caption. Its browser test must still prove the model changes with each build (for example by watching the configure calls for each preset, or by checking that the drawn picture changes between builds), and the phone checks (a vertical swipe over the hero scrolls; no console errors) stay.
4. **Unit tests:** `ST08_Req3` is removed; ST08_AC1–AC4 stay as they are.
5. Nothing else changes: the cycle timing, which presets are shown, reduced motion, hidden-page pausing, and ST-03's plan switcher and its caption.

## Acceptance criteria
1. **CR-15.AC1** The home page renders no `.build-caption` element (or any other per-build caption) at 375 px or 1280 px, while the showcase cycles.
2. **CR-15.AC2** The ST-08 browser test, renamed for this CR, still fails if the model stops changing builds, and passes at phone and desktop size with no console errors.
3. **CR-15.AC3** ST-03's caption still reads `01 / 03 · Tote Wall` (its existing test passes unchanged).
4. **CR-15.AC4** No other unit or browser test changes except those that only checked the removed caption.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
(filled in by the build agent)

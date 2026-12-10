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
**Built:** the home hero no longer shows a caption naming each showcase build. `pages/home/home.html` drops the `.build-caption` span; `home.css` drops its pill styling and the phone `min-height: 2lh`, and the phone switcher's held-open height goes back to its ST-03 value (74px: arrows, gap and caption). `home.ts` drops `buildCaption` and everything that only fed it: the preset name and headline text on each build, and naming the first build (so reduced motion now keeps nothing from the plan call, but still makes it, as ST08_AC4's unit test expects). The cycle, its timing, pausing, reduced motion and the plan switcher are untouched.

**Decisions the CR left open:**
- The browser test tells builds apart by the viewer's size labels (`.stage .dimension`: width, height, depth), which read the extent the viewer was handed. The four recorded builds differ in at least one of the three (91 1/2" / 69" / 114" / 91 1/2" wide, and "On the wall" is 30" deep), and the test checks that before relying on it. Expected sizes are read from the recorded responses, not copied. Watching configure calls wouldn't do: all presets are configured up front, so they'd still arrive if the cycle stopped.
- The width label on the floor line (ST-06) stays; it's the build's size line from the viewer, not the removed per-build caption.
- Tests that checked the caption alongside other things kept their other checks and lost only the caption line: `ST08_Req4` (no usable preset, no showcase, failed plan call; "uncaptioned" dropped from two titles) and `ST08_AC4` (unit and browser; the browser test now waits for the default build by its size instead of its caption). The phone swipe test waits for the default build the same way.

**Not done / notes:** CR-15's "Verified when" 1–3 are Robert's look in UAT.

**Tests:**
- CR-15.AC1: `home.spec.ts` `CR15_AC1 no caption names the build or its size while the showcase cycles` (three builds, no `.build-caption`, no build name or size words in the switcher); `e2e/home-showcase.spec.ts` `CR15_AC2 …` checks no `.build-caption` and no build name in the opener at each of the four builds, phone (375) and desktop (1280).
- CR-15.AC2: `e2e/home-showcase.spec.ts` `CR15_AC2 the model changes with each build, no caption names it, and the page has no console errors` (four builds in order, both sizes; console errors fail every test through `fixtures.ts`). Checked to fail with the cycle frozen (`at` never advancing): it times out waiting for "Three by four". Phone swipe: `ST08_AC5 phone: a vertical swipe over the hero scrolls the page`, unchanged apart from what it waits for. Screenshots of two builds at both sizes from `screenshot home showcase`.
- CR-15.AC3: `ST03_AC2 … captioned 01 / 03` unchanged and passing; the browser test also checks `01 / 03 · Tote Wall` after the cycle.
- CR-15.AC4: `ST08_Req3` removed; ST08_AC1–AC3 and the other unit and browser tests are unchanged except the caption lines listed above.

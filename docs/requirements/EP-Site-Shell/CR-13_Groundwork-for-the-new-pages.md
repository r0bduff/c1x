# CR-13: Groundwork for the new pages: design tokens and draft sections

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Change request (→ ST-02) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | S |
| Depends on | none |
| Design refs | `docs/design/system/DESIGN-SYSTEM.md` and `c1x-design-tokens.css` (approved 2026-12-14); decisions SS-D18, SS-D19 |

## Intent
To give every 0.5.0 page card the same two building blocks, the approved design system's token additions and a way to draw a section from sample data in UAT only, so the user (Robert, then visitors) can see the whole revised site take shape in UAT while the live site only ever shows what works, because Robert wants the wireframed site built first and wired up later, and nothing on the live site may say "coming soon".

## What changes
- **ST-02** brought in the brand tokens (`web/src/styles/c1x-tokens.css`) and the shared building blocks. It now also takes the design system's additions from `docs/design/system/c1x-design-tokens.css` (garage mode and the new components' tokens), so later cards don't each add their own.
- **New:** a draft mechanism (SS-D18) that the page cards use.

## Definition of done
This change is complete when the design system's token additions are in `web/`, garage mode can be switched on for a page, and a section or page marked as a draft shows its sample, with a "Sample" tag, in UAT and draws nothing (or 404s) in production.

## Verified when
1. In UAT, the test page `/drawing-test` (or a test-only host component) shows a draft section with its "Sample" tag; on production the same build shows nothing there.
2. A draft route opens in UAT and shows the 404 page in production.
3. Switching garage mode on a test page changes the page to the garage colours from the design system, and every existing page looks the same as before.

## Requirements
1. **Tokens.** Add the token additions from `docs/design/system/c1x-design-tokens.css` to `web/src/styles/c1x-tokens.css`, keeping every existing value. Garage mode is `data-theme="dark"` on the page root (the design system's choice; the revised step player's `.c1x-dark` class isn't used). Nothing turns garage mode on yet; EP-Builds-and-Guide ST-04 adds the switch.
2. **Environment.** One signal, "is production", read from the health call the UAT banner already makes (`HealthService`). Until health answers, or if it fails, the value is "production", so the live site never flashes a draft.
3. **Draft section.** A small wrapper (component or structural directive) that takes the live value and a sample: it draws the live value when it is present; otherwise, outside production, it draws the sample with a "Sample" tag (a chip in the design system's tag style, top right of the section, text "Sample", read by screen readers as "Sample data"); otherwise it draws nothing and leaves no gap.
4. **Draft page.** A route guard for draft pages: outside production the route matches; in production it doesn't, so the address falls through to the 404 page (EP-Site-Shell ST-08). Links to a draft page use the same signal and aren't drawn in production.
5. **Samples.** Live in `web/src/app/drafts/samples/`, one file per response field, typed with the field's shape. When a field isn't in the generated client yet, the card that draws it writes a hand-made interface for it next to the sample, named and shaped exactly as the back-end card that adds the field says; that interface is deleted when the generated client has the field.
6. **Phones.** The "Sample" tag fits at 375 px without covering a section's heading.
7. Not in this change: any page or section that uses the mechanism (the page cards do that), and the garage mode switch.

## Assumptions
- The health endpoint returns `environment` (EP-Release-Pipeline ST-01), and production says `Production`.
- SS-D18 and SS-D19 stand.

## Acceptance criteria
1. **CR-13.AC1** Given the token file, when compared with `docs/design/system/c1x-design-tokens.css`, then every token in the design system's file is defined with the same value, and every token that was in `c1x-tokens.css` before is unchanged.
2. **CR-13.AC2** Given a page with `data-theme="dark"` on its root, then its background and text use the garage values from the design system.
3. **CR-13.AC3** Given health reports `Production`, when a draft section has no live value, then nothing is drawn and the section takes no space.
4. **CR-13.AC4** Given health reports `UAT`, when a draft section has no live value, then its sample is drawn with a "Sample" tag, at 375 × 812 and 1280 × 800.
5. **CR-13.AC5** Given any environment, when the live value is present, then it is drawn and no "Sample" tag shows.
6. **CR-13.AC6** Given health hasn't answered yet, then draft sections draw nothing.
7. **CR-13.AC7** Given health reports `Production`, when a visitor opens a draft route, then the 404 page shows; given `UAT`, the draft page shows.

## Questions
(none)

## Implementation notes

**Built**
- Tokens: every token from `docs/design/system/c1x-design-tokens.css` is now in `web/src/styles/c1x-tokens.css` with the same value (grid, treated, scrim, spaces 12/20, layout, button ladder, `--garage-type-step`, and the garage block's grid and type-step values). Nothing existing changed; `--grid-fine` stays beside the new `--grid-minor`. Garage mode is `data-theme="dark"`; the `.c1x-dark` class is not added. Nothing turns it on.
- Environment: `HealthService.isProduction` (true until health answers, if it fails, or if it says Production in any case), `showDrafts` (its opposite; page cards use it for draft links with `@if`), and `settled` (resolves once health has answered or failed).
- `app-draft-section` (`web/src/app/drafts/draft-section.ts`): inputs `live` and `sample`, the body is an `ng-template` that receives the value. The "Sample" tag is the shared `chip chip-shop` in its own row above the section, right aligned, so it never covers a heading on a phone; it reads as "Sample data".
- `draftRoute` (`draft-route.ts`), a `canMatch` guard. It waits for health to settle, so a deep link to a draft page in UAT is not turned away while the environment is unknown; in production, or if health fails, it doesn't match and the address falls to the 404.
- Test page `/draft-test` (a draft page itself, so it 404s in production). Its routes and page can go when a real page uses the mechanism. `drawing-test` was left alone.
- `web/src/app/drafts/samples/` exists with a README; no samples yet (the page cards write them).

**Decisions the story left open**
- Waiting for health in the guard (above) is my reading of AC7 for UAT deep links.
- A missing `environment` in a health answer counts as production.
- The "Sample" tag takes one row above the section instead of floating over its corner, to meet requirement 6.

**Not done:** the garage mode switch and any page using the mechanism (requirement 7). `docs/design/brand/c1x-tokens.css` and `tokens.json` were not touched; the story names only the web file.

**Proof by acceptance criterion**
- AC1: `CR13_AC1_light_tokens_match_the_design_system` and `CR13_AC1_garage_tokens_match_the_design_system` (`web/scripts/tokens.test.mjs`, run by `npm test`); existing values are unchanged because the edit only adds lines.
- AC2: `CR13_AC2_garage_mode_uses_the_garage_colours` (`web/e2e/drafts.spec.ts`).
- AC3: `CR13_AC3_production_with_no_live_value_draws_nothing` (`draft-section.spec.ts`), `CR13_AC3_AC4_…` (`health.service.spec.ts`), `CR13_AC3_AC7_production_draws_nothing_and_the_draft_route_is_a_404` (e2e).
- AC4: `CR13_AC4_UAT_draws_the_sample_with_a_Sample_tag` (e2e, phone and desktop; screenshots `test-results/shots/<size>-drafts.png`) and the unit test of the same name prefix.
- AC5: `CR13_AC5_a_live_value_is_drawn_with_no_tag` (unit) and the live section in the AC4 e2e test.
- AC6: `CR13_AC6_is_production_until_health_answers`, `CR13_AC6_stays_production_if_health_fails` (unit) and `CR13_AC6_AC7_until_health_answers_…` (e2e).
- AC7: `CR13_AC3_AC7_…` (production 404) and `CR13_AC6_AC7_…` (UAT shows the page), e2e.

# CR-11: Remove the tip jar

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Change request (→ ST-02, ST-06, EP-Builds-and-Guide/ST-02, ST-03) |
| Agent | Front end |
| Size | S |
| Release | 0.6.0 |
| Depends on | none |
| Design refs | HA-D17 (replaces HA-D8 and the 2026-12-15 "tip jar stays visible" call); design system §6, §8.1 and the Blade card row |

## Intent
To take the tip jar off the site everywhere, so no page asks for a tip or says the tip jar is coming, because Robert has taken the tip jar out of scope.

## What changes
- **ST-02** (About) and **ST-06** (Home) show the coffee card ("Free to use. Fueled by coffee.", with "The tip jar opens soon." in place of a button). **EP-Builds-and-Guide ST-02** (build page finish line) and **ST-03** (step player finished screen) show it too. All four now show nothing in its place, and the `#coffee` anchor is gone.
- The coffee card component and the empty tip link setting are deleted.
- The design system no longer has a tip link or a coffee card.

## Already built, kept as is
The footer (it already has no "Buy me a coffee" button, EP-Paid-Plans ST-05), the About story, photo and questions box, Home's story and "More about C1X" link, the build page's next plans and "Built it? Send a photo", the step player's next plans and "Built for:" stamp.

## Definition of done
This change is complete when no page of the site shows a coffee card, a tip button, the words "tip jar" or "coffee", or links to `/about#coffee`, and each page closes up where the card was.

## Verified when
1. Home, About, a build page's finish line and the step player's finished screen show no coffee card, at phone and desktop size.
2. Each of those pages closes up with no empty gap or empty column where the card was.
3. Searching the built site's text for "tip jar" and "coffee" finds nothing.

## Requirements
1. **Delete** `web/src/app/about/coffee-card.ts`, `.html`, `.css` and `tip-url.ts`, and every `<app-coffee-card>` and its import: Home (`home.html`, `home.ts`), About (`about.html`, `about.ts`), build page (`build.html`, `build.ts`) and step player (`steps.html`, `steps.ts`).
2. **Close up the layouts.**
   - Home: the "About C1X" section's story takes the section's full width on desktop, as it does on a phone; remove `.coffee-slot`.
   - About: the order on a phone is story, photo, questions; on desktop the photo stays beside the story and the questions box, which shared a row with the card, spans the full width below them; remove `.coffee-slot` and update the layout comment at the top of `about.css`.
   - Build page finish line and step player finished screen: the next plans (or nothing, when there are none) and the stamp or photo link follow directly.
3. **Words.** Update `about.ts`'s summary comment to "Robert's story and the support address". No other copy changes.
4. **Design system.** In `docs/design/system/DESIGN-SYSTEM.md`, remove "Buy me a coffee" and the tip line from the footer row (§6) and the footer bullet (§8.1), remove the "Tip link" rule row, and change the Blade card's use from the coffee card to "dark slabs (Unlock card, estimate bar)". Leave the `--radius-lg` and tint rows alone except where they name the coffee or tip card, which drop that word.
5. **Tests.** Remove the coffee-card unit tests and the e2e assertions on the card (`about.spec.ts` ST02_AC2, AC3 and the coffee entries in AC5 and AC6, and the coffee checks in `home-plans.spec.ts`, `build-steps.spec.ts` and `steps.spec.ts`). Add one e2e test per page (Home, About, build page finish line, step player finished screen) at 375 × 812 with touch and 1280 × 800 that the page has no element with id `coffee`, no text "tip jar" and no link to `/about#coffee`. Update committed screenshots that change.
6. Not in this change: the footer (already without a tip button), any money or Stripe code (the tip jar never had any), the About story's words (CR-10).

## Assumptions
- EP-Paid-Plans ST-05's footer (no "Buy me a coffee") is merged in `release/0.6.0`.

## Acceptance criteria
1. **CR-11.AC1** Given Home, About, a build page and the step player's finished screen at 375 × 812 with touch and 1280 × 800, then none has an element with id `coffee`, the text "tip jar" or "Fueled by coffee", or a link to `/about#coffee`.
2. **CR-11.AC2** Given Home at 1280 × 800, then the "About C1X" story spans the section's content width with no empty column beside it.
3. **CR-11.AC3** Given About at 375 × 812, then the blocks are story, photo, questions in that order; at 1280 × 800 the photo sits beside the story and the questions box spans the full content width below them.
4. **CR-11.AC4** Given the web project, then no file named `coffee-card.*` or `tip-url.ts` exists, and `ng build` and every test pass.
5. **CR-11.AC5** Given `DESIGN-SYSTEM.md`, then it has no "Buy me a coffee", "tip jar" or "Tip link" text.

## Questions
(none)

## Implementation notes
**Built.** The coffee card component and the tip link file are deleted, and Home, About, the build page's finish line and the step player's finished screen no longer draw it. Home's About story fills the section; on About the questions box spans both columns under the story and photo; the finish line's two-column wrapper is gone. The design system's footer, rule, Blade card and Q7 rows no longer mention a tip.

**Left open by the story, my call.**
- Home's story paragraph lost its 560 px cap, so it really does span the section (AC2). On desktop its lines are long.
- "Your next build" on the finish line now has the whole row, so its plan cards sit side by side on desktop (one card takes the full row). Only free plans are live in the test data, so this was not seen on screen.
- The design system's row Q7 ("Tip anchor and label") was removed whole.

**Tests.** `web/e2e/no-tip-jar.spec.ts`, phone and desktop: AC1 `CR11_AC1_…` (Home, About, finish line, finished screen), AC2 `CR11_AC2_…`, AC4 `CR11_AC4_…` (plus the build and test run), AC5 `CR11_AC5_…`. AC3 `CR11_AC3_…` in `web/e2e/about.spec.ts` and `about.spec.ts` (source order). Screenshots: `test-results/shots/<size>-cr11-*.png`. No committed screenshots changed. Full browser suite: 602 passed, 56 skipped.

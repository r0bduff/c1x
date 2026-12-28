# ST-02: Plans and Show us your build in the ink look

| Field | Value |
|---|---|
| Epic | EP-Ink-Look |
| Type | Story (changes EP-Home-and-About ST-03, CR-07, CR-09, CR-12 on the Plans page; EP-Site-Shell ST-17's layout) |
| Agent | Front end |
| Size | M |
| Release | 0.7.0 |
| Status | Built first, written after (#561); tracked on the board |
| Depends on | ST-01 |
| Design refs | SS-D27, HA-D19; the redesign mockup's Plans and Show us your build boards |

## Intent
To show every plan as an ink drawing with the sale in plain words and one way in, "Plan this project", and to give Show us your build the same look, so the Plans page sells the whole catalog and a builder knows what the 50% code gets them.

## Definition of done
This story is complete when the Plans page and Show us your build are in the ink look, with every card, filter, My plans row and form working as before.

## Verified when
1. On UAT, every plan card shows its ink drawing and a "Plan this project" button, and the free plan's card is as wide as the page.
2. A device with a saved build sees "You're on step 4 of 18" (or its own step) in My plans; a device with none is pointed to Get my plans back.
3. Show us your build sends a build as before, with the four notes about the code under the form.

## Requirements
1. **Plan cards** as HA-D19: an ink drawing in place of the 3D still; the free plan's card as wide as the page; a sale reads "New project 50% off" on the picture and "50% off for a limited time" under the price; every button says "Plan this project"; a plan this device owns says "Purchased" in place of a price. Off the card: area, "Built and tested", counts on the filter, "Unlock".
2. **A plan with no drawing file** shows its default build's 3D still, asked for once, so adding a plan needs no change here.
3. **My plans** shows the step the builder is on ("You're on step 4 of 18"). A device with no plans is pointed to Get my plans back.
4. **The offer.** "Show us your build" closes the page while the offer is on.
5. **Show us your build** keeps its form, checks and messages in the new layout. The four notes about the 50% code are the mockup's words:
   - "We'll email your code for 50% off to the email we have attached to your plans. Your email will never be shown on the site or to the public in any way."
   - "Each code is a one time use. Your 50% discount applies to your entire order with no limit on the number of plans you purchase."
   - "Your 50% off discount is not shareable, it only applies to the email you have on file. You may share your build to receive a discount code once for each plan you have completed."
   - (and the opener) "Share some pictures of your build with us and we'll give you 50% off your next purchase!"
6. The plan and build pages keep the older card (HA-D19).
7. Not in this story: making the server keep the code to the email on file, or apply it to a whole order (see the epic's "Open before 0.7.0 goes live").

## Assumptions
- `GET /api/v1/plans` gives each plan's name, price, sale and drawing; ST-01's drawings are in `web/public/drawings/`.

## Acceptance criteria
1. **ST-02.AC1** Given the tote wall card, then it shows its drawing, name, blurb, skill, time and a "Plan this project" button, and a click on the picture opens the plan page.
2. **ST-02.AC2** Given four plans at 1280 wide, then three cards sit across under a free card as wide as the page; at 360 and 375, one column with nothing wider than the screen.
3. **ST-02.AC3** Given a plan with no drawing file, then its card asks for its default build once and draws a still, and no card keeps a live 3D surface.
4. **ST-02.AC4** Given a paid plan this device owns, then its card says "Purchased" with no price.
5. **ST-02.AC5** Given a device with no plans, then My plans points to Get my plans back.
6. **ST-02.AC6** Given Show us your build, then the form sends exactly as EP-Site-Shell ST-17 says, and the four notes read as Req 5.

## Questions
(none)

## Implementation notes
Built in #561 from the redesign mockup, before this story was written. Checks: `plans.spec.ts` (ST03_AC1 with HA-D19: AC1; ST03_AC6: AC2; "only a plan with no drawing asks for its default build, once" and ST01_AC6: AC3), `plan-price.spec.ts` (AC4), `plans-recovery.spec.ts` (AC5), `share-build.spec.ts` and `share-offer.spec.ts` (AC6), and the unit tests in `plans.spec.ts`.

# CR-12: "First build" becomes the New project discount

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Change request (→ CR-09, EP-Plan-Engine CR-33) |
| Agent | Front end (one line in the API) |
| Size | XS |
| Release | 0.7.0 |
| Depends on | none |
| Design refs | HA-D18; PRODUCT-RULES 17 |

## Intent
To call the half price on plans we haven't built yet the "New project discount", and to say plainly why it's half price, because "First build" doesn't tell a buyer what they get.

## What changes
- **CR-09 Req 3:** the card's "First build" pill reads "New project".
- **CR-33 Req 5:** the price note "Half off until the first build is done" becomes "New project discount: half off until we've built it ourselves or 5 customers have."

## Already built, kept as is
Prices, the half-off rule and when it ends, the struck full price, the "Built and tested" stamp, and the names in the code and the API (`FirstBuild`, `firstBuild`), which no visitor sees.

## Definition of done
This change is complete when no page says "First build" and a plan we haven't built shows the new pill and note.

## Verified when
1. On UAT, the power tool wall and the cold frame show "New project" on their cards and the new note by the price, at the same price as before.
2. The file cabinet workbench still shows "Built and tested" at full price with no note.

## Requirements
1. **Pill.** "New project", in the same place and style, wherever a paid plan's card shows.
2. **Note.** Exactly the words above, from the one place the API works it out.
3. **Tests and samples** that hold the old words change with them.
4. Not in this change: renaming the code or the API value, any price change, or a different badge for "Built and tested".

## Assumptions
- The note stays with the pill's meaning: it is what tells a buyer that we haven't built the plan ourselves.

## Acceptance criteria
1. **CR-12.AC1** Given a paid plan with `build` `firstBuild`, then its card shows "New project" and not "First build".
2. **CR-12.AC2** Given the same plan's detail, then `priceNotes` is exactly ["New project discount: half off until we've built it ourselves or 5 customers have."], and the buy panel shows it.
3. **CR-12.AC3** Given `builtAndTested`, then there is no pill or note about a new project, and the "Built and tested" stamp is unchanged.
4. **CR-12.AC4** Given the plan prices before and after, then they are the same.
5. **CR-12.AC5** Given the longer note at 375 × 812, then it wraps inside the buy panel with no sideways scroll.

## Questions
(none)

## Implementation notes
The shared `PlanCard` pill reads "New project", so every place a paid card shows gets it. The new note replaces the old one in `PlanDetailDto`, the one place the API works it out. The buy panel already wraps it, so no style changed. Test samples that held the old words now hold the new ones. Code names, the API value and prices are unchanged.

Tests: `CR12_AC1` and `CR12_AC3` in `plan-cards.spec.ts`; `CR12_AC2`, `AC3` and `AC4` in `PlanPricingApiTests`; `CR12_AC2` and `AC5` in `e2e/plan-price.spec.ts` (phone and desktop). The real UAT check follows deployment.

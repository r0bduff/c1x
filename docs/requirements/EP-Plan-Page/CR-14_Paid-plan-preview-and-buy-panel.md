# CR-14: Paid plan preview and buy panel

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Change request (→ ST-01, CR-10, CR-11) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | M |
| Depends on | EP-Site-Shell CR-13 (drafts), CR-14 (resend page); EP-Plan-Engine CR-20 (UAT serves unreleased plans); CR-10, CR-11, CR-12 |
| Design refs | `docs/design/revised/PowerToolWall.dc.html` and `PowerToolWallPhone.dc.html` (preview before buying), `PowerToolWallPlan.dc.html` and `PowerToolWallPlanPhone.dc.html` (after buying); design system; release plan items 44, 45, 46; Robert, 2026-12-14: a paid plan's planning page matches the free plan's, and no cut list dimensions show before unlock |

## Intent
To draw a paid plan's page as the boards show it, the same planning page as the free plan plus the "The plan" buy panel, What's in the plan, a Check first note, a corrections link and the after-buying states, so 0.7.0's payments only have to wire the buy and unlock into a page that already exists, because Robert wants the wireframed site built first, and a paid plan must look like the free one with a price, not a different product.

## What changes
- **ST-01, CR-10, CR-11** built the plan page for the free plan. A plan whose detail has a `price` above 0 now draws the paid states on the same page, with no second page component.
- Paid plans are only served on UAT (EP-Plan-Engine CR-20) until 1.0.0, so these states are only seen there. The buy and resend actions are action drafts (SS-D18) until the 0.7.0 money epic (BUILD-ORDER row 16a) wires them.

## Definition of done
This change is complete when, on UAT, a paid plan's page shows the preview state from the board with its buy panel, and a "Sample owned" switch on UAT shows the after-buying state, at phone and desktop size, with no buy request sent and nothing changed for the free plan.

## Verified when
1. On UAT, the power tool wall's page (or any served paid plan) shows the buy panel with its price, What's in the plan, and the corrections link; the tote wall's page shows none of these.
2. Pressing the buy button on UAT sends nothing and says "Coming in a later release".
3. With the UAT owned switch on, the page shows the owned line and "Start building →" and hides the buy panel.

## Requirements
1. **When.** The paid states draw when the plan detail's `price` is above 0. The free plan's page is unchanged.
2. **Same page.** Everything CR-10 to CR-13 draw also draws for a paid plan: top row, At a glance, model, size panel, dimensions, How it goes together, shopping list, tools, and so on, so the planning page matches the free plan's (Robert, 2026-12-14).
3. **Preview limits.** Before buying, the size panel offers the common sizes only (CR-11 Req 2): the steppers and "More options" are replaced by the line "Buy the plan to size it to your space." The model, dimensions and shopping list follow the chosen common size. No cut list or part dimensions show anywhere on the page (the cut list lives on the build page, which a preview doesn't link to), and "Start building →" doesn't show. The server lock that stops an unpaid visitor getting them is 0.7.0's; this card only doesn't draw them.
4. **Watch it build preview.** The model's step player (EP-Model-Viewer CR-16) shows only the first two steps before buying, then "Buy the plan to see every step." (Changed 2026-12-28, DF-013: a plan that draws its own steps plays the whole assembly, then "Get the plan for the instructions.")
5. **The plan.** A panel, beside the model on desktop and after the size panel on phones: heading "The plan", the price written with cents (`$10.00`; Robert 2026-12-15: prices carry cents, like $7.50). Today's `price` is whole dollars; the money epic moves it to cents, and the page reads whichever the generated client has, always showing two decimals, any price notes the plan detail sends (a list of short lines, e.g. "Half off until the first build is done"; a display draft until the money epic sends them), the buy button labelled "Buy the plan · {price}", the Stripe and refund text exactly as the board has it, and "Bought it already? Resend my link" linking to `/resend` (a draft page, EP-Site-Shell CR-14). The buy button is an action draft.
6. **Check first.** When the plan detail sends a caution (`caution: { title, items }`, from the 0.7.0 money epic), a box with its title and items under the buy panel, e.g. what a wall must be to hang the plan. A display draft until the field exists; the sample is the board's.
7. **What's in the plan.** The board's list of what the buyer gets (big number and text per item) from the plan detail's `includes` (the 0.7.0 money epic); a display draft until then.
8. **Corrections.** The line "Any fixes to this plan are listed on Corrections." linking to `/corrections#{plan id}` (EP-Site-Shell CR-14). A draft link, so not drawn in production until that page is live.
9. **After buying.** When the page knows the visitor owns the plan (0.7.0; on UAT, a "Sample owned" toggle in the top row, outside production only), the buy panel is replaced by the owned line ("You own this plan."), the size panel opens fully, and "Start building →" shows. Until 0.7.0 the owned state is only reachable by the UAT toggle.
10. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800, against the Phone boards.
11. Not in this change: payments, the unlock, the server lock, the resend email, prices or price rules worked out in the front end (the price and its notes come from the server).

## Assumptions
- At least one paid plan generator is served on UAT during 0.5.0. If none is, a sample paid plan detail in `web/src/app/drafts/samples/` drives the page on the draft route `/drafts/paid-plan`, and the card is checked there.

## Acceptance criteria
1. **CR-14.AC1** Given a plan detail with `price` 0, then no paid state draws and the page is unchanged.
2. **CR-14.AC2** Given a paid plan, then "The plan" shows the price with cents, the buy button, the Stripe and refund text and the resend link.
3. **CR-14.AC3** Given a paid plan not owned, then the size panel shows only common sizes, no cut list or part dimensions show, and "Start building →" isn't drawn.
4. **CR-14.AC4** Given a paid plan not owned, then the step player stops after two steps with "Buy the plan to see every step."
5. **CR-14.AC5** Given UAT, when the buy button is pressed, then no request is sent and it says "Coming in a later release".
6. **CR-14.AC6** Given UAT with "Sample owned" on, then the owned line shows, the buy panel is gone and the full size panel and "Start building →" show; given production, the toggle doesn't exist.
7. **CR-14.AC7** Given 375 × 812, then the paid states follow the Phone board's order.

## Questions
(none)

## Implementation notes
**Built** (front end, `web/`)
- `pages/plan/plan.ts`, `.html`, `.css`: the one plan page draws the paid states when the plan detail's `price` is above 0 (`paid`). `preview` = paid and not owned. In the right column, after the size panel: the corrections line, then "The plan" buy panel (price as `$10.00` from the whole-dollar `price` the client has today, price notes, "Buy the plan · $10.00", the board's Stripe and refund text, "Resend my link" to `/resend`), then the "Check first" box. "What's in the plan" runs under both columns. On a phone the `order` classes give: model, size panel, corrections line, buy panel, Check first, What's in the plan, Dimensions.
- Preview limits: `showBuild` is false while previewing, so the Build step, both "Start building →" buttons and CR-13's "Ready to build" card don't draw. `PlanSettings` has a new `preview` input: common sizes stay, the steppers and "More options" are replaced by "Buy the plan to size it to your space." The model, dimensions and shopping list follow the chosen common size as before. The page draws no cut list anywhere (it never did).
- Watch it build: `PartsViewer` has a `watchLimit` input (2 in preview). It plays only those steps, the captions still say "Step n of 15" (`total` passed down through `parts-scene` and `model-stage` to `watchSteps`), and when play ends the caption line reads "Buy the plan to see every step."
- UAT switch: "Sample owned" in the top row (paid plans, outside production only). On: the buy panel becomes "You own this plan.", the size panel opens, Start building and the Build step show, Watch it build plays every step.
- Drafts (SS-D18): `drafts/samples/paid-plan.ts` has the hand-made `priceNotes`, `caution` and `includes` shapes and samples; each shows its sample with the "Sample" tag until the plan detail sends the field. The buy panel (its button and resend link are actions) and the corrections link draw only outside production.
- No paid plan generator is served, so the draft route `/drafts/paid-plan` (404 in production, nothing links to it) draws the first live plan as a paid plan at a sample price (the story's Assumption). Page code names no plan.

**Decisions the story left open**
- Buy panel, corrections link and sample boxes are hidden in production; the preview limits themselves are not (a paid plan is never sized or built without buying, whatever the environment).
- "Check first" shows before and after buying; "What's in the plan" only before.
- `ModelStage.watch` now also plays when no step adds a part but some step works on parts. Without it the tote wall's first two steps (cut-list steps that add nothing) would play nothing.
- Kicker for a paid plan reads `$10 · area` (CR-10's wording), from the list's price, or the sample's.

**Not done / notes**
- The tail's PDF box (CR-13) still shows in preview and its text names the cut list; nothing in this card changes it (the download is an action draft). Worth a look when 0.7.0 locks downloads.
- The price is read as whole dollars (`$${price.toFixed(2)}`); when the money epic moves it to cents the client type changes and this one line moves with it.

**Tests that prove each AC**
- AC1: `plan.spec.ts` `CR14_AC1…`. AC2: `CR14_AC2…`, `CR14_Req5…`, and `e2e/paid-plan.spec.ts` `CR14_AC2 AC3 AC7…`.
- AC3: `plan.spec.ts` `CR14_AC3…`; e2e same test. AC4: `model-stage-watch.spec.ts` `CR14_AC4…`, `plan.spec.ts` `CR14_AC4…` (limit 2, then none), e2e `CR14_AC4…` (plays, then the buy line).
- AC5: `plan.spec.ts` `CR14_AC5…`, e2e `CR14_AC5…` (no non-GET request). AC6: `plan.spec.ts` `CR14_AC6…` (UAT and production), e2e `CR14_AC6…` (owned; production 404).
- AC7: e2e `CR14_AC2 AC3 AC7…` checks the Phone order at 375 × 812 touch and the desktop column at 1280 × 800; screenshots `test-results/shots/{phone,desktop}-paid-plan{,-owned}.png`.

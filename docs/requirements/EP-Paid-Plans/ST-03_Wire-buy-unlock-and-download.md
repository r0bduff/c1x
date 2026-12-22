# ST-03: Buy and own a plan on the plan page

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story (→ EP-Plan-Page CR-14, CR-15) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 |
| Depends on | ST-01, ST-02; EP-Plan-Engine CR-33 |
| Design refs | boards `PowerToolWall`, `Workbench`, `ColdFrame` and their `…Plan`, `…Build` and Phone boards; PA-D2 to PA-D6, PA-D17, PA-D24; SS-D18 (a wiring card removes the draft flag) |

## Intent
To make Buy work and the owned state real on the paid plan page 0.5.0 drew, so a visitor can pay and land straight back in the plan, owned, because the "Coming in a later release" drafts and the UAT "Sample owned" toggle stand in for something that now exists.

## What changes
- **EP-Plan-Page CR-14**'s buy button, price notes, What's in the plan and Check first were drafts: they now use the server's fields (CR-33) and lose their draft flags. The UAT "Sample owned" toggle is removed; owned comes from plan detail `owned`.
- **New:** one shared device-key helper in `web/src/app/core/` that keeps `c1x-device` in local storage and adds `X-Device-Key` to every API request.
- **The `/drafts/paid-plan` route** goes; the three paid plans are served at `/:planId` like the tote wall.
- The Dec 15 version's `/unlocked` page, PDF download and unlock token are dropped (PA-D24; PDF in 0.7.0).

## Already built, kept as is
Every section of the plan, build and step pages, the address rules, the locked preview drawing (CR-15). No price is worked out in the browser.

## Definition of done
This change is complete when, on UAT in Stripe test mode, a visitor can press Buy, pay, come back to the same plan at the same size owned, start building, and see the plan stay owned after a reload.

## Verified when
1. On UAT, buying the power tool wall with Stripe's test card returns to its plan page showing the owned state and "Start building →".
2. Reloading keeps it owned; a private window shows the locked preview.
3. The buy panel shows the price with cents and the full price struck through for a first-build plan.

## Requirements
1. **Device key.** The helper reads `c1x-device`, sends it as `X-Device-Key` on every request through the plans service and the generated client, and stores any `deviceKey` an answer returns (claim, confirm, save build). When storage is blocked, the key lasts for the visit. The key is never put in an address or shown.
2. **Buy.** "Buy the plan · {price now}" calls checkout (ST-02) with the page's query and sends the browser to the returned address. Busy state while waiting; on an error, "Checkout didn't open. Try again." and the page stays. A 409 (already owned) reloads plan detail.
3. **Back from Stripe.** When the plan page opens with `session_id` in its address, it calls claim, then replaces the address without `session_id`. On 202 it shows "Confirming your payment…" in the buy panel and retries every 2 s for up to 30 s, then "Your payment is still confirming. Your link is on its way by email." On success it reloads plan detail and configure, and shows a one-line note above the plan, "You own this plan. We've emailed your link too." with order number. On 404, the page stays as it was.
4. **Owned and locked.** Plan detail `owned` draws the owned state (the `…Plan` boards: customize, cut list, shopping list, "Start building →"); configure `locked` draws the preview (CR-15). A size change before buying updates the locked preview like any other change.
5. **Order number.** On an owned plan's build page, the header shows "Order {order number}" from `GET /api/v1/me`.
6. **Buy panel facts live.** Price notes, What's in the plan and Check first draw from CR-33's fields; prices with cents from `priceNowCents`, with the full price struck through when they differ; "Already bought? Get my plans back" links to `/resend`.
7. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800.
8. Not in this change: Confirm your email, Get my plans back and the My plans row (ST-08), saving progress (ST-10), the PDF (0.7.0).

## Assumptions
- Stripe test mode and Mailpit are set up on UAT (epic, Needs from Robert).

## Acceptance criteria
1. **ST-03.AC1** Given a paid plan not owned, when Buy is pressed, then checkout is called with the page's query and the browser goes to the returned address.
2. **ST-03.AC2** Given the plan page opened with `session_id` and a claim answering 202 then 200, then it waits, stores the device key, removes `session_id` from the address and draws the owned state.
3. **ST-03.AC3** Given a stored device key, then every API request carries `X-Device-Key` and no page address holds it.
4. **ST-03.AC4** Given a paid plan not owned, when the size changes, then the page draws the new locked preview and no lock error shows.
5. **ST-03.AC5** Given a first-build plan, then the panel shows the price now with cents, the full price struck through and the price note, with no Sample tag.
6. **ST-03.AC6** Given production, then the "Sample owned" toggle and `/drafts/paid-plan` don't exist.

## Questions
(none)

## Implementation notes
- Paid plans use their regular plan addresses. The buy panel reads the catalog price, price notes, contents and caution. The build header looks up the order for the owned plan in /api/v1/me.
- The shared device interceptor applies to same-site API requests and accepts keys returned by claim, confirm and save-build responses. It keeps a key in memory if storage is blocked.
- Checkout uses the current design query. The return claim keeps the size, removes the session ID after the first reply, and retries pending claims every two seconds for up to 30 seconds. Checkout conflicts and successful claims reload the plan and design. Sizing waits for that reload so an older configure reply cannot restore the locked preview.
- Phone and desktop Playwright tests in [paid-plan.spec.ts](../../../web/e2e/paid-plan.spec.ts) cover AC1 checkout and redirect, AC2 pending claim and persistent ownership, AC3 request headers and blocked storage, AC4 resizing the locked preview, AC5 live prices and facts, and AC6 the removed draft route and toggle. The plan unit tests also cover checkout failure, 409 refresh and a missing claim.
- While the first payment claim is still pending, Share shows the chosen size without the checkout session ID. The AC2 browser test holds the claim until it has checked the link, then returns success. The plan unit test covers a missing claim separately.
- UAT still needs a Stripe test purchase with the power tool wall catalog entry and Mailpit. Browser tests use recorded plan data and test responses for checkout and claim. The /resend link is in place, with its production page tracked in ST-08.

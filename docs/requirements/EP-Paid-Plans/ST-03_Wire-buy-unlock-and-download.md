# ST-03: Buy, unlock and download: wire the paid plan page

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story (→ EP-Plan-Page CR-13, CR-14; EP-Builds-and-Guide ST-01) |
| Agent | Front end |
| Size | M |
| Release | 0.7.0 |
| Depends on | ST-01, ST-02; EP-Plan-Engine CR-33; EP-Builds-and-Guide ST-08 |
| Design refs | `docs/design/revised/PowerToolWall.dc.html`, `PowerToolWallPhone.dc.html`, `PowerToolWallPlan*.dc.html`, `PowerToolWallBuild*.dc.html`, `Unlocked.dc.html`, `UnlockedPhone.dc.html` (back from checkout: done, confirming and slow); PA-D2 to PA-D6; SS-D18 (a wiring card removes the draft flag) |

## Intent
To make the buy button, the owned state and "Download the PDF" work on the page 0.5.0 already drew, so a visitor can buy a plan, land back on it unlocked, open it on another device from their link, and download their PDF, because until now those were drafts that said "Coming in a later release".

## What changes
- **EP-Plan-Page CR-14**'s buy button, price notes, What's in the plan and Check first were drafts: they now use the server's fields (CR-33) and lose their draft flags. Its UAT "Sample owned" toggle is removed; the owned state comes from the server.
- **EP-Plan-Page CR-13**'s "Download the PDF" button calls the PDF endpoint; its draft flag is removed for the download (email stays with ST-05).
- **New routes:** `/unlocked` (back from Stripe) and `/unlock/:token` (the link from an email).

## Already built, kept as is
Every section of the plan, build and paid pages, the shared plans service and the address rules. No price is worked out in the browser.

## Definition of done
This change is complete when, on UAT in Stripe test mode, a visitor can press Buy, pay, come back to the plan unlocked with their order number, reopen it from their unlock link in another browser, and download the PDF, and the plan page shows the server's price notes, What's in the plan and Check first.

## Verified when
1. On UAT, buying the power tool wall with Stripe's test card returns to `/unlocked`, then to the plan page showing "You own this plan." and "Start building →".
2. Opening the unlock link in a private window unlocks the plan there too.
3. "Download the PDF" downloads the PDF for the size on the page.

## Requirements
1. **Buy.** "Buy the plan · {price}" calls checkout (ST-02) with the page's query and sends the browser to the address it returns. While waiting the button shows a busy state; on an error it shows "Checkout didn't open. Try again." and stays on the page.
2. **Back from Stripe.** `/unlocked?session_id=…` calls claim. On 202 it shows "Confirming your payment…" and retries every 2 s for up to 30 s, then says "Your payment is still confirming. Your link is on its way by email." On success it stores the token, then shows the order number, the unlock link (`{site}/unlock/{token}`) with a Copy button, the line "We've emailed this link too", and "Start building →" to the plan at the bought size. Layout and wording follow `Unlocked.dc.html`: "The plan is yours", the link on a dark card, "Start building →" (orange) beside an outline button to the plan page, and a short "Good to know" list (the receipt comes from Link, fixes are free, My plans lists plans on this device). The slow state links to `/my-plans` (ST-07) to send the link again.
3. **Unlock link.** `/unlock/:token` calls `GET /api/v1/unlock` with the token; on success stores it and opens the plan page; on 404 shows "That link doesn't open a plan. Email me my links" (to `/my-plans`, ST-07).
4. **Storing tokens.** In local storage under `c1x-unlock:{plan id}`. The plans service sends `X-Unlock-Token` on every request for that plan only. A token is never put in the page address after the `/unlock` route reads it (it replaces the address).
5. **Owned and locked.** The page draws the owned state from plan detail `owned` and the preview from configure `locked` (CR-14 Req 3, 4 and 9; CR-15). Configure never answers `PLAN_LOCKED` (PA-D4 as amended 2026-12-16), so a size change before buying updates the locked preview like any other change.
6. **Order number.** On the build page of an owned plan, the header shows "Order {order number}".
7. **Buy panel facts live.** Price notes, What's in the plan and Check first draw from CR-33's fields and lose their draft flags; prices show with cents from `priceNowCents`, and the full price struck through beside it when they differ.
8. **PDF download.** "Download the PDF" on the plan page and a "Download PDF" button beside the build page's print button post the page's build to the PDF endpoint (with the token for a paid plan) and save the file. For a locked paid plan neither shows.
9. **Production.** Paid plans are not served in production until 1.0 (PA-D10), so none of this is reachable there; the free tote wall's PDF download is live in production with this change.
10. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800.
11. Not in this change: My plans and sending links again (ST-07), emailing the PDF, corrections, legal and footer (ST-05).

## Assumptions
- Stripe test mode is set up on UAT (epic, Needs from Robert).

## Acceptance criteria
1. **ST-03.AC1** Given a paid plan not owned, when Buy is pressed, then checkout is called with the page's query and the browser goes to the returned address.
2. **ST-03.AC2** Given `/unlocked` and a claim answering 202 then 200, then the page waits and then shows the order number, the unlock link and "Start building →".
3. **ST-03.AC3** Given `/unlock/{valid token}`, then the token is stored, the address no longer holds it, and the plan opens owned.
4. **ST-03.AC4** Given a stored token for plan A, then requests for plan B don't carry it.
5. **ST-03.AC5** Given a paid plan not owned, when the size changes, then the page draws the new locked preview and no `PLAN_LOCKED` message shows.
6. **ST-03.AC6** Given the tote wall in production, when "Download the PDF" is pressed, then a PDF downloads; given a locked paid plan, the button isn't drawn.
7. **ST-03.AC7** Given a first-build plan, then the panel shows the price now with cents, the full price struck through and the price note, with no Sample tag.
8. **ST-03.AC8** Given production, then the "Sample owned" toggle doesn't exist anywhere.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

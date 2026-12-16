# ST-07: My plans

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story (→ EP-Site-Shell CR-14's Resend page) |
| Agent | Front end |
| Size | S |
| Release | 0.7.0 |
| Depends on | ST-01 (`GET /api/v1/unlock`), ST-03 (stored tokens), ST-04 (resend) |
| Design refs | `docs/design/revised/MyPlans.dc.html`, `MyPlansPhone.dc.html`; `BuyFlow.dc.html` step 5; PA-D12 to PA-D14 |

## Intent
To give a buyer one place to get back to the plans they bought, on this device or by email, with no account, so nobody loses a plan they paid for because they changed phones or lost an email (Robert, 2026-12-16: "Emailed links").

## What changes
- **New:** the `/my-plans` page, in place of the Resend page (PA-D14).
- **EP-Site-Shell CR-14**'s Resend page goes; `/resend` redirects here (ST-05 Req 1).

## Definition of done
This change is complete when `/my-plans` lists the paid plans this browser holds a working link for, opens each one, forgets one on request, and sends every link again by email, on UAT now and in production from 1.0.

## Verified when
1. On UAT, after a test purchase, `/my-plans` lists the plan; Open plan opens it owned.
2. In a fresh browser, `/my-plans` says no plans are open here, and sending the buyer's email brings an email with the link.
3. "Remove from this device" takes the plan off the list, and the emailed link still opens it.

## Requirements
1. **Plans on this device.** For each `c1x-unlock:{plan id}` entry in local storage (ST-03 Req 4), the page asks `GET /api/v1/unlock` with that token and lists the plans it answers for: plan name (from the plans list), order number, and an orange "Open plan" pill to the plan page. An entry that answers 404 is removed from storage and not shown. Nothing is sent to the server but the tokens themselves, one per request.
2. **Remove from this device.** A text button on each row deletes that entry from local storage and the row from the list, with the line under the list: "Removing a plan here only forgets it on this device. Your emailed link still opens it." No confirm step: the emailed link brings it back.
3. **None here.** With no working entries, the page shows the board's empty card: no plans are open on this device yet, open the link from the Cut Once email or send it again below, and the tote wall is free and never needs a link, with "Browse all plans".
4. **Email me my links.** The form posts the address to `POST /api/v1/purchases/resend` (ST-04 Req 3) and always shows the board's confirmation, since the server answers the same either way; a network error shows "That didn't send. Try again." The helper line: "One email lists every plan that address bought, each with a fresh link."
5. **Still nothing?** The board's support line (support@cutonce.build, and the 30-day refund).
6. **Copy and layout** follow `MyPlans.dc.html` and its phone board: eyebrow "No account needed", title "My plans", the intro line. No sign-in, no account wording, and nothing on the page looks locked.
7. **Where it's linked:** the footer's "My plans" (ST-05 Req 4, shown under PA-D10's rule), the back-from-checkout page's slow state and "Good to know" list (ST-03 Req 2), and the bad-link message (ST-03 Req 3). `/my-plans` is served wherever `/resend` was, so in production it exists before 1.0 but nothing links to it.
8. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800; buttons full width on phones.
9. Not in this change: accounts, sign-in, listing purchases from the server by email (only the email gets the list).

## Assumptions
- A buyer who cleared their browser has no entries; the email is their way back.

## Acceptance criteria
1. **ST-07.AC1** Given stored tokens for two paid plans that both answer, then two rows show with plan name, order number and Open plan.
2. **ST-07.AC2** Given a stored token that answers 404, then it isn't shown and is gone from storage.
3. **ST-07.AC3** Given "Remove from this device" on a row, then that entry leaves storage and the list, and the other stays.
4. **ST-07.AC4** Given no entries, then the empty card shows with "Browse all plans".
5. **ST-07.AC5** Given an address sent, then resend is called once and the confirmation shows; given a network error, "That didn't send. Try again."
6. **ST-07.AC6** Given the page's requests, then no request but `GET /api/v1/unlock` carries a token, and no address on the page holds one.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

# ST-08: Confirm your email, Get my plans back and the My plans row

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story (→ EP-Site-Shell CR-14's Resend page; EP-Home-and-About's All plans page) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 |
| Changed by | PA-D33: the emailed link alone opens the plans; Confirm your email and its lockout are dropped |
| Depends on | ST-03 (device key helper), ST-07, ST-09 (builds in `/me`) |
| Design refs | boards `Confirm`, `ConfirmPhone`, `Resend`, `ResendPhone`, `Plans`, `PlansPhone`; PA-D15 to PA-D18, PA-D24 |

## Intent
To build the page an emailed link opens, the page that sends links again, and the row on All plans that lists what this device holds, so a buyer or free builder gets back in on any device with just their email, because there are no accounts and the link is the way in.

## What changes
- **New:** the `/unlock/:token` route, Confirm your email (board `Confirm`).
- **EP-Site-Shell CR-14**'s Resend draft becomes Get my plans back (board `Resend`) and loses its draft flag; `/resend` stays its address.
- **New:** the My plans row at the top of All plans (board `Plans`).

## Already built, kept as is
The All plans page and its cards, the header and footer, the device key helper (ST-03).

## Definition of done
This change is complete when an emailed link plus the right email opens a person's plans on a fresh browser and lands on All plans with them in My plans, a wrong email shows the board's message and counts down, five wrong ones lock the form for an hour, and Get my plans back sends its request and always shows the same confirmation.

## Verified when
1. On UAT, opening a purchase email's link in a private window, typing the buyer's email, shows "You're in" and "Go to my plans →", and All plans then starts with that plan in My plans.
2. Typing a wrong email shows "That email doesn't open this link… 4 tries left on this device."
3. On `/resend`, any address shows the same "If that address has plans or a saved build here…" line.

## Requirements
1. **Confirm your email** at `/unlock/:token`. On load, the page reads the token, replaces the address with `/unlock` (no token in history), and calls check (ST-07). `joined: true` skips straight to the "You're in" state.
2. **The form** (board's ask state): email field, "Unlock my plans". On submit it calls confirm. Match: store any device key, show the board's ok state with "Go to my plans →" to `/plans`. No match: the board's wrong-email message with tries left, counted in local storage per device (`c1x-confirm-tries`: count and first-try time). After the fifth wrong try, or a 429, the board's locked-out state for 1 hour from the first try, with the Get my plans back link (PA-D16).
3. **Get my plans back** at `/resend`: the board's copy. "Send me my link" posts to plans back (ST-07) and always shows the board's done line; a network error shows "That didn't send. Try again." The "Still nothing?" section links to `/support`.
4. **My plans row.** All plans reads `GET /api/v1/me`. When it lists plans or builds, a "My plans" row sits above the rest (board `Plans`): each bought plan as its card with an "Owned" state, opening the plan page; each saved build as the plan's card with its size summary and "Pick up at step {last}" opening the build page at its query. Bought plans first, then builds, newest first. With nothing, there is no row and no empty message.
5. **Where it's linked.** Footer "Get my plans back" (EP-Site-Shell ST-05), the paid buy panel (ST-03 Req 6), the email step (ST-10).
6. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800; fields and buttons full width on phones.
7. Not in this change: the Support form (ST-05).

## Assumptions
- The boards `Confirm`, `Resend` and `Plans` are in `docs/design/revised/` (copied 2026-12-19 from the "C1X site, revised" artifact).

## Acceptance criteria
1. **ST-08.AC1** Given `/unlock/{token}`, then the address no longer holds the token after load.
2. **ST-08.AC2** Given check answering joined, then the page shows "You're in" without asking.
3. **ST-08.AC3** Given confirm answering a match with a device key, then the key is stored and the ok state shows.
4. **ST-08.AC4** Given five no-match answers, then the form is replaced by the locked-out message until an hour after the first try (test clock), even after a reload.
5. **ST-08.AC5** Given `/resend`, when an address is sent, then plans back is called once and the done line shows, whatever the server's answer body.
6. **ST-08.AC6** Given `/me` with one plan and one build, then All plans starts with a My plans row of two cards, the plan first; given empty lists, no row.

## Questions
(none)

## Implementation notes

- Confirm your email replaces the address before checking the link. The token stays in memory for the visit. A reload at `/unlock` retains the device's lockout and asks the visitor to reopen their email link when the lockout expires. The existing device-key interceptor stores any key returned by confirm.
- The local counter keeps an hour-long window from the first miss. A server 429 uses that window if one is active or starts one if needed. Browsers that block storage still count tries during the current visit.
- Get my plans back is available in production from the footer and the paid buy panel. Every HTTP reply displays the same confirmation. A transport error displays the retry message. The email step is delivered by ST-10 and is absent on this branch.
- My plans uses the API's newest-first order within purchases and builds. Saved build cards use their saved query for the link and the existing configure summaries for the size line. A build with no recorded step displays step 1.
- `web/e2e/plans-recovery.spec.ts` covers ST08_AC1 through ST08_AC6 at 375 × 812 with touch and 1280 × 800. It saves screenshots for the Confirm and Resend states, My plans, and the footer. `web/src/app/pages/recovery.spec.ts` also covers the 429 lockout, resend network error, and generic HTTP confirmation.

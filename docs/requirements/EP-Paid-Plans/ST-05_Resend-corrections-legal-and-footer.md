# ST-05: Support form, Legal and privacy, and the footer go live

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story (→ EP-Site-Shell ST-05, ST-07, CR-14) |
| Agent | Front end |
| Size | S |
| Release | 0.6.0 |
| Depends on | ST-11; ST-08 (Get my plans back exists) |
| Design refs | boards `Support`, `SupportPhone`, `Legal`, `LegalPhone`, `Footer`; PA-D10, PA-D21, PA-D23, PA-D24 |

## Intent
To turn on the Support form, merge Privacy into Legal with the truth about the data the site now keeps, and make the footer match the trimmed design, so every page tells the truth the day paid plans go on sale.

## What changes
- **EP-Site-Shell ST-07**'s Support page gains the board's form (topic, email, plan for a refund, message, Turnstile, Send).
- **EP-Site-Shell CR-14**'s separate Privacy page merges into Legal as its Privacy section (`/legal#privacy`); `/privacy` redirects there. The Corrections draft page and route are removed (PA-D24).
- **EP-Site-Shell ST-05**'s footer follows the `Footer` board: All plans (no single plans), Home, About, Get my plans back, Support, Legal and privacy; the tagline drops "Free." (PA-D10).

## Already built, kept as is
The page frames and the rest of the Legal page's wording from 0.5.0, the AI-help line (EP-Site-Shell CR-15).

## Definition of done
This change is complete when the Support form sends through ST-11 with the spam check, Legal and privacy is one page whose Privacy section says what is stored and how to have it deleted, and the footer matches the board.

## Verified when
1. On UAT, sending a Question on `/support` shows the board's "Sent" line, and the email is in Mailpit.
2. `/privacy` lands on the Privacy section of `/legal`, and `/corrections` is the Page not found.
3. The footer reads as the board, with no "Free." in the tagline.

## Requirements
1. **Support form** (board `Support`): topic select (Question default, Request a refund); email (with the board's helper line for a refund); for a refund, a select of the released paid plans from the plans list and the 30-day line; message; Cloudflare Turnstile widget in the board's spam-check slot, using the site key from `GET /api/v1/support/config` (ST-11); Send. It posts to ST-11 and shows the board's done line; a 400 shows the server's message, a network error "That didn't send. Try again." Turnstile's script loads only on this page.
2. **Privacy section** in Legal, the board's text plus: the site stores your email, what you bought and your saved builds (size and progress) when you buy or save a build; they're kept until you ask for them to be deleted on the Support page; deleting removes your builds and links, and keeps the order with your email taken off (PA-D21); giving an email to save a build doesn't join a mailing list. Server logs kept 60 days (unchanged).
3. **Paid plans section** in Legal (board text) shows when any paid plan is in the plans list (PA-D10).
4. **Footer** per the board; "Get my plans back" to `/resend`.
5. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800.
6. **No PDF yet.** The boards' PDF lines are left out of Legal and Privacy (Paid plans: "and the PDF for your own builds"; Email and Privacy: asking for a PDF emails it and keeps your email), because nothing makes a PDF before 0.7.0. EP-Builds-and-Guide ST-13 puts them back with the working PDF box.
7. Not in this change: final legal wording review (release plan item 73).

## Assumptions
- The `Support`, `Legal` and `Footer` boards are in `docs/design/revised/` (copied 2026-12-19 from the "C1X site, revised" artifact).

## Acceptance criteria
1. **ST-05.AC1** Given the Support form filled and Turnstile's test key passing, when Send is pressed, then ST-11 is called once with the token and the done line shows.
2. **ST-05.AC2** Given Request a refund, then the plan select and 30-day line show, listing only paid plans.
3. **ST-05.AC3** Given `/privacy`, then the browser is on `/legal#privacy`; given `/corrections`, the 404 page.
4. **ST-05.AC4** Given a plans list with a paid plan, then the footer tagline has no "Free." and the Legal paid-plans section shows.

## Questions
(none)

## Implementation notes
**Built.**
- `/support` keeps its ST-07 sections and gains the board's form (`pages/support/support-form.*`), laid out with the Get my plans back page's styles. Turnstile's script is added only when this page is opened and the config gives a site key; with no key (local runs) there is no widget. A token is used once: after a refusal the widget is reset. Under 300 px of card width the widget is `compact`.
- `/legal` is "Legal and privacy", with the Privacy section live in every environment. `/privacy` redirects to `/legal#privacy`; the Privacy and Corrections pages, the old `/legal#privacy` guard and the plan page's "listed on Corrections" line are removed.
- Paid plans on Legal is no longer a draft section: it shows when the plans list has a paid plan.
- Footer per the board.
- Req 6: the boards' PDF lines are left out of Paid plans, Email and Privacy (checked by `ST05_AC4`).

**Decisions the story left open.**
- The Privacy section keeps the traffic-stats paragraph word for word (EP-Site-Shell/CR-12, heat maps included) in place of the board's one sentence about Umami.
- The board's footer has no "Buy me a coffee" button and no support@ address, so both left the footer.
- The `Legal` route waits for the plans list, so a jump to `#privacy` isn't pushed down when the Paid plans section arrives.
- "Last updated" is December 22, 2026.
- `DF005_AC1` used the footer's plan link, which is gone; it now drives the router with a new address.

**Not done.** Verified-when 1 (UAT send, Mailpit) and the real Turnstile widget need the deploy; tests use a stand-in for Turnstile's script. Store links and Email on Legal are still UAT-only draft sections. The Privacy section doesn't name Turnstile: for the legal wording review (release plan item 73).

**Tests.** AC1: `ST05_AC1` in `e2e/support.spec.ts` (one post, with the token, done line) and `support-form.spec.ts` (server's message, network error, fresh token). AC2: `ST05_AC2` in `e2e/support.spec.ts`. AC3: `ST05_AC3` in `e2e/fine-print.spec.ts`, `e2e/legal.spec.ts` and `fine-print.spec.ts`. AC4: `ST05_AC4` in `e2e/legal.spec.ts`; the footer's wording in `site-footer.spec.ts` and `e2e/site-footer.spec.ts`.

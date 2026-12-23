# CR-16: Say plans sell anywhere, and what the charge looks like

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Change request (→ ST-04, ST-05; EP-Plan-Page CR-14) |
| Agent | Front end (one line in the API's email) |
| Size | XS |
| Release | 0.7.0 |
| Depends on | none |
| Design refs | PA-D31; [Stripe: who can buy](https://docs.stripe.com/payments/managed-payments/eligibility), [what buyers see](https://docs.stripe.com/payments/managed-payments/how-it-works) |

## Intent
To stop saying plans are only for the US and Canada, and to tell a buyer what the charge will be called, so nobody who can buy is turned away and nobody disputes a charge they don't recognize, because Stripe sells to nearly every country and puts its own name first on the statement.

## What changes
- **The buy card** on a paid plan's page (EP-Plan-Page CR-14) said "US and Canada for now."
- **The Legal page** (ST-05) said "For now, plans can be bought from the US and Canada only."
- **The purchase email** (ST-04) didn't say what the card statement shows.

## Already built, kept as is
Checkout, prices in US dollars, the 30-day refund line, and the rest of the email.

## Definition of done
This change is complete when no page says where a buyer must live, and the purchase email names the charge.

## Verified when
1. On UAT, a paid plan's page and the Legal page don't mention the US or Canada in their buying text.
2. After a test purchase, the email in Mailpit has Req 3's words.

## Requirements
1. **Buy card:** take out "US and Canada for now." The line reads "Stripe sells the plan for C1X and handles the payment and any sales tax. If the plan isn't what you expected, email within 30 days for a full refund."
2. **Legal page, Paid plans:** take out "For now, plans can be bought from the US and Canada only." The page's date moves on. The governing-law line stays.
3. **Purchase email:** the receipt paragraph starts "Your card statement will show LINK.COM* CUT ONCE." Then, as today: "Your receipt comes separately from Link, the checkout Stripe runs for Cut Once. Within 30 days, ask for a full refund on the Support page." In both the plain-text and HTML parts.
4. **Design notes:** the same words come out of the buy card in `docs/design/system/DESIGN-SYSTEM.md`, `docs/design/revised/PowerToolWall.dc.html` and `Legal.dc.html`.
5. Not in this change: metric sizes, other currencies, or shopping-list prices outside the US.

## Assumptions
- The account's statement name in Stripe stays CUT ONCE. If Robert changes it, Req 3's words change too.

## Acceptance criteria
1. **CR-16.AC1** Given a paid plan that isn't owned, then the buy card shows Req 1's line.
2. **CR-16.AC2** Given the Legal page, then its Paid plans section doesn't mention the US or Canada.
3. **CR-16.AC3** Given a purchase, then both parts of the purchase email say "Your card statement will show LINK.COM* CUT ONCE."

## Questions
(none)

## Implementation notes
- Took the US and Canada sentence out of the buy card (`plan.html`), Legal's Paid plans (`legal.html`) and the three design files in Req 4. `LAST_UPDATED` is December 23, 2026; the governing-law line is unchanged.
- The purchase email's receipt paragraph now starts with the statement name, in both parts (`EmailTemplates.cs`).
- Tests: `CR14_AC2 CR16_AC1 …` (plan.spec.ts), `CR16_AC2 …` (web/e2e/legal.spec.ts), `CR16_AC3_PurchaseNamesTheCardStatementInBothParts` (EmailTests.cs). Verified-when 1 and 2 are UAT checks.

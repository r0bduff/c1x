# EP-Paid-Plans

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Stories written 2026-12-15 (Robert: analysts may write missing cards without approval) |
| Release | 0.7.0 |
| Branch | none: stories use their release branch (RP-D22) |
| Agents | Back end, Front end |
| Key | `PA` |
| Design | `docs/design/revised/PowerToolWall*.dc.html` (preview and buy panel), `PowerToolWallPlan*.dc.html` (after buying), `Unlocked*.dc.html` (back from checkout), `MyPlans*.dc.html`, `UnlockEmail.dc.html`, `BuyFlow.dc.html` (flow and tables; added 2026-12-16), `Corrections.dc.html`, `Legal.dc.html`; release plan items 39 to 46 |
| Builds on | The paid plan page, resend and corrections pages drawn as drafts in 0.5.0 (EP-Plan-Page CR-14, EP-Site-Shell CR-14); prices with cents and the buy panel's facts (EP-Plan-Engine CR-33); the PDF (EP-Builds-and-Guide ST-08, ST-09) |

## Why
Every plan but the tote wall is paid ($5, $10, $15, half off until first built; Robert, 2026-12-13 and 2026-12-15). This epic makes buying work: the server keeps a paid plan's cut sizes, step text, layouts and PDF from anyone who hasn't bought it, Stripe takes the money, and the buyer gets a link that opens the plan on any device, with no account. Most of what a visitor sees was drawn in 0.5.0; this epic sends the data and wires the buttons, and adds one page, My plans (ST-07), in place of the Resend page.

## Goals
- One lock, on the server, in the same catalog check that hides unreleased plans (EP-Plan-Engine CR-20).
- Stripe Managed Payments hosted checkout at the price the server sets; promotion codes accepted (credit for first builders).
- A purchase recorded once from Stripe's webhook, with an order number and unlock links that open every version of the plan.
- Email from `donotreply@cutonce.build` (Robert, 2026-12-15): the unlock link, resends and the PDF.
- A full test purchase on UAT in Stripe test mode before 0.7.0 ships.

## Non-goals
- Accounts, saved builds, bundles (after 1.0). Robert chose emailed links for 1.0 (2026-12-16); PA-D12 says how a later account picks up past purchases.
- Selling paid plans on the live site before 1.0: the money code ships in 0.7.0, but paid plans stay unreleased in production until the 1.0 launch (CR-20), so nothing can be bought there until then.
- Refund pages: refunds are done by Robert in Stripe; the webhook revokes access.
- Any card data on our servers.

## Stories
| # | Story | Agent | Size | Release |
|---|---|---|---|---|
| ST-01 | [The lock: purchases, unlock tokens and the locked preview](ST-01_The-lock.md) | Back end | M | 0.7.0 |
| ST-02 | [Checkout and the Stripe webhook](ST-02_Checkout-and-webhook.md) | Back end | M | 0.7.0 |
| ST-03 | [Buy, unlock and download: wire the paid plan page](ST-03_Wire-buy-unlock-and-download.md) | Front end | M | 0.7.0 |
| ST-04 | [Email: unlock links, resends and the PDF](ST-04_Email.md) | Back end | S | 0.7.0 |
| ST-05 | [Resend, email the PDF, corrections, legal and footer go live](ST-05_Resend-corrections-legal-and-footer.md) | Front end | S | 0.7.0 |
| ST-06 | [Payment review rules and a test purchase on UAT](ST-06_Payment-rules-and-test-purchase.md) | Back end | S | 0.7.0 |
| ST-07 | [My plans](ST-07_My-plans.md) | Front end | S | 0.7.0 |

Order: EP-Plan-Engine CR-33 → ST-01 → ST-02 → ST-04 → ST-03, ST-05, ST-07 → ST-06 last. EP-Home-and-About CR-09 (plan cards with prices) and EP-Builds-and-Guide ST-08, ST-09 (the PDF) land in the same release.

## Needs from Robert before ST-02 and ST-04 can be tested (account set-up, not decisions)
- Stripe: Managed Payments switched on, test and live API keys, a webhook endpoint for UAT and one for production; the keys go into the UAT and production environment (docs/deployment.md).
- Email: an account with a sending service for `donotreply@cutonce.build` and its DNS records on Cloudflare (SPF, DKIM); the SMTP settings go into the environment. Cloudflare Email Routing only receives, so it can't send.
- Homelab: Cloudflare Access must let Stripe reach `POST /api/v1/stripe/webhook` on UAT (a bypass for that one path); the homelab agent does it from ST-02's handoff note.

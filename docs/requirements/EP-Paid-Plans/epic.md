# EP-Paid-Plans

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Approved 2026-12-19; Gate PA-G1 passed 2026-12-19 (accounts made), cards may go Ready |
| Release | 0.6.0 |
| Branch | none: stories use their release branch (RP-D22) |
| Agents | Back end, Front end |
| Key | `PA` |
| Design | "C1X site, revised" boards `PowerToolWall`, `Workbench`, `ColdFrame` (preview and buy panel) and their `…Plan` and `…Build` boards (owned), `Confirm`, `EmailGate`, `Resend` ("Get my plans back"), `Support`, `UnlockEmail`, `Plans` (My plans row), `Legal`, `Footer`; the site map's "Technical requirements: email and saving" |
| Builds on | The paid plan page drawn in 0.5.0 (EP-Plan-Page CR-14, CR-15), prices with cents (EP-Plan-Engine CR-33, moved to 0.6.0), the build guide and step player with progress on the device (EP-Builds-and-Guide ST-01 to ST-04), the released check (EP-Plan-Engine CR-20) |

## Why
Every plan but the tote wall is paid, and 0.6.0 puts the first three on sale: the power tool and battery wall, the file cabinet workbench and the cold frame (Robert, 2026-12-18). Buying has to work with no accounts and no passwords: Stripe takes the money, the server keeps a paid plan's cut sizes and steps from anyone who hasn't bought it, and an emailed link plus the buyer's own email opens the plan on any device. The free plan uses the same machinery: starting its build asks for an email, so the size and progress follow the builder to another phone. Robert chose to ship it whole in one big release rather than engineer around a week without Stripe (PA-D12).

## Goals
- One lock, on the server, next to the released check (PA-D1).
- People, purchases, saved builds, links and devices in the database; one person per email, no passwords (PA-D13 to PA-D18).
- Stripe Managed Payments hosted checkout at the server's price; paying lands straight in the plan, owned (PA-D6, PA-D7, PA-D24).
- Emailed links that open on Confirm your email, with the 5-try device lock and a server limit, the same reply for any email (PA-D15, PA-D16).
- Get my plans back and a My plans row on All plans.
- The free plan's build needs an email; sizing and progress are saved on the server for every build (PA-D19, PA-D20).
- A Support form with a spam check that emails support@ (PA-D23).
- Email from `donotreply@cutonce.build`: Resend live, Mailpit on UAT (PA-D22).
- A full test purchase on UAT in Stripe test mode, then one live purchase by Robert, before 0.6.0 ships.

## Non-goals
- The PDF and the free PDF's email gate (0.7.0, EP-Builds-and-Guide ST-08, ST-09; Robert, 2026-12-18).
- Accounts, passwords, bundles, the mailing list (the list stays a separate opt-in after a build).
- A free or hand-granted unlock while Stripe is missing (PA-D12).
- Card data on our servers. A refund page: refunds are requested on the Support form and done by Robert in Stripe; the webhook revokes.
- Corrections page, story stick sheet, "plan unlocked" page, My plans page (dropped, PA-D24).

## Stories
| # | Story | Agent | Size | Release |
|---|---|---|---|---|
| ST-01 | [People, purchases, devices and the lock](ST-01_The-lock.md) | Back end | M | 0.6.0 |
| ST-07 | [Emailed links, Confirm your email and Get my plans back](ST-07_Links-confirm-and-get-my-plans-back.md) | Back end | M | 0.6.0 |
| ST-04 | [Email: the sender and every email the site sends](ST-04_Email.md) | Back end | S | 0.6.0 |
| ST-09 | [Saved builds: sizing and progress on the server](ST-09_Saved-builds.md) | Back end | M | 0.6.0 |
| ST-11 | [Support form endpoint with a spam check](ST-11_Support-form-endpoint.md) | Back end | S | 0.6.0 |
| ST-02 | [Checkout and the Stripe webhook](ST-02_Checkout-and-webhook.md) | Back end | M | 0.6.0 |
| ST-03 | [Buy and own a plan on the plan page](ST-03_Wire-buy-unlock-and-download.md) | Front end | M | 0.6.0 |
| ST-08 | [Confirm your email, Get my plans back and the My plans row](ST-08_Confirm-get-my-plans-back-and-my-plans-row.md) | Front end | M | 0.6.0 |
| ST-10 | [The free plan's email step and progress that follows you](ST-10_Email-step-and-saved-progress.md) | Front end | M | 0.6.0 |
| ST-05 | [Support form, Legal and privacy, and the footer go live](ST-05_Resend-corrections-legal-and-footer.md) | Front end | S | 0.6.0 |
| ST-06 | [Money rules and a test purchase](ST-06_Payment-rules-and-test-purchase.md) | Back end | S | 0.6.0 |
| CR-12 | [Send the build link again on a second device](CR-12_Send-the-link-again.md) (→ ST-09, ST-10) | Back end | S | 0.7.0 |

Rows are in build order. ST-01 first; ST-07, ST-04, ST-09 and ST-11 then in any order; ST-02 after ST-01 and ST-04. Each front-end story needs its back-end stories: ST-03 needs ST-02; ST-08 needs ST-07; ST-10 needs ST-09; ST-05 needs ST-11. ST-06 last. EP-Plan-Engine CR-33 (prices with cents) comes before ST-02; EP-Home-and-About CR-09 (plan cards with prices and the Owned state) lands in the same release.

**0.7.0 fixes from the readiness review (Robert, 2026-12-23)**, in any order:

| # | Story | Agent | Size | Release |
|---|---|---|---|---|
| CR-13 | [Saved builds open on the version they were saved with](CR-13_Saved-builds-keep-their-version.md) (→ ST-08, ST-09, ST-10) | Front end | M | 0.7.0 |
| CR-14 | [The support form says "Sent" only when it is](CR-14_Say-sent-only-when-sent.md) (→ ST-11, ST-05) | Back end | S | 0.7.0 |
| CR-15 | [Open the plan at once while a slow payment clears](CR-15_Open-the-plan-while-payment-clears.md) (→ ST-02, ST-03) | Back end | M | 0.7.0 |
| CR-16 | [Say plans sell anywhere, and what the charge looks like](CR-16_Sell-anywhere-and-name-the-charge.md) (→ ST-04, ST-05) | Front end | XS | 0.7.0 |
| CR-17 | [One checkout for several plans](CR-17_Checkout-takes-a-cart.md) (→ ST-02, ST-03, ST-04) | Back end | M | 0.7.0 |

**Issue numbers stay** (#302 to #308). #378 ("ST-07: My plans", spec on an unmerged Dec 16 branch) is retitled to ST-07 above; its My plans page is dropped (PA-D24).

**Gate PA-G1 (Robert, 2026-12-18): no card in this epic goes Ready until the accounts below exist.** "I want to have those accounts built before we develop." *Passed 2026-12-19: Stripe sandbox, Resend (`cutonce.build` verified) and Turnstile made; keys in both VM `.env` files. Still empty: the live `STRIPE_SECRET_KEY` and both `STRIPE_WEBHOOK_SECRET` values (set once ST-02's endpoints exist).*

**Environment names** (Robert, 2026-12-19; compose files and `docs/deployment.md` use exactly these): `STRIPE_SECRET_KEY`, `STRIPE_WEBHOOK_SECRET`, `SITE_URL`, `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASSWORD`, `MAIL_FROM`, `TURNSTILE_SITE_KEY`, `TURNSTILE_SECRET_KEY`. UAT stays at `c1x-uat.duffhome.net`.

## Account set-up (done 2026-12-19, kept for reference)
- **Stripe:** Managed Payments on, test and live API keys, a webhook endpoint for UAT and one for production; keys into each environment (`docs/deployment.md`).
- **Resend:** a free account, `cutonce.build` verified as a sending domain (its SPF, DKIM and DMARC records added on Cloudflare), and an SMTP key for production.
- **Turnstile:** a free Cloudflare Turnstile widget for `www.cutonce.build` and `c1x-uat.duffhome.net`; its site key and secret into each environment.
- **Homelab:** a Mailpit container on the UAT stack, with its web inbox behind Cloudflare Access; a Cloudflare Access bypass on UAT for `POST /api/v1/stripe/webhook` only. The homelab agent does both from the handoff notes in ST-02 and ST-04.

## Release
Ships in 0.6.0, live in production when that release merges to `main`. 0.6.0 doesn't merge until ST-06's test purchase passes on UAT.

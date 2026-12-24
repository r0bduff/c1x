# Deployment contract (shared with homelab infra)

Moved from `CLAUDE.md` §7 on 2026-12-07 to keep the file every agent loads short. Read this when a story touches Docker, CI/CD, hosting or configuration.

- **One app image** `ghcr.io/<owner>/c1x-app` (multi-stage: Angular build → copied into API `wwwroot`)
- Tags: production `main`, `<version>` and `sha-<short>`; UAT `uat` and `<version>-rc.<n>` (EP-Release-Pipeline)
- UAT: second stack on the same VM (`deploy/docker-compose.uat.yml`), own database, network and tunnel connector, behind Cloudflare Access; VM steps in `deploy/HANDOFF-uat.md`
- Listens on **8080** (`ASPNETCORE_URLS=http://+:8080`)
- Health: `GET /api/v1/health` → 200
- Env: `ConnectionStrings__Plans`, `ASPNETCORE_ENVIRONMENT=Production`
- **UAT-only setting:** `Plans__ShowUnreleased=true` (CR-20). Set on the UAT stack, never on the live one. Off or unset, the plans list, plan detail and configure serve only released plans (live and free, plus the paid plans in `Plans__Released`); on, they serve every registered plan, and `released` is `false` only for one still marked `Coming`.
- **Paid plans (CR-45), live stack:** `Plans__Released`, filled from `PLANS_RELEASED` in `.env`: paid plan ids separated by commas (`drill-battery-wall`, `file-cabinet-workbench`, `cold-frame`). Unset or empty, no paid plan is served. To release a plan: add its id to `PLANS_RELEASED`, run `docker compose up -d app`, then check the start-up log line `Paid plans served: ... Hidden: ...` and the Plans page. An id that isn't a live paid plan is ignored with a warning. **Never remove the id of a plan that has sold:** its buyers would lose it.
- **Optional store tags (CR-25):** `Stores__HomeDepot__Tag` and `Stores__Lowes__Tag`, added to that store's shopping-list links as `tag=<value>`. Unset, the links are plain and `affiliate` is false. Robert sets them when he has the accounts; the parameter name is C1X's, so change it in `ShoppingDto` if a store's program wants another.
- DB: `db` service (`postgres:18-alpine`) on the internal compose network only, never published; the app connects with `Host=db`
- The homelab side (VM, firewall, tunnel, update timer) is specified in `HOMELAB-c1x-infra.md`; the UAT stack's VM side in [`deploy/HANDOFF-uat.md`](../deploy/HANDOFF-uat.md) (Phase B: bring it up, update timer, database reset, checks), after Phase A in [`docs/requirements/EP-Release-Pipeline/handoffs/homelab-agent.md`](requirements/EP-Release-Pipeline/handoffs/homelab-agent.md)

## Outgoing email

- `SMTP_HOST` is the SMTP server. Leave it empty to skip sending. The app logs this once at start-up, and the support form answers 503.
- `SMTP_PORT` defaults to `587`. The app uses STARTTLS on ports `587` and `2587` or whenever credentials are set.
- Set `SMTP_USER` and `SMTP_PASSWORD` together for authenticated SMTP. Keep credentials in the VM's environment file.
- `MAIL_FROM` defaults to `Cut Once <donotreply@cutonce.build>`.

**UAT, homelab agent.** Add `axllent/mailpit` as `mailpit` on the private UAT network and set UAT's `SMTP_HOST=mailpit` and `SMTP_PORT=1025`. Use Mailpit's local, unauthenticated SMTP listener and leave forwarding and relaying disabled. Put its web inbox (port 8025) behind Cloudflare Access. Keep both ports off the host.

**Live, Robert.** Add Resend's SPF, DKIM and DMARC records in Cloudflare for `cutonce.build`. Set `SMTP_HOST=smtp.resend.com`, `SMTP_PORT=587` and `SMTP_USER=resend` in the live environment. Put the live Resend SMTP key in `SMTP_PASSWORD`. Disable provider open and click tracking so the emails keep their original links and contain no tracking pixels.

## Payments (Stripe)

- `STRIPE_SECRET_KEY`: the API key. Test-mode key on UAT, live key in production. Unset, checkout and "Show us your build" answer 503 and the health check still passes. A restricted key needs **Write** on Checkout Sessions, Coupons and Promotion Codes: for each build sent in, the app makes a one-use code under its own `show-us-your-build-50` coupon, which it also makes if missing (EP-Site-Shell/ST-18). Never delete that coupon: it turns off every code already emailed.
- `STRIPE_WEBHOOK_SECRET`: the signing secret of that environment's webhook endpoint. Unset, the webhook answers 503 and records nothing.
- `SITE_URL`: where checkout sends the buyer back and what emailed links start with. Unset, checkout and "Show us your build" answer 503.

In the Stripe dashboard, each environment's webhook endpoint is `<SITE_URL>/api/v1/stripe/webhook`, listening for `checkout.session.completed`, `checkout.session.async_payment_succeeded`, `checkout.session.async_payment_failed` and `charge.refunded`. The two `async_payment` events (EP-Paid-Plans/CR-15) are for slow payments such as bank debits; Robert adds them to both endpoints, test (UAT) and live. Without the failed event, a plan opened while its payment was clearing stays open when the payment fails. Set the webhook secret before (or with) the secret key: with only the key, buyers can pay and nothing is recorded until the secret is in and Stripe retries.

**UAT, homelab agent.** Add a Cloudflare Access application for the path `c1x-uat.duffhome.net/api/v1/stripe/webhook` with a Bypass policy, so Stripe can reach it. Bypass that one path only; the app only accepts POST there and checks Stripe's signature.

## Support form

- Set `TURNSTILE_SITE_KEY` and `TURNSTILE_SECRET_KEY` in the UAT and live environment files. The site key is public and the secret key is for server-side verification.
- Leave both empty for local runs. The app logs once at start-up when it skips verification because the secret key is unset.
- Support emails use the outgoing email settings above. `Support__To` overrides the app's default recipient, `support@cutonce.build`.

## Recovering plans and supporting a buyer

Set `SITE_URL` to the public origin for each environment. Recovery emails use it to build links, so the UAT origin belongs in the UAT configuration and the live origin belongs in production.

Use a restricted PostgreSQL session on the correct environment. Work from the support-verified person or link ID. Avoid pasting addresses, link tokens or device keys into tickets or command history.

To revoke an individual link, substitute its numeric ID for the psql variable `link_id` and confirm that the returned person is the intended one before committing.

```sql
BEGIN;
UPDATE links
SET revoked_at = now()
WHERE id = :link_id AND revoked_at IS NULL
RETURNING id, person_id, purchase_id, build_id;
-- Run COMMIT after verifying the result, or ROLLBACK to cancel.
```

To delete a verified person, set the psql variable `person_id` to their numeric ID. The row lock orders deletion against new records for the person. Purchases stay as order records with their person and email cleared. The foreign keys remove the person's builds, links and devices.

```sql
BEGIN;
SELECT id FROM people WHERE id = :person_id FOR UPDATE;
UPDATE purchases
SET email = NULL, person_id = NULL
WHERE person_id = :person_id;
DELETE FROM people WHERE id = :person_id RETURNING id;
-- Run COMMIT after verifying the result, or ROLLBACK to cancel.
```

## CI/CD
- `.github/workflows/ci.yml` — on PR: restore, build, test, Angular build
- `.github/workflows/publish.yml` — on push to `main`: build + push image to GHCR (`GITHUB_TOKEN`, `packages: write`); with EP-Release-Pipeline, also tags the release and skips docs-only pushes
- `.github/workflows/deploy-uat.yml` and `release-gate.yml` — added by EP-Release-Pipeline (required check on PRs into `main`). Since CR-06, `deploy-uat.yml` also runs on every non-docs push to the newest `release/*` branch (the button redeploys any release branch) and then moves the build's cards to In UAT; `publish.yml` moves the release's cards to Done. Both need the repo secret `PROJECT_TOKEN` (scopes `project` and `repo`); without it they deploy anyway and say the board wasn't updated. Board names live in `.github/board.json`.
- Repo is public (portfolio) → Actions + GHCR free. Keep the GitHub Actions/Packages spending limit at $0.
- No self-hosted runners (public repo PRs could execute code on the server).

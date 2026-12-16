# ST-01: The lock: purchases, unlock tokens and the locked preview

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story (→ EP-Plan-Engine CR-20) |
| Agent | Back end |
| Size | M |
| Release | 0.7.0 |
| Depends on | EP-Plan-Engine CR-20, CR-26 (common sizes), CR-33; EP-Builds-and-Guide ST-08 |
| Design refs | PA-D1 to PA-D4, PA-D11 to PA-D13; `docs/design/revised/BuyFlow.dc.html` (the three tables); `docs/design/revised/PowerToolWall.dc.html` (what a visitor sees before buying); Robert, 2026-12-14: no cut list dimensions before unlock |

## Intent
To keep a paid plan's cut sizes, step text, layouts and PDF on the server until someone has bought it, and to record purchases and unlock tokens, so the preview the 0.5 page draws is all an unpaid visitor can get, because a lock in the browser is no lock at all.

## What changes
- **EP-Plan-Engine CR-20** put a released check in the catalog. Next to it, a **paid check** decides, for a paid plan, whether the request carries a valid unlock token, and shapes the answer.
- **New in Plans.Data:** `buyers`, `purchases` and `unlock_tokens` tables with a migration.
- **New:** `GET /api/v1/unlock` tells the browser which plan a token opens.

## Already built, kept as is
The configure pipeline and its responses for free plans, CR-20's 404 rule, the plan detail, the PDF endpoint. A free plan's answers don't change by one byte.

## Definition of done
This change is complete when, for a paid plan, a request without a valid token gets only the locked preview (any valid size, rounded parts, no layouts, no step text, no PDF), a request with a valid token gets everything, and a revoked token works like none.

## Verified when
1. Configuring a paid test plan at a size that isn't a common size, without a token, returns `locked: true`, parts rounded to 1/2 in, no board layout and steps with titles only.
2. The same request with a valid token returns the full response and `locked: false`.
3. The PDF for that plan without a token answers 403.

## Requirements
1. **Tables.** `buyers`: id, normalized email (unique), created. `purchases`: id, order number (PA-D11, unique), buyer id (required, foreign key to `buyers`), plan id, email as typed at checkout, amount in cents, currency, Stripe checkout session id (unique), created, refunded (nullable time). `unlock_tokens`: id, purchase id, token hash (SHA-256, unique), created, revoked (nullable time). Snake case like the other tables; the migration is additive.
2. **Tokens.** A shared service issues a token for a purchase (32 random bytes, base64url, PA-D3), stores only its hash and returns the token once. It validates a token by hash, for a plan id: valid when the token isn't revoked, its purchase isn't refunded and the purchase's plan id is the requested plan id, whatever the version (PA-D2). A token has no expiry time: it works until it is revoked (a full refund, PA-D9, or support setting `revoked` by hand) (PA-D13).
3. **Carrying it.** The browser sends the token in the header `X-Unlock-Token`. Tokens are never logged, never put in an address the server builds, and never returned by any endpoint after they are issued.
4. **The paid check** runs after CR-20's released check for every endpoint that answers for a plan. Free plans skip it. For a paid plan:
   - **Plan detail** gains `owned` (true only with a valid token) and is otherwise the same for everyone.
   - **Configure without a valid token:** any inputs that pass the plan's validation get the locked preview (PA-D4, amended 2026-12-16: any size, not only common sizes; EP-Plan-Page CR-15); invalid inputs get the plan's validation errors as a free plan does. The locked preview: `locked: true`; parts' sizes, positions and cut numbers rounded to the nearest 1/2 in; `extent` and summary exact; letters, shopping list, glance and assembly notes kept; `boardLayout`, `sheets` and `storyStick` absent; each step keeps number, phase, title, people, adds and works-on, and has no caption, check or caution.
   - **Configure with a valid token:** the full response with `locked: false`.
   - **PDF without a valid token:** 403 `PLAN_LOCKED`. With one: the PDF, its cover showing the order number (ST-08 Req 2).
5. **Who owns what.** `GET /api/v1/unlock` with the header answers `{ planId, orderNumber }` for a valid token, else 404. Rate-limited per address (30 a minute).
6. **API.** `locked`, `owned`, `PLAN_LOCKED` and the unlock endpoint are in the OpenAPI document; the generated client follows.
7. **Buyers (PA-D12).** A shared service finds or creates the buyer for an email: normalized by trimming spaces and lowercasing the whole address, nothing else (no removing dots or `+tags`). Every purchase belongs to one buyer, so one query lists everything an email bought. No account column: a later account links to the buyer whose normalized email matches the account's verified email.
8. Not in this change: issuing tokens on purchase (ST-02), email (ST-04), the browser (ST-03, ST-07).

## Assumptions
- At least one paid plan is registered (EP-Power-Wall); tests use a paid test plan so they don't depend on it.

## Acceptance criteria
1. **ST-01.AC1** Given a paid test plan at a common size and no token, then the response has `locked: true`, every part size and position is a multiple of 1/2 in, there is no `boardLayout`, `sheets` or `storyStick`, and no step has a caption, check or caution.
2. **ST-01.AC2** Given the same plan at a size that isn't a common size and no token, then it answers the locked preview as in AC1, not `PLAN_LOCKED` (PA-D4 as amended 2026-12-16).
3. **ST-01.AC3** Given a valid token for that plan, then the full response comes back with `locked: false` and plan detail `owned: true`.
4. **ST-01.AC4** Given a valid token for another plan, a revoked token, or a token of a refunded purchase, then the answer is the same as with no token.
5. **ST-01.AC5** Given a token bought for version 1, when the plan is at version 2, then it still unlocks.
6. **ST-01.AC6** Given the PDF without a token, then 403; with a valid token, a PDF whose cover shows the order number.
7. **ST-01.AC7** Given the tote wall, then every response is byte for byte what it was before this change.
8. **ST-01.AC8** Given the database, then no table holds a token itself, and the logs of a test run hold no token.
9. **ST-01.AC9** Given purchases recorded for ` Alex@Example.com` and `alex@example.com`, then one `buyers` row holds both, and each purchase keeps the email as typed.
10. **ST-01.AC10** Given a token issued long ago (test clock moved a year on), then it still unlocks.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

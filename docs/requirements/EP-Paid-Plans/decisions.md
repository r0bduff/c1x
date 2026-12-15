# EP-Paid-Plans decisions

Status: **Decided** (Robert said so), **Claude's call** (requirements Claude decided; Robert delegated high-level-only on 2026-12-15).

| ID | Decision | Why | Status |
|---|---|---|---|
| PA-D1 | **One lock, in the catalog pipeline.** The check that withholds paid content sits where CR-20's released check sits, before any controller builds a response, and covers configure, plan detail, the PDF and anything added later. | A check per controller gets forgotten (BUILD-ORDER money notes). | Claude's call |
| PA-D2 | **Unlock by plan, not version.** A purchase opens every version of its plan id. | Buyers keep every fix free (design doc §5.7). | Decided (design doc) |
| PA-D3 | **Unlock tokens, hashed, many per purchase.** A token is 32 random bytes (base64url). Only its SHA-256 hash is stored. Each success page, email and resend issues a new token for the same purchase; a refund revokes them all. | No accounts; a lost link is replaced, never recovered; a leaked database gives no working links. | Claude's call |
| PA-D4 | **The preview before buying:** common sizes only, part sizes and positions rounded to 1/2 in, the overall size exact, letters and shopping list kept; withheld: board and sheet layouts, story stick, step captions, checks and cautions, the PDF. Steps keep number, phase, title, people and parts, so Watch it build plays its first two steps (EP-Plan-Page CR-14 Req 4). | Robert, 2026-12-14: no cut list dimensions before unlock; the 0.5 page already draws this preview. | Decided (shape), Claude's call (rounding) |
| PA-D5 | **No sample step text before buying.** The paid preview spec offered one sample step; the 0.5 page instead plays the first two steps without words. The `sample` flag the plan epics noted is dropped. | Keeps one preview rule and leaks no measurements; Robert can ask for one later. | Claude's call |
| PA-D6 | **The price comes only from the server**: checkout charges the catalog's `PriceNowCents` (CR-33), in US dollars. | One source of prices; the browser can't set one. | Decided (Robert, 2026-12-15: cents, half off) |
| PA-D7 | **Stripe Managed Payments hosted checkout** with promotion codes allowed, US and Canada first. | Robert, 2026-12-12; first builders get credit back as promotion codes. | Decided |
| PA-D8 | **Email from `donotreply@cutonce.build`** through a sending service's SMTP settings from the environment; replies go nowhere, so every email names support@cutonce.build. | Robert, 2026-12-15. Provider-neutral so the service can change without code. | Decided (address), Claude's call (SMTP) |
| PA-D9 | **Refunds revoke.** A full refund in Stripe revokes every token of that purchase; a partial refund (a promotion credit) doesn't. | Robert handles refunds in Stripe; access follows the money. | Claude's call |
| PA-D10 | **Paid plans stay hidden in production until 1.0.** The footer's "Free." and the Legal page's paid-plans section follow one rule: shown when any paid plan is released where the page is served. | Robert: all 14 plans go on sale together at 1.0; no "coming soon". | Decided (release plan) |
| PA-D11 | **Order numbers** `C1X-` and six characters from Crockford base32 without I, L, O and U, unique. | Readable over email; no confusable letters (same rule as part letters). | Claude's call |

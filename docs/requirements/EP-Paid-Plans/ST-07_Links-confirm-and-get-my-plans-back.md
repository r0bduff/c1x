# ST-07: Emailed links, Confirm your email and Get my plans back

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story (replaces the Dec 16 "ST-07: My plans" draft, issue #378) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Changed by | PA-D33: the emailed link alone opens the plans; Confirm your email and its lockout are dropped |
| Depends on | ST-01 |
| Design refs | PA-D14 to PA-D18, PA-D24; boards `Confirm`, `Resend` ("Get my plans back"), `UnlockEmail`; site map "Technical requirements" §1 and §2 |

## Intent
To make the links the site emails, and the endpoints behind Confirm your email and Get my plans back, so a buyer or a free builder can open everything they own on a new phone or a cleared browser with no account, because the email address is the only thing that ties a person to what they bought.

## What changes
- **New:** a link service that issues a link for a purchase or a saved build, and `POST /api/v1/unlock/confirm`, `POST /api/v1/plans-back`.

## Already built, kept as is
People, devices, purchases and the `links` table (ST-01). The email itself is ST-04; this story calls it.

## Definition of done
This change is complete when an emailed link plus the right email joins the device to its person, a wrong email or a bad link gets one reply that gives nothing away, the limits stop guessing, and asking for your plans back emails fresh links only to an address that has something.

## Verified when
1. A link for a test purchase, confirmed with the buyer's email from a fresh device, makes `GET /api/v1/me` on that device list the plan.
2. The same link with another email, and a made-up link, get the same answer.
3. Asking for plans back for an address with nothing and one with a purchase gets the same answer; only the second gets an email.

## Requirements
1. **Issuing links.** `IssueLink(person, purchase or build)` makes a token (32 random bytes, base64url), stores only its hash (PA-D14) and returns `{SITE_URL}/unlock/{token}`. No timer. ST-02 calls it after a purchase, ST-09 after a build is saved, and Req 4 below.
2. **Confirm.** `POST /api/v1/unlock/confirm` with `{ token, email }` and the device's `X-Device-Key` if it has one.
   - **Match:** the link isn't revoked or locked, its purchase isn't refunded, and the normalized email is its person's email. Then the device (a new one, with a new key, when the request had none) is joined to that person, moving it from any other person (PA-D17). Answers 200 `{ deviceKey? }` (the key only when new). The link's wrong tries reset.
   - **No match:** a wrong email, an unknown, revoked, refunded or locked link all answer the same 200 `{ matched: false }`, with the same timing within 50 ms (a hash is computed either way). A wrong email for a real link adds one to its wrong tries; the fifth within an hour sets locked until an hour on (PA-D16).
   - **Already in:** so a device already joined to the link's person can skip the question (PA-D15), the page first calls `POST /api/v1/unlock/check` with `{ token }`: `{ joined: true }` only when the request's device is joined to the link's person; anything else, unknown links included, answers `{ joined: false }`.
   - **Limits:** 20 confirm and check calls an hour per network address; past it, 429 with the same body the page shows for the device lock.
3. **Who they belong to.** A link opens its person, not just its plan: after a match every purchase and saved build of that person is open on the device (`/me`).
4. **Get my plans back.** `POST /api/v1/plans-back` with `{ email }` always answers 202 with no body that differs. When the person exists and has a purchase that isn't refunded or a saved build, it issues one new link per purchase and per saved build (at most 10 builds, newest) and asks ST-04 for one email listing them (board `UnlockEmail`, "resend (several plans)"). Older links keep working (PA-D14). Limits: 3 a minute per network address, 3 an hour per email; past them it still answers 202 and sends nothing.
5. **Revoking.** A full refund (ST-02) sets revoked on every link of that purchase. Support can revoke by hand with the SQL in `docs/deployment.md`'s runbook, which this story adds with the delete-a-person steps (PA-D21).
6. **Logging.** No token, device key or email address in logs or error messages; log the person id.
7. **API.** The three endpoints are in the OpenAPI document; the generated client follows.
8. Not in this change: the pages (ST-08), the email wording and sending (ST-04).

## Assumptions
- `SITE_URL` is set per environment (ST-02 adds it to `docs/deployment.md` if it isn't there yet).

## Acceptance criteria
1. **ST-07.AC1** Given a link for a purchase and the buyer's email with different case and spaces, then a match, a new device key, and `/me` with that key lists the plan.
2. **ST-07.AC2** Given a wrong email, an unknown token, a revoked link and a refunded purchase's link, then all four answer the same body.
3. **ST-07.AC3** Given 5 wrong emails for one link within an hour, then the right email also answers no match until an hour has passed (test clock).
4. **ST-07.AC4** Given a device joined to person A, when it confirms a link of person B, then it is joined to B and no longer sees A's plans.
5. **ST-07.AC5** Given check for a link of the device's own person, then `joined: true`; for any other link, `false`.
6. **ST-07.AC6** Given plans back for an address with two purchases and a saved build, then one email with three links; for an unknown address, no email; both answer the same 202.
7. **ST-07.AC7** Given a fourth plans-back request for one email within an hour, then nothing more is sent and the answer is unchanged.
8. **ST-07.AC8** Given the 21st confirm call in an hour from one address, then 429.

## Questions
(none)

## Implementation notes
- Added hashed, non-expiring links for purchases and saved builds. Confirming a link joins the device to its person and replaces an existing join. A missing or unknown device key gets a replacement key on success.
- Confirm uses a 100 ms minimum response time and a rolling hour of wrong tries stored with each link. PostgreSQL serializes concurrent tries on the same link. Confirm and check share a network limit. Recovery has separate network and normalized-email limits. Those request limits use fixed windows in the app process.
- Recovery queues one ST-04 email with fresh links for unrefunded purchases and the ten most recently updated builds. Older links keep working. This story adds the shared builds table and `/me` readback required for recovery. ST-09 supplies the save and progress endpoints.
- Added the full-refund operation for the ST-02 webhook to call, and support SQL for revoking an individual link and deleting a person. ST-08 supplies the pages.
- Added the OpenAPI operations and regenerated the TypeScript schema.
- `UnlockLinkTests` covers ST-07.AC1 through ST-07.AC8 with the real API, PostgreSQL and an SMTP test receiver. `UnlockApiTests.ST07_AC8_CheckAndConfirmShareOneNetworkLimit` also checks the shared network limit without Docker.
- Wrong-email attempts now persist the attempt count and return the same no-match body as an unknown link (AC2 and AC3). The PostgreSQL schema test verifies the saved-build and link-attempt columns and their types.

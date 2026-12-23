# ST-01: People, purchases, devices and the lock

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story (→ EP-Plan-Engine CR-20) |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine CR-20, CR-26 (common sizes), CR-33 (prices with cents) |
| Design refs | PA-D1 to PA-D4, PA-D11 to PA-D18; boards `PowerToolWall`, `Workbench`, `ColdFrame` (what a visitor sees before buying); PRODUCT-RULES 20 (the lock is on the server) |

## Intent
To record people, purchases and devices, and keep a paid plan's cut sizes and step text on the server until the device asking has bought it, so the locked preview the 0.5 page draws is all an unpaid visitor can get, because a lock in the browser is no lock at all.

## What changes
- **EP-Plan-Engine CR-20** made "released" mean live and free, so no paid plan is ever served on the live site. It now means **live**: a live paid plan is released and served in production (PA-D12). Plans still marked `Coming` stay unserved, and UAT's `Plans__ShowUnreleased` is unchanged.
- **Next to the released check,** a **paid check** decides whether the request's device owns the plan, and shapes the answer.
- **New in Plans.Data:** `people`, `devices`, `purchases`, `links` tables with one additive migration. Later stories add `builds` (ST-09).
- **New:** `GET /api/v1/me`: what this device holds.
- The Dec 15 version of this story carried an unlock token per request (`X-Unlock-Token`); that is replaced by the device key (PA-D17).

## Already built, kept as is
The configure pipeline and its responses for free plans, the plan detail, the plans list, CR-20's 404 rule for unserved plans. A free plan's answers don't change by one byte.

## Definition of done
This change is complete when, for a paid plan, a request from a device that doesn't own it gets only the locked preview at any valid size, a device joined to a person who bought it gets everything, a refunded purchase works like none, and the three paid plans are served in production.

## Verified when
1. Configuring a paid plan at an uncommon size with no device key returns `locked: true`, parts rounded to 1/2 in and steps with titles only.
2. The same request with the key of a device joined to the buyer returns the full response and `locked: false`.
3. With `Plans__ShowUnreleased` off, the plans list holds the tote wall and every live paid plan.

## Requirements
1. **Tables.** Snake case like the other tables.
   - `people`: id, email (normalized, unique, PA-D13), created.
   - `devices`: id, key hash (SHA-256, unique), person id (nullable: a device that saved a build but never confirmed), created, last seen.
   - `purchases`: id, order number (PA-D11, unique), person id, plan id, email as typed at checkout, amount in cents, currency, Stripe checkout session id (unique), created, refunded (nullable time).
   - `links`: id, token hash (SHA-256, unique), person id, purchase id (nullable), created, revoked (nullable time), wrong tries, locked until (nullable time). Used by ST-07; ST-09 adds a nullable build id.
   - Deleting a person deletes their devices, links and builds; their purchases keep the order with the email and person removed (PA-D21).
2. **People.** A shared service finds or creates the person for an email: trimmed and lowercased, nothing else. Rejects anything that isn't one `@` with text on both sides and a dot after it, at most 254 characters.
3. **Device keys.** A shared service issues a key (32 random bytes, base64url) for a new device, stores only its hash and returns the key once. It resolves the `X-Device-Key` header to a device and updates last seen at most once an hour. An unknown key is treated as no key, never an error. Keys are never logged, never in an address and never returned again.
4. **Owns.** A device owns a plan when it is joined to a person who has a purchase of that plan id, any version (PA-D2), that isn't refunded (PA-D18).
5. **The paid check** runs after the released check for every endpoint that answers for a plan. Free plans skip it. For a paid plan:
   - **Plan detail** gains `owned` (true only when the device owns it) and is otherwise the same for everyone.
   - **Configure, not owned:** inputs that pass validation get the locked preview (PA-D4 as amended 2026-12-16): `locked: true`; parts' sizes, positions and cut numbers rounded to the nearest 1/2 in; `extent` and summary exact; letters, shopping list, glance and assembly notes kept; `boardLayout`, `sheets` and `storyStick` absent; each step keeps number, phase, title, people, adds and works-on, with no caption, check or caution. Invalid inputs get the validation errors as a free plan does.
   - **Configure, owned:** the full response with `locked: false`.
6. **What this device holds.** `GET /api/v1/me` answers `{ plans: [{ planId, orderNumber }] }` for the device's person's purchases that aren't refunded, newest first; ST-09 adds `builds`. No key, or a device with no person, answers empty lists, never 401. Never returns an email. Rate-limited per network address (60 a minute).
7. **API.** `locked`, `owned`, `X-Device-Key` and `/me` are in the OpenAPI document; the generated client follows.
8. Not in this change: issuing device keys to browsers (ST-02, ST-07, ST-09), links and confirm (ST-07), the browser (ST-03).

## Assumptions
- CR-33's `PriceCents` and `Build` fields exist.
- Tests use a paid test plan and seed people, devices and purchases directly, so they don't depend on Stripe or a real plan.

## Acceptance criteria
1. **ST-01.AC1** Given a paid test plan at an uncommon size and no key, then `locked: true`, every part size and position is a multiple of 1/2 in, there is no `boardLayout`, `sheets` or `storyStick`, and no step has a caption, check or caution.
2. **ST-01.AC2** Given a device joined to a person with a purchase of that plan, then the full response comes back with `locked: false` and plan detail `owned: true`.
3. **ST-01.AC3** Given a device with no person, a device whose person bought another plan, a refunded purchase, or an unknown key, then the answer is the same as with no key.
4. **ST-01.AC4** Given a purchase of version 1, when the plan is at version 2, then it still owns it.
5. **ST-01.AC5** Given the tote wall, then every response is byte for byte what it was before this change, with or without a key.
6. **ST-01.AC6** Given `Plans__ShowUnreleased` off, then the plans list holds live paid plans, and a `Coming` plan still answers 404.
7. **ST-01.AC7** Given ` Alex@Example.com` and `alex@example.com`, then one person.
8. **ST-01.AC8** Given the database and the logs of a test run, then no table holds a device key or email-link token itself, and no log holds a key, token or email address.
9. **ST-01.AC9** Given a person deleted, then their devices and links are gone and their purchases keep the order number with no email.

## Questions
(none)

## Implementation notes
**Built**
- The lock is in `PlanEngine` (PA-D1): `Configure(..., owned: false)` answers a paid plan with the locked preview unless told the device owns it, so a later caller (the PDF) that forgets to ask gets the preview. `LockedPreview` does the rounding and strips step words; the locked result holds no board or sheet layout (the story's `sheets` is `sheetLayout` in the API).
- `IsReleased` now means live (PA-D12).
- `people`, `devices`, `purchases`, `links` (migration `PeopleAndPurchases`), with `People` and `Devices` in `Plans.Data/Accounts`.
- `GET /api/v1/me`; `locked` and `owned` on paid plans only, so a free plan's answers are unchanged.

**Decisions the story left open**
- A locked size never rounds below 1/2 in: a part under 1/4 in thick would otherwise round to nothing. Positions round to the nearest 1/2 in with no floor.
- Turns and bevels keep their angle as a slope over 1 to three places, because a plan's own rise and run can be real part sizes. Hinge origins, slide distances and exploded offsets round to the nearest 1/2 in like positions (changed in review; they were exact).
- Invalid inputs on an unowned paid plan answer as before, plus `locked: true`.
- The device key is read from the request, not bound as an action parameter: MVC logs arguments at Trace level.
- `boardLayout` is now optional in the OpenAPI document, so two lines in `web/` (`plan-top.ts`, `build-data.ts`) accept it being absent. No screen changes.
- `ImmutabilityTests` leaves `Accounts/` out of its no-update, no-delete scan and instead checks that folder never names a reference table.
- CR-20's tests used a live paid plan to stand for "not released"; they now use a `Coming` one.

**Not done**
- The three paid plans aren't in production yet: they are still announcements, and each is served once its own story registers it as live.
- Nothing issues a key to a browser or sends it (ST-02, ST-03, ST-07, ST-09). `Devices.IssueAsync` and `People.FindOrCreateAsync` have no endpoint yet.
- The database tests need Docker, which wasn't running on the build machine: they run in CI.

**Tests**
| AC | Test |
|---|---|
| AC1 | `PaidLockApiTests.ST01_AC1_*`, `LockedPreviewTests.ST01_AC1_*` |
| AC2 | `PaidLockDatabaseTests.ST01_AC2_*` |
| AC3 | `PaidLockDatabaseTests.ST01_AC3_*`, `PaidLockApiTests.ST01_AC3_*` |
| AC4 | `PaidLockDatabaseTests.ST01_AC4_*` |
| AC5 | `PaidLockApiTests.ST01_AC5_*`, `ToteWallFixtureTests` |
| AC6 | `PaidLockApiTests.ST01_AC6_*` |
| AC7 | `PaidLockDatabaseTests.ST01_AC7_*` |
| AC8 | `PaidLockDatabaseTests.ST01_AC8_*`, `PaidLockApiTests.ST01_AC8_*` |
| AC9 | `PaidLockDatabaseTests.ST01_AC9_*` |

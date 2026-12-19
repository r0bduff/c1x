# ST-09: Saved builds: sizing and progress on the server

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story |
| Agent | Back end |
| Size | M |
| Release | 0.6.0 |
| Depends on | ST-01, ST-07 (links), ST-04 (the saved-build email) |
| Design refs | PA-D18 to PA-D21; board `EmailGate`; site map "Technical requirements" §3; EP-Builds-and-Guide ST-04 (what progress the build page keeps today: `have`, `done`, `last`) |

## Intent
To save a build's size and progress on the server against the builder's email, so someone who starts the tote wall on their phone can pick it up on the shop computer, and a buyer's progress follows them too, because Robert wants the server to track progress and the browser alone loses it.

## What changes
- **New in Plans.Data:** a `builds` table, and a nullable build id on `links` (ST-01).
- **New:** `POST /api/v1/builds` (save with an email), `PUT /api/v1/builds/{id}/progress`, and `builds` in `GET /api/v1/me`.

## Already built, kept as is
The build page and step player keep progress in local storage under `progressKey` (EP-Builds-and-Guide ST-04); ST-10 makes them also write here. The plan page's address query is the design (foundational decision 6).

## Definition of done
This change is complete when a build can be saved with an email, its progress written and read back by any device that may see it (PA-D18), the same size finds the same build, and the builder gets the saved-build email.

## Verified when
1. Saving the default tote wall with an email answers a build id and a device key, and the email lands in Mailpit.
2. Writing step 8 as the last step, then confirming the emailed link on a second device, shows that build with step 8 in that device's `/me`.
3. Saving the same size again with the same email returns the same build.

## Requirements
1. **Table.** `builds`: id (short, readable, 8 Crockford base32 characters, unique), person id, device id (the device that saved it), plan id, plan version, query (the plan page's address query, canonical: keys sorted, values as the plan page writes them), query hash (SHA-256 of `{plan id}@{version}?{canonical query}`, indexed), progress (JSON: `have` string list, `done` number list, `last` number; at most 8 KB), created, updated. Unique on person, plan id and query hash. Deleting a person deletes their builds (PA-D21).
2. **Save.** `POST /api/v1/builds` with `{ email, planId, version, query }` and the device's key if any.
   - The plan must be served (CR-20) and the query must configure without errors, else 400 with the configure errors.
   - A paid plan needs the device to own it (ST-01), else 404 as for an unknown plan; a free plan needs nothing but the email.
   - Finds or creates the person and the build (same person, plan and query hash finds the existing one). A request with no key gets a new device, not joined to any person (PA-D18). Records the device on a new build.
   - Issues a link for the build (ST-07) and asks ST-04 for the saved-build email, only when the build is new.
   - Answers `{ buildId, deviceKey? }`.
   - Limits: 10 saves an hour per network address, 3 new builds an hour per email; past them, 429.
3. **May see.** A device may read and write a build when the build's device is this device, or this device is joined to the build's person (PA-D18). Anything else answers 404.
4. **Progress.** `PUT /api/v1/builds/{id}/progress` with `{ have, done, last }` replaces the progress and sets updated. Last write wins. Over 8 KB, or numbers outside the plan's steps, answer 400. Limit 120 a minute per device.
5. **Read back.** `GET /api/v1/me` gains `builds: [{ buildId, planId, version, query, progress, updated }]`: every build this device may see, newest updated first, at most 20. A paid build whose purchase is refunded drops out.
6. **Paid builds.** When an owned paid plan's build page saves progress for the first time, the front end calls Save with no email; the server takes the device's person (ST-01) and answers 400 when there is none. So a buyer is never asked for an email again.
7. **API.** All of the above in the OpenAPI document; the generated client follows.
8. Not in this change: the email step page and wiring the build page (ST-10), the My plans row (ST-08), the PDF's email gate (0.7.0).

## Assumptions
- Plan versions stay registered (design doc §5.7), so a saved build reopens on its own version.

## Acceptance criteria
1. **ST-09.AC1** Given a save of the tote wall with an email and no key, then a build, a new device key, a person, and one saved-build email.
2. **ST-09.AC2** Given the same save again from the same device, then the same build id and no second email.
3. **ST-09.AC3** Given a save with a stranger's email, then the device sees only that build, and none of the stranger's purchases or other builds.
4. **ST-09.AC4** Given progress written by device A, when device B confirms the build's link, then B's `/me` holds the build with that progress.
5. **ST-09.AC5** Given a device that may not see a build, then reading or writing it answers 404.
6. **ST-09.AC6** Given a paid plan not owned, then save answers 404; owned, with no email, the build belongs to the device's person.
7. **ST-09.AC7** Given a query that doesn't configure, then 400 and no build.
8. **ST-09.AC8** Given progress over 8 KB, then 400 and the old progress is kept.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

# CR-12: Send the build link again on a second device

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Change request (→ ST-09, ST-10) |
| Agent | Back end |
| Size | S |
| Release | 0.7.0 |
| Depends on | [DF-010](../defects/DF-010_Two-builds-of-one-plan.md) (one build per plan); ST-04 (the saved-build email), ST-07 (links), ST-09 (saved builds), ST-10 (the email step), all built in 0.6.0 |
| Design refs | Follow-up #437 and its comment; PA-D18, PA-D25; board `EmailGate` |

## Intent
To email the build's link again when someone saves a plan they already saved on another device, so the builder can carry on at the shop computer without hunting for the first email, because today the server sends nothing and the page can only point at an old email.

## What changes
- **ST-09 Req 2** sent the saved-build email only for a new build. It now also sends it when the build exists and this device may not see it.
- **ST-09 Req 6** saved a paid build under the device's person first. It now saves it under the person who bought the plan, or the device's person when the buyer was deleted.
- **ST-10**'s message on the email step now says a new link was just sent.

## Already built, kept as is
What a device may see (PA-D18): the build still doesn't open on the new device until its emailed link is confirmed. The saved-build email, links and limits. The email step already stays put when this device may not open the build.

## Definition of done
This change is complete when saving an already saved plan, at any size, from a second device sends that build's link to the typed email and tells the builder to check their inbox, and a buyer who uses two emails finds their paid build under the email they bought with.

## Verified when
1. On UAT, save the default tote wall in one browser, then save it with the same email in a fresh browser. A second email lands in Mailpit and the page says to check your inbox.
2. Opening that second email's link in the fresh browser and confirming opens the build with its progress.
3. Saving the same size again in the first browser sends no email.

## Requirements
1. **Send the link again.** When a save with an email finds an existing build that this device may not see (ST-09 Req 3), the server issues a link for it (ST-07) and sends the saved-build email. The answer stays `{ buildId, deviceKey? }`, the device is not joined to the person or the build, and the build keeps its size and progress whatever size was typed (DF-010 Req 7). A device that may see the build gets no email, as today.
2. **Limit.** These emails count in the same 3 an hour per email as new builds; past it, 429 and no email.
3. **The email step's words.** When the save works but this device may not open the build, the page shows "This build is already saved with that email. We've just sent you a new link. Check your inbox and open it here." On 429 it shows "Too many tries. Try again in an hour." Both fit at 375 × 812 with touch and at 1280 × 800.
4. **Paid builds belong to the buyer.** A save with no email for a paid plan puts the build under the person on the device's purchase of that plan, even when the device is joined to a different person. When a purchase this device can still open has no person any more, because the buyer asked to be deleted (PA-D21), the build goes under the person this device is joined to, as today. The device that saved it can still see it (ST-09 Req 3). Builds already saved stay where they are.
5. **A paid build saved elsewhere.** When a save with no email answers 400 because the buyer already saved this plan on another device, the build guide and step player show the server's message, "This build is saved on another device. Open the link in its email to pick it up here.", and keep the progress on this device.
6. Not in this change: opening the build without its link, moving old builds between people, the PDF email (EP-Builds-and-Guide ST-12).

## Assumptions
- One card covers both sides because the page changes are messages only.

## Acceptance criteria
1. **CR-12.AC1** Given a tote wall saved by device A, when device B saves the same or another size with the same email, then the same build id is answered, the build doesn't change, one saved-build email with a working link is sent, and B's `/me` doesn't list the build.
2. **CR-12.AC2** Given B then confirms that link, then B's `/me` holds the build with A's progress.
3. **CR-12.AC3** Given the same save again from device A, then no email is sent.
4. **CR-12.AC4** Given the email's 3 an hour are used, when device B saves, then it answers 429 and sends nothing.
5. **CR-12.AC5** Given the save works but `/me` doesn't list the build, then the email step shows Req 3's first line and doesn't open the guide, at 375 × 812 and 1280 × 800.
6. **CR-12.AC6** Given a device joined to person X that owns the power tool wall through a purchase by person Y, when it saves with no email, then the build belongs to Y and this device sees it; given a purchase the device can still open has no person because Y was deleted, then the save works and the build belongs to X (deleting a buyer ends the access of a device that only paid, PA-D21, and that save answers 404).
7. **CR-12.AC7** Given an owned paid plan whose first progress save answers 400, then the build guide shows the server's message and the ticks stay on the device, at 375 × 812 and 1280 × 800.

## Questions
(none)

## Implementation notes
**Built.** `BuildsController.Save` emails the link when a save with an email finds a build this device may not see, under the same 3 an hour per email. A paid build saved with no email goes to the purchase's person, else the device's. The email step has the new words; the build guide and step player show the server's message. No schema, API shape or migration change.

**Choices the story left open**
- The email's size line is the saved build's own size, not the one just typed.
- The "saved on another device" 400 now sits under the error key `build` (was `email`), so the page can tell it from other refusals. Its words are unchanged.
- In the build guide the message stays at the bottom of the screen; in the step player it sits under the phases. It goes once this device can see the build.
- AC6's second half is corrected above: a real deletion also removes a paid-only device's access, so the fallback only applies to a purchase the device can still open.

**Tests**
- `SavedBuildTests` (PostgreSQL; skipped without Docker, run in CI): `CR12_AC1_AC2_AC3_…`, `CR12_AC4_…`, `CR12_AC6_…`.
- `web/e2e/saved-build.spec.ts`: `CR12_AC5` (both lines) and `CR12_AC7` (guide and player), phone and desktop.

**Not checked here:** "Verified when" on UAT (Mailpit delivery).

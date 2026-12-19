# ST-10: The free plan's email step and progress that follows you

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story (→ EP-Builds-and-Guide ST-04) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 |
| Depends on | ST-03 (device key helper), ST-09 |
| Design refs | boards `EmailGate`, `EmailGatePhone`, `Build`, `StepPlayer`; PA-D19, PA-D20; EP-Builds-and-Guide ST-04 (progress on the device) |

## Intent
To ask for an email before the free plan's build guide opens, and to save every build's progress on the server as well as the device, so a builder can switch from phone to shop computer mid-build, because Robert wants the build tied to an email and progress tracked by the server.

## What changes
- **New:** the email step, Save your build (board `EmailGate`), at `/:planId/build/save`.
- **EP-Builds-and-Guide ST-04** kept progress only in local storage under `progressKey`. It now also writes it to the server's build, and reads the server's copy when it's newer.
- The plan page's "Start building →" for the free plan goes to the email step unless this device already has a saved build for that size.

## Already built, kept as is
The build page, step player and their local progress (still the first thing drawn, so the page works offline). The plan page content stays open with no email (PA-D19).

## Definition of done
This change is complete when the free plan's build guide can't be opened without an email the first time, the email step saves the build and opens the guide, and progress made on one device shows on another once its link is confirmed.

## Verified when
1. On UAT in a fresh browser, "Start building →" on the tote wall shows Save your build; typing an email opens the build guide and a saved-build email is in Mailpit.
2. Ticking steps, then opening that email's link in another browser and confirming, shows the same steps ticked there.
3. An owned paid plan's build guide opens with no email step.

## Requirements
1. **The email step** follows the board: eyebrow "{plan name} · free plan", "Save your build", the build's size line from configure's summary, the email field and helper line ("This saves your build. It doesn't join you to a mailing list…"), "Start building →". Pressing it with an invalid address shows the board's message. With a valid one it calls save (ST-09), stores any device key, and opens the build page at the same query. Links to Get my plans back and Legal and privacy (`/legal#privacy`), and "← Back to the plan".
2. **The gate.** Opening `/:planId/build` or its steps for a free plan when `/me` holds no build for this plan and query sends the visitor to the email step with the same query. A paid plan's build page needs `owned` (ST-01) and never shows the email step; the first progress save calls save with no email (ST-09 Req 6).
3. **Writing progress.** Whenever the build page or step player changes `have`, `done` or `last`, it updates local storage as today and, at most once every 2 s, sends `PUT …/progress` for the build. A failed write is retried on the next change; nothing is shown to the user unless the server answers 404, which drops the build id and returns to the email step for a free plan.
4. **Reading progress.** On open, the page draws local progress first, then reads the build from `/me`; when the server's `updated` is newer than the local copy's, it replaces the local copy and redraws.
5. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800.
6. Not in this change: the PDF's email box (0.7.0), the My plans row (ST-08).

## Assumptions
- The local copy gains an `updated` time; an old copy without one counts as older than the server's.

## Acceptance criteria
1. **ST-10.AC1** Given a fresh browser, when the tote wall build page is opened, then the email step shows with the same query.
2. **ST-10.AC2** Given a valid email, when "Start building →" is pressed, then save is called once and the build page opens.
3. **ST-10.AC3** Given a step ticked, then within 2 s one progress write carries it.
4. **ST-10.AC4** Given a server copy newer than the local one, then the page shows the server's progress.
5. **ST-10.AC5** Given an owned paid plan, then the build page opens with no email step and the first progress write saves with no email.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

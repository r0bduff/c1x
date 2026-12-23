# DF-010: My plans can hold two builds of the same plan

| Field | Value |
|---|---|
| Status | Open |
| Severity | Major |
| Found in | EP-Paid-Plans/ST-08, ST-09 and ST-10 |
| Found in build | 0.6.0 on UAT, 2026-12-23 |
| Fixed in build | – (filled when fixed) |
| Found by | Robert |
| Golden case that should have caught it | none: page and database behaviour, covered by API and browser tests (see Fix notes) |
| Card fields | Back end · Opus · Size M · Release 0.7.0 · Depends on: none |

## Steps to reproduce
1. Open the tote wall, start building, and finish some steps.
2. Go back to the plan, change its size, and start building again with the same email.
3. Open Plans.

## Expected
One tote storage wall in My plans. A person has one build of each plan and can change its size, and make new steps and a new PDF from it, as often as they like. (Robert, 2026-12-23: "The user is always adjusting the same instance of that plan"; PA-D30.)

## Actual
Two tote storage walls, each with its own size and step. A build is looked up by person, plan **and size**, so every size saved becomes another build. Paid plans do the same on the first tick at a new size.

## Fix notes

### Requirements
1. **One build per person per plan**, free or paid. The database holds to it, so two requests at the same moment can't make two.
2. **Changing the size changes that build.** It keeps its id, so its emailed links open it at its current size, and it moves to the plan's newest version. No new email is sent, the free plan doesn't ask for the email again, and there is no hourly limit beyond the one progress writes have (ST-09 Req 4).
3. **Nothing done yet** (no step finished, no shopping item ticked): "Start building →" at a new size changes the build and opens the guide, with no question.
4. **Something done:** it asks first, on the save page. Heading "Change your build?" Text: "You're on step {n} of this build: {its size line}. Changing the size starts your steps and shopping list over." Buttons "Keep my build", which opens the guide at the build's own size, and "Change to this size". The guide or a step opened at another size's address does the same.
5. **Starting over is complete.** The finished steps, shopping ticks and last step are cleared on the server and on the device, for every size of that plan, so going back to an old size never brings old ticks back.
6. **The server guards it.** Changing a build that has something done needs the request to say so; otherwise 409 and nothing changes. A progress write says which size and version it is for; if the build has changed since, it answers 409, nothing is saved, and the page shows Req 4's question.
7. **Only a device that may see the build can change it** (PA-D18). Someone else typing the same email at another size changes nothing: the page tells them to check their inbox (CR-12).
8. **My plans shows one card per plan.** A bought plan with a build is one card: "Owned · building", its size and "Pick up at step {n} →". A bought plan with no build keeps its card. `/me` returns one build per plan, the last one worked on, also when a device can see builds from two emails.
9. **Doubles already saved.** The one worked on last stays. The others are kept in the database but hidden, and their emailed links open the one that stays. They still go when the person is deleted (PA-D21).
10. Not in this change: tracking two builds of one plan at once, naming builds, or going back to an earlier size's progress.

### Tests
1. **DF010_AC1** Given a tote wall build with nothing done, when building starts at another size, then `/me` has one build, with the same id and the new size, and no email is sent or asked for.
2. **DF010_AC2** Given step 15 reached, when building starts at another size, then the question shows. "Keep my build" opens the old size with its ticks. "Change to this size" opens the new size with nothing ticked, and going back to the old size shows no old ticks. At 375 × 812 and 1280 × 800.
3. **DF010_AC3** Given a change with something done that doesn't say to start over, then 409 and the build is as it was.
4. **DF010_AC4** Given a page still open at the old size, when it saves a tick after the build changed, then 409 and the new build has no such tick.
5. **DF010_AC5** Given a device that may not see the build, when it saves another size with that email, then the build's size and progress don't change.
6. **DF010_AC6** Given two saves of different sizes at the same moment, then one build exists.
7. **DF010_AC7** Given an owned paid plan with a build, then My plans shows one card for it, and changing its size keeps one.
8. **DF010_AC8** Given a database with two builds of one plan for one person, when the migration runs, then only the last one worked on shows, and the other one's emailed link opens it.
9. **DF010_AC9** Given twelve size changes in an hour, then all of them work.

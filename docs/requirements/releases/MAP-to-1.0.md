# Release map to 1.0: overlaps and moves (proposed)

Combined card review, 2026-12-15. Proposed for Robert's review; nothing here changes the board until he says yes. Item numbers are the release plan to 1.0's (project files, `c1x-research/release-plan/release-plan-to-1.0.md`). Built from the four review threads (0.4, 0.5, 0.6 and 0.7, 0.8 and later) and checked against the code on `release/0.4.0`.

## What a release costs, measured
- **Actions minutes cost nothing.** The repo is public (deployment.md), so GitHub-hosted runners are free and the $0 spending limit never bites. There's no monthly minute cap to plan around.
- **Where the minutes go** (all runs from 2026-12-07 to 2026-12-15, summed per job): 4,456 minutes. PR checks 3,488 (78%, 204 runs), UAT deploys 906 (20%), release gate and publish 62 (1.4%). About 54 PRs merged into `release/0.4.0`, so roughly 80 minutes per merged PR against about 30 per release.
- **So the cost that matters is per card, not per release:** each card is a build run and a review run by an agent, plus the PR checks, plus Robert's review. A release adds one QA pass, one release record and one UAT sign-off by Robert.
- **What saves money:** fewer, fuller cards; building each component once instead of reworking it in a later release; and sections that already handle locked content so 0.7 needs no change per section. Dropping a release saves one sign-off, which is worth doing only where the release adds nothing a visitor can see.

## Work that would be done twice, and the one place it goes
| Overlap | Done once in | Why |
|---|---|---|
| Server lock (CR-20, 0.5) and the paid lock (40, 0.7) | CR-20's catalog check, extended in 0.7 | One place decides what a visitor gets |
| Sections that show lengths, steps or prices (0.5, 0.6) and the 0.7 lock | Each section draws nothing, or a locked panel, when the server leaves a field out (an AC in each 0.5 and 0.6 story) | Then 0.7 changes only the server, not every section |
| Cut list with letters (15) on the plan page and the build page | One component, built in 0.6 for both pages | The data is in the 0.5 configure result; the page comes once |
| Board cutting diagram (23, 0.5) and plywood sheet diagram (53, 0.8) | One diagram for boards and sheets, 0.6 build page | Same drawing of rectangles; ST-02 already gives the sheet layout |
| Step playback: Watch it build (CR-16, 0.5) and the step player (25, 0.6) | CR-16 in 0.6, beside the player that drives it | The Home showcase it was written for is gone |
| Step camera, exploded offsets (12, 0.5) and the exploded view (27, 0.6) | 0.6 engine story; the free sample step with the 0.7 paid preview | Nothing uses them until then (CR-21 Req 12 already says so) |
| Bevel along a board (28, 0.6) and angles across a board (60, 0.9) | One angled-cut change in 0.6 | Same cut math; clipped corners already draw tapers |
| Grooves, dados, stepped rabbets (50, 52, 0.8), birdsmouth notches (65, 0.9), half laps (67, 0.9) | One recessed-cut change in 0.8, reused by 0.9 | The engine has three cut kinds today (Hole, Slot, Clip); add the family once |
| Catalogue facts (#213), tote brands (21), tool presets (49), bird presets (69) | #213 in 0.5 with the tote brand rows; later presets are data rows | One mechanism, three data sets |
| Server PDF (35, 0.6) and the order number on it (43, 0.7) | PDF in 0.7 | Built once with the lock and order number in place |
| Plan cards: cents prices, first-build price and badge, test-built stamp (75), Unlock button (72), 3D on paid cards (74) | One plan-card change in 0.7, with the paid preview (44) | Cards already changed in 0.4 (CR-07); avoids two more reworks |
| Test purchase in 0.7 (45) and again at 1.0 (81) | 45 is the card; 81 is a QA checklist run | 81 changes no code |
| Photo email link (78) and email sign-up (79), 0.10 | 78 in 0.6's finish line; 79 with the email sender | A mailto needs no back end; customer build counts start from it |
| Size panel warnings (19) and wording bugs #191, #198, #241 | DF-003 fixes the text in 0.4; 19 only shows it in 0.5 | The board-length error already shows in 0.4 |
| Print stylesheet (36) and the server PDF (35) | 36 only hides the site frame, inside the build page story | The PDF is the real print path |
| Save design and detail figures, said to be 0.5 in 0.4 docs | After 1.0 (items 85, 91); docs corrected in this PR | The address and share link are the saved design until then |

## Moves, item by item
Only items that move, merge or close are listed; everything else stays where the release plan puts it.

| Item | From | To | Reason |
|---|---|---|---|
| CR-12 privacy names the traffic stats | no release | 0.4 | The Legal page says "no analytics" while Umami runs on every page |
| DF-003, DF-004 | 0.5 / after 1.0 | 0.4 | Bugs in built stories; Robert's rule is fix, don't park |
| Tip card "The tip jar opens soon." (HA-D8) | 0.4 | Hidden until the tip link exists (0.7) | No "coming soon" anywhere; a small change to the coffee card |
| 9 Product rules file | no card | Docs PR before 0.5 stories | Docs only, so no UAT deploy |
| #213 catalogue facts + 21 tote brands | no release / 0.5 | 0.5, one story | Tote brand rows wait on Robert's measurements |
| 12 Step camera, exploded offsets | 0.5 | 0.6 (sample step 0.7) | Used first by the player and exploded view |
| 15 Cut list with letters | 0.5 | 0.6 | Built once for both pages; data stays in 0.5 |
| 18 File cabinet workbench | 0.5 | 0.6 | Waits on Robert's spec; hidden until 1.0 either way |
| 19 + 20 Warnings and common sizes | 0.5, two items | 0.5, one size-panel change | Same panel, same agent |
| 22 Watch it build (CR-16) | 0.5 | 0.6 | Beside the step player that drives it |
| 23 Cutting diagram | 0.5 | 0.6, boards and sheets | Its home is the build page |
| 24 Timing test | 0.5 | AC in Cut Optimizer ST-01 | The layout is the heaviest new work in configure |
| 28 + 60 Angled cuts | 0.6, 0.9 | 0.6, one change | Same cut math |
| 34 Garage mode | 0.6 | Inside the step player story | A token swap on the player's screen |
| 35 Server PDF | 0.6 | 0.7 | Order number and lock arrive in 0.7 |
| 36, 37 Print styles, end-of-build tip | 0.6 | Inside the build page story | A few lines each |
| 38 Story stick | 0.6 | After 1.0 | Needs plan-declared marks (an engine change) for one plan; first to cut anyway |
| 47 Region note | 0.7 | Inside checkout | One line of copy |
| 50, 52, 65, 67 (half laps) Recessed cuts | 0.8, 0.9 | 0.8, one change | One cut family |
| 53 Plywood cutting diagram | 0.8 | Closed into 23 (0.6) | Same diagram |
| 55 Round holes and ports | 0.8 | 0.8, smaller | Holes exist in the engine; only display is new |
| 57 Face frames and doors | 0.8 | 0.8, smaller | Doors swing with 0.6 moving parts |
| 59, 60, 61 Outdoor lumber, angles, panels | 0.9 | 0.9, smaller | Treated boards, clipped corners and sheet stock exist |
| 71 Grouped by area | 0.10 | Closed | The Plans page already filters by area |
| 72, 74, 75 Unlock button, 3D cards, badges | 0.10 | 0.7 plan-card change | One rework instead of three |
| 73 Legal and Privacy | 0.10 | Safety notes and load limits in each generator story; store links and Stripe wording at the end of 0.9 | Each plan's limits belong with its numbers |
| 76, 77 Page titles, analytics events | 0.10 | End of 0.9 | Must cover all 14 plans; 1.0 is fixes only |
| 78 Photo email link | 0.10 | 0.6 finish line | Customer build counts start from it |
| 79 Email sign-up | 0.10 | End of 0.9, if the email sender is chosen | Waits on the sender and a postal address |
| 81 Full test purchase | 1.0 card | 1.0 QA checklist | Repeats 45 with no code change |
| Generators (51, 54, 56, 58, 62–64, 66, 68, 70) | one item each | Two stories each: inputs, generator and golden cases; then steps | How the tote wall was built; keeps each PR reviewable |

## Suggested release count
Six more releases after 0.4: **0.5, 0.6, 0.7, 0.8, 0.9, 1.0.** 0.10 goes away: 71 closes, 72, 74 and 75 join 0.7, and the rest ends 0.9.

- **0.5 What to buy:** lock, steps in phases, part letters, sheet goods, board and sheet layout, catalogue facts and tote brands, size panel, shopping list.
- **0.6 Build guide:** build page (cut list, cutting diagram, finish line), step player (Watch it build, progress, garage mode), exploded view, angled cuts, moving parts, hardware look, wall inputs; power tool wall, fold-down bench and workbench generators, hidden.
- **0.7 Money:** paid lock, checkout, purchase record, unlock link, PDF, paid preview, one plan-card change, resend, test purchase.
- **0.8 Woodshop and house:** recessed cuts, tool presets, holes, face frames; four generators, hidden.
- **0.9 Garden, yard and launch content:** outdoor stock, rafters, curves, bird presets; six generators, hidden; then Legal, titles, analytics events and sign-up across all 14.
- **1.0 Launch:** checks at three sizes, QA test purchase, frozen candidate, Stripe live.

0.8 and 0.9 could ship as one release, since everything in them is hidden until 1.0. That saves one sign-off but leaves about 30 cards in one release branch with no live point between them, so the split is kept.

These merges and moves remove about 25 cards across 0.5 to 1.0 if all are taken, while splitting each generator in two adds about 10. Net, about 15 fewer cards to build, review and test.

## Still with Robert
- The email sender (unlock links, resends, review emails, sign-up).
- The workbench spec and the tote brand measurements.
- Protecting `main` with required checks: it has no rule today (the release-branch rule requires `CI passed`).
- Plan id `drill-battery-wall` for the power tool and battery wall: keep it or rename before CR-20 is built, since ids are hard to change after.
- Jump pills (#187): the code meets the 44 px touch rule with a 40 px pill (SS-D17); a 44 px drawn pill is his call.
- CR-12: is Umami self-hosted, and does the session recorder mask what people type?

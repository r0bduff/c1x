# Release map to 1.0: overlaps and moves

Combined card review, 2026-12-15. Applied on Robert's go-ahead the same day (the analysts may write missing cards and update issues; 0.5 first, and 0.5 includes the wireframed website as front-end code, wired up later). Item numbers are the release plan to 1.0's (project files, `c1x-research/release-plan/release-plan-to-1.0.md`). Built from the four review threads (0.4, 0.5, 0.6 and 0.7, 0.8 and later) and checked against the code on `release/0.4.0`.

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
| Cut list with letters (15) on the plan page and the build page | One component on the build page, 0.5 (EP-Builds-and-Guide ST-01) | The plan page shows how it goes together, not lengths, so a paid preview never shows cut sizes |
| Board cutting diagram (23), plywood sheet diagram (53, 0.8) and Home's example figure | One diagram for boards and sheets on the build page, also drawn on Home (BG ST-11, 0.6; Robert moved it from 0.5 on 2026-12-15) | Same drawing of rectangles; Cut-Optimizer ST-02 (0.6) gives the sheet layout |
| Step playback: Watch it build (CR-16) and the step player (25) | Both in 0.5: CR-16 builds the playback, BG ST-03 drives it | The wireframed site ships in 0.5; the player reuses CR-16's playback, never a second one |
| Step camera, exploded offsets (12) and the exploded view (27) | 0.6, BG ST-06 and ST-07; the plan page's exploded still is a UAT-only sample until then (PP CR-10) | Nothing else uses them (CR-21 Req 12 already says so) |
| Bevel along a board (28, 0.6) and angles across a board (60, 0.9) | One angled-cut change in 0.6 | Same cut math; clipped corners already draw tapers |
| Grooves, dados, stepped rabbets (50, 52, 0.8), birdsmouth notches (65, 0.9), half laps (67, 0.9) | One recessed-cut change in 0.8, reused by 0.9 | The engine has three cut kinds today (Hole, Slot, Clip); add the family once |
| Catalogue facts (#213), tote brands (21), tool presets (49), bird presets (69) | #213 in 0.5 (EP-Plan-Engine CR-34, shown by EP-Plan-Page CR-11) with the tote brand rows; later presets are data rows | One mechanism, three data sets |
| Server PDF (35) and the order number on it (43, 0.7) | PDF in 0.7 (BG ST-08); the plan page's PDF box is a UAT-only draft from 0.5 (PP CR-13) | Built once with the lock and order number in place |
| Plan cards: cents prices, first-build price and badge, test-built stamp (75), Unlock button (72), 3D on paid cards (74) | One plan-card change in 0.6 (EP-Home-and-About CR-09, moved from 0.7 with the money work), with the paid preview (44) | Cards already changed in 0.4 (CR-07); avoids two more reworks |
| Test purchase in 0.7 (45) and again at 1.0 (81) | 45 is the card; 81 is a QA checklist run | 81 changes no code |
| Photo email link (78) and email sign-up (79), 0.10 | 78 in 0.5's finish line (BG ST-02); 79 with the email sender | A mailto needs no back end; customer build counts start from it |
| Size panel warnings (19), common sizes (20) and wording bugs #191, #198, #241 | DF-003 fixes the text in 0.4; PP CR-11 shows checks and sizes in 0.5, fed by PE CR-26 | The board-length error already shows in 0.4 |
| Print stylesheet (36) and the server PDF (35) | 36 only hides the site frame, inside the build page story | The PDF is the real print path |
| Wireframed pages (0.5) and the data that fills them (0.5 to 0.7) | Pages built once in 0.5; sections without data are UAT-only samples shaped like the future field (SS-D18) | A display section goes live by itself when its field arrives, so no second front-end card; only actions (buy, email, resend, PDF) need a wiring card |
| Save design and detail figures, said to be 0.5 in 0.4 docs | After 1.0 (items 85, 91); docs corrected in this PR | The address and share link are the saved design until then |

## Moves, item by item
Only items that move, merge or close are listed; everything else stays where the release plan puts it.

| Item | From | To | Reason |
|---|---|---|---|
| CR-12 privacy names the traffic stats | no release | 0.4 | The Legal page says "no analytics" while Umami runs on every page |
| DF-003, DF-004 | 0.5 / after 1.0 | 0.4 | Bugs in built stories; Robert's rule is fix, don't park |
| Tip card "The tip jar opens soon." (HA-D8) | 0.4 | Removed in 0.6 (Robert, 2026-12-22: out of scope) | EP-Home-and-About CR-11, HA-D17 |
| 9 Product rules file | no card | Done: [PRODUCT-RULES.md](../PRODUCT-RULES.md) | Docs only, so no UAT deploy |
| #213 catalogue facts + 21 tote brands | no release / 0.5 | 0.5, EP-Plan-Engine CR-34 and EP-Plan-Page CR-11 | Tote brand rows wait on Robert's measurements |
| 12 Step camera, exploded offsets | 0.5 | 0.6 (BG ST-06) | Used first by the exploded view |
| 15 Cut list with letters | 0.5 | 0.5, on the build page (BG ST-01) | The build page moved into 0.5 with the wireframed site |
| 18 File cabinet workbench | 0.5 | 0.6 | Waits on Robert's spec; hidden until 1.0 either way |
| 19 + 20 Warnings and common sizes | 0.5, two items | 0.5, one size-panel change | Same panel, same agent |
| 22 Watch it build (CR-16) | 0.5 | Stays 0.5 | The step player that drives it is 0.5 too |
| 23 Cutting diagram | 0.5 | 0.6, boards and sheets, build page and Home (BG ST-11); 0.5's build page shows a sample (Robert, 2026-12-15) | Its home is the build page |
| 25, 26 Step player, build page | 0.6 | 0.5 (BG ST-01 to ST-04) | Robert: the wireframed site ships in 0.5, wired up as data lands |
| 24 Timing test | 0.5 | AC in Cut Optimizer ST-01 | The layout is the heaviest new work in configure |
| 28 + 60 Angled cuts | 0.6, 0.9 | 0.6, one change | Same cut math |
| 34 Garage mode | 0.6 | 0.5, theme in SS CR-13, switch in BG ST-04 | A token swap |
| 35 Server PDF | 0.6 | 0.7 (BG ST-08, ST-09, ST-12 email, ST-13 the plan page's box); the box is a 0.5 draft | The lock and order numbers arrive in 0.6, so the PDF is built once on top of them |
| 36, 37 Print styles, end-of-build tip | 0.6 | 0.5, inside BG ST-02 | A few lines each |
| 38 Story stick | 0.6 | After 1.0 (BG ST-05, PE CR-28; Robert, 2026-12-15) | Only the tote wall uses it, and Robert doesn't think it needs one |
| 44, 46 Paid preview, resend page | 0.7 | Front end 0.5 as UAT-only drafts (PP CR-14, SS CR-14); wired in 0.6 (EP-Paid-Plans, PA-D12) | Built from the boards once; 0.7 only wires the buy and the email |
| 11, 13, 14, 17 At a glance, how it goes together, tools, finishing, questions | 0.5, 0.6 | Page sections 0.5 (PP CR-10, CR-13); content 0.6 (PE CR-27) | Sections show samples on UAT until the plan sends its words |
| 47 Region note | 0.7 | Inside checkout | One line of copy |
| 50, 52, 65, 67 (half laps) Recessed cuts | 0.8, 0.9 | 0.8, one change | One cut family |
| 53 Plywood cutting diagram | 0.8 | Closed into 23 (0.6, BG ST-11) | Same diagram |
| 55 Round holes and ports | 0.8 | 0.8, smaller | Holes exist in the engine; only display is new |
| 57 Face frames and doors | 0.8 | 0.8, smaller | Doors swing with 0.6 moving parts |
| 59, 60, 61 Outdoor lumber, angles, panels | 0.9 | 0.9, smaller; the cold frame's cedar, polycarbonate and outdoor hardware move to 0.6 (EP-Plan-Engine CR-37, 2026-12-16) | Treated boards, clipped corners and sheet stock exist |
| Cold frame (generator, steps, tilted lids, glazing) | 0.9 | 0.6 (EP-Cold-Frame, EP-Plan-Engine CR-36, CR-30's `Clear` look; dev review and Robert, 2026-12-16: "Cold frame in 0.6") | It replaces the fold-down bench in 0.6 |
| 39 to 46 Money: payment review rules, lock, checkout, webhook, links, paid preview, test purchase, Get my plans back | 0.7 | 0.6 (EP-Paid-Plans, EP-Plan-Engine CR-33, EP-Home-and-About CR-09; Robert, 2026-12-18) | "Next release has working paid plans"; the PDF stays in 0.7 (PA-D19) |
| Fold-down bench | 0.6 | 0.8 (EP-Fold-Down-Bench) | It needs parent pivots and a plan generated open, which 0.6's moving parts (CR-31) no longer have |
| 71 Grouped by area | 0.10 | Closed | The Plans page already filters by area |
| 72, 74, 75 Unlock button, 3D cards, badges | 0.10 | 0.6 plan-card change (EP-Home-and-About CR-09) | One rework instead of three |
| 73 Legal and Privacy | 0.10 | Layout 0.5 (SS CR-14); safety notes in each generator story; wall-hung plans show one generic notice and no load rating (PRODUCT-RULES 21, EP-Plan-Engine CR-32); store links and Stripe wording filled as those arrive | The wireframed pages ship in 0.5; each plan's limits belong with its numbers |
| 76, 77 Page titles, analytics events | 0.10 | End of 0.9 | Must cover all 14 plans; 1.0 is fixes only |
| 78 Photo email link | 0.10 | 0.5 finish line (BG ST-02) | Customer build counts start from it |
| 79 Email sign-up | 0.10 | End of 0.9, if the email sender is chosen | Waits on the sender and a postal address |
| 81 Full test purchase | 1.0 card | 1.0 QA checklist | Repeats 45 with no code change |
| Generators (51, 54, 56, 58, 62–64, 66, 68, 70) | one item each | Two stories each: inputs, generator and golden cases; then steps | How the tote wall was built; keeps each PR reviewable |

## Suggested release count
Six more releases after 0.4: **0.5, 0.6, 0.7, 0.8, 0.9, 1.0.** 0.10 goes away: 71 closes, 72, 74 and 75 join 0.7, and the rest ends 0.9.

- **0.5 The wireframed site:** every page on the revised boards built as front end (plan page in full, build page with a sample cutting diagram, step player, Legal and Privacy, paid preview, resend and corrections as drafts, garage mode, print), plus the data that is ready: lock, steps in phases, part letters, sheet goods, board layout, catalogue facts and tote brands, common sizes and fixes, shopping list with prices. Sections still waiting on data are UAT-only samples.
- **0.6 Fill in the guide:** plan content (glance facts, assembly notes, tools, finishing, questions), the cutting diagram and sheet layout, exploded view and step cameras, angled cuts and tapers, single pivots and slides, hardware and glazing looks, tilted parts, wall inputs, stock and prices for the new plans; power tool wall, workbench and cold frame generators, on sale with the money work (lock, Stripe checkout, emailed links, saved builds, prices with cents; PA-D12).
- **0.7 The PDF:** the sized plan built on the server, with pictures, downloaded or emailed from the plan page (the money work moved to 0.6 on 2026-12-19, PA-D12; see the row below).
- **0.8 Woodshop and house:** recessed cuts, tool presets, holes, face frames, parent pivots and plans generated open; five generators (with the fold-down bench), hidden.
- **0.9 Garden, yard and launch content:** outdoor stock, rafters, curves, bird presets; five generators (the cold frame moved to 0.6), hidden; then Legal, titles, analytics events and sign-up across all 14.
- **1.0 Launch:** checks at three sizes, QA test purchase, frozen candidate, Stripe live.

0.8 and 0.9 could ship as one release, since everything in them is hidden until 1.0. That saves one sign-off but leaves about 30 cards in one release branch with no live point between them, so the split is kept.

These merges and moves remove about 25 cards across 0.5 to 1.0 if all are taken, while splitting each generator in two adds about 10. Net, about 15 fewer cards to build, review and test.

## Decided by the analysts (Robert, 2026-12-15: high-level decisions only)
- Jump pills stay 40 px drawn with a 44 px touch area (SS-D17).
- Plan id `drill-battery-wall` is kept.
- 0.5 pages are built from the revised boards and the design system now in `docs/design/revised/` and `docs/design/system/`; unfinished sections are UAT-only samples (SS-D18, SS-D19, PP-D15). Save and Fit to my space aren't built.
- Store links carry an affiliate tag only when one is configured, and the one disclosure line shows only then (PE CR-25, PP CR-12).

## Answered by Robert (2026-12-15)
- `main` is protected: the Main branch ruleset (ADR 0012) requires `release-gate` and `CI passed` on a PR; admins can bypass for docs-only pushes.
- Approved moves: the cutting diagram to 0.6 (BG ST-11, Cut-Optimizer ST-02), the server PDF to 0.7, the story stick after 1.0, the photo email into the finish line, one 0.7 plan-card change, the 1.0 test purchase as a QA run, and one 0.6 angled-cut change covering common woodworking angles, not just 45°.
- Email sender: `donotreply@cutonce.build` (unlock links, resends, sign-up).
- Umami is self-hosted; session recording is off, heat maps only (SS CR-12 copy updated).
- The tip jar is out of scope (Robert, 2026-12-22); EP-Home-and-About CR-11 removes it in 0.6.
- Workbench spec: the concept model built from his bench photos (`c1x-research/concept-models/src/models/file-cabinet-bench.js`, pedestals 14¾ × 24 × 27½ in, his pick on 2026-12-14). The plan still takes the user's own pedestal measurements.
- Tote brand presets: Robert, "give it your best guess". HDX, Commander and Member's Mark ship in 0.5.0 as listing sizes, marked unverified, with an estimated lip height, until a measured row replaces each (TW-D17, EP-Tote-Wall CR-11).

## Answered by Robert (2026-12-22)
- The paid plans built in 0.8 and 0.9 are visible on UAT and stay hidden in production until 1.0 ("paid plans visible in UAT but still hidden in prod"), as CR-20 already does for a plan that isn't released. Only 0.6's three plans go on sale before 1.0, each on the day Robert switches it on (PA-D29, EP-Plan-Engine CR-45).

## Still with Robert
Nothing as of 2026-12-15.

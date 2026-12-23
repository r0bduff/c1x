# REL-0.6.0

| Field | Value |
|---|---|
| Version | 0.6.0 |
| Status | Approved |
| Branch | `release/0.6.0` |
| Previous release | 0.5.0 (rollback target: image `ghcr.io/r0bduff/c1x-app:0.5.0`) |
| Released | – (date, commit) |

## Scope
Fill in the guide, and build the first three paid plans with working checkout, hidden on the live site until Robert switches each one on (PA-D29): the power tool and battery wall, the file cabinet workbench and the cold frame (order and dependencies in [BUILD-ORDER](../BUILD-ORDER.md) rows 16 to 17, release map in [MAP-to-1.0](MAP-to-1.0.md)).
- [EP-Plan-Engine](../EP-Plan-Engine/epic.md): CR-27, CR-29, CR-30, CR-31, CR-32, CR-33, CR-36, CR-37, CR-38, CR-39 (cut notes in the response; follow-up #411, 2026-12-22), CR-40 (step layouts), CR-45 (paid plans hidden until switched on, 2026-12-23).
- [EP-Paid-Plans](../EP-Paid-Plans/epic.md): ST-01 to ST-11.
- [EP-Home-and-About](../EP-Home-and-About/epic.md): CR-09, CR-11.
- [EP-Cut-Optimizer](../EP-Cut-Optimizer/epic.md): ST-02.
- [EP-Builds-and-Guide](../EP-Builds-and-Guide/epic.md): ST-06, ST-07, ST-10, ST-11, CR-15 (cut notes in the cut list, after PE CR-39), CR-16 (step layouts).
- [EP-Model-Viewer](../EP-Model-Viewer/epic.md): CR-17, CR-18, CR-19, CR-20, CR-21.
- [EP-Plan-Page](../EP-Plan-Page/epic.md): CR-15.
- [EP-Power-Wall](../EP-Power-Wall/epic.md), [EP-File-Cabinet-Workbench](../EP-File-Cabinet-Workbench/epic.md) and EP-Cold-Frame: ST-01 and ST-02 each; the workbench also CR-03 and CR-04; the power wall and the cold frame also CR-01. Before each ST-01 is Ready, its golden cases are recomputed at 23/32 plywood (where it uses plywood) and its epic's gate is passed.

### Scope changes
- 2026-12-16, 0.6.0 dev review and Robert ("Cold frame in 0.6"): the cold frame replaces the fold-down bench. EP-Fold-Down-Bench moves to 0.8.0, because it needs parent pivots and a plan generated open, which CR-31 no longer has. The cold frame's engine work joins 0.6: CR-36 (tilted lids), the `Clear` glazing look (CR-30, CR-18), its outdoor stock and hardware (CR-37, moved from 0.9) and the taper note (CR-29). CR-31 shrinks to single pivots and slides with no collision checks, which more than covers the bench's removed engine work. Nothing else leaves 0.6.
- 2026-12-19, Robert ("0.6 is a big release and that is okay", "Next release has working paid plans"): 0.6.0 sells the three paid plans. EP-Paid-Plans moves in from 0.7.0, rewritten for the Dec 18 site map (confirm your email, Get my plans back, My plans row, the free plan's email step, saved builds, Support form), with EP-Plan-Engine CR-33 and EP-Home-and-About CR-09. No stopgap without Stripe: 0.6.0 stays open until a test purchase passes (EP-Paid-Plans ST-06). The PDF and its email gate stay in 0.7.0. Nothing leaves 0.6. See PA-D12 to PA-D24.
- 2026-12-22, Robert's review of the workbench in UAT: four fixes join 0.6. The workbench is drawn as his approved 3D draft (EP-Plan-Engine CR-38 looks and shapes, EP-Model-Viewer CR-19 draws them, EP-File-Cabinet-Workbench CR-03), it sells at full price because he has built it (CR-04, FC-D57), models fill their frame on every page (EP-Model-Viewer CR-20), and drag viewers tilt and zoom with +, − and reset buttons (CR-21, MV-D18). Nothing leaves 0.6.
- 2026-12-22, Robert ("remove the tip jar from the project. no longer in scope"): EP-Home-and-About CR-11 removes the coffee card from Home, About, the build page and the step player, and the tip rules from the design system (HA-D17).
- 2026-12-22, Robert ("Yes rewrite CR-38"): tools become a shared library of fixed models (PE-D36). EP-Plan-Engine CR-38 now builds the library with the miter saw and shop vac and the API that serves them; EP-Model-Viewer CR-19 draws library tools; EP-File-Cabinet-Workbench CR-03 places them and shrinks to size S. The power wall's tools join the library in that plan's own change.
- 2026-12-22, Robert ("it should be able to show pieces laid flat"): the power wall's cutting steps show the pieces laid flat (follow-up #485): EP-Plan-Engine CR-40, then EP-Builds-and-Guide CR-16, then EP-Power-Wall CR-01. Nothing leaves 0.6.
- 2026-12-22, Robert ("Two strips is fine"): the cold frame gets a foam strip under each lid edge, and its plan page says how much soil it holds (follow-up #479, EP-Cold-Frame CR-01). Nothing leaves 0.6.
- 2026-12-23, Robert ("we need a feature flag coded into the 0.6 release"): the three paid plans ship hidden on the live site, and 0.6.0 goes live with only the free tote wall (EP-Plan-Engine CR-45, PA-D29). They stay on UAT. The live Stripe keys, the live webhook and the live check purchase move to the day the first paid plan is released. This needs a new UAT build after rc.62.

## Build order
1. Start any time, nothing blocks them: EP-Plan-Engine CR-27, EP-Builds-and-Guide ST-06, EP-Plan-Page CR-15.
2. Shared engine cards: EP-Plan-Engine CR-29, CR-30, CR-31, CR-32, CR-36 and CR-37 (CR-37 before CR-30, which checks the `Glazing` mark).
3. The sheet layout: EP-Cut-Optimizer ST-02.
4. Viewer and guide: EP-Builds-and-Guide ST-07 before EP-Model-Viewer CR-17 (the exploded view first, so the open and close control returns to it correctly), then CR-18, EP-Builds-and-Guide ST-10 and ST-11.
5. Plans, each ST-01 then ST-02: the power tool wall, then the workbench, then the cold frame.
5a. UAT review fixes (2026-12-22), any time: EP-Home-and-About CR-11, EP-File-Cabinet-Workbench CR-04, EP-Model-Viewer CR-20 and CR-21; EP-Plan-Engine CR-38, then EP-Model-Viewer CR-19 and EP-File-Cabinet-Workbench CR-03 side by side.
6. Paid plans, alongside 2 to 5: EP-Plan-Engine CR-33, then EP-Paid-Plans in its epic's order, with EP-Home-and-About CR-09. EP-Paid-Plans ST-06 (the test purchase) is the last card of the release.

Scope may change by agreement before the branch goes to `In UAT`; record changes here.

## Homelab and account steps
- Homelab agent: Mailpit on the UAT stack (web inbox behind Cloudflare Access) and a Cloudflare Access bypass for `POST /api/v1/stripe/webhook` on UAT (EP-Paid-Plans ST-02, ST-04).
- Homelab agent: add `Plans__Released` to the live compose file with the other new lines, and leave `PLANS_RELEASED` out of the live `.env` (EP-Plan-Engine CR-45).
- Robert: Stripe (Managed Payments, test and live keys, two webhook endpoints; the live key and webhook can wait until the first paid plan is released), Resend (free account, DNS records for `cutonce.build`), Cloudflare Turnstile (one widget, both hostnames). See the [epic](../EP-Paid-Plans/epic.md).

## UAT builds
| Build | Commit | Deployed | Tested by | Result | Notes |
|---|---|---|---|---|---|
| 0.6.0-rc.62 | `4871c33` | 2026-12-23 | Claude (release checks) | Passed | All browser tests (648 on the PC, and CI), UAT smoke check, release and security review. Test purchase ran on rc.59. |

## Test purchase
EP-Paid-Plans ST-06, on UAT `0.6.0-rc.59` (`cb5438f`), Stripe test mode, 2026-12-22 (last check 05:46 UTC Dec 23). Order **C1X-4SZ4PR** (power tool and battery wall, $5.00). Run by the build agent following [the script](../../qa/test-purchase.md); Robert sent the Support question and refunded in Stripe. **Result: passed, all 8 steps. No defects.**

| Step | Result |
|---|---|
| 1. Buy with Stripe's test card | Pass |
| 2. Returns to the plan owned, with the order number | Pass |
| 3. Purchase email in Mailpit; second browser: wrong email refused, buyer's email opens it | Pass |
| 4. Uncommon size on the owning device is unlocked; a browser that hasn't bought stays locked | Pass |
| 5. Get my plans back: working link; unknown address gets the same message and no email | Pass |
| 6. Free tote wall saved with an email, two steps ticked, picked up in a second browser | Pass |
| 7. Support question reaches Mailpit | Pass (sent by Robert, checked in Mailpit, Reply-To set) |
| 8. Refund in the Stripe test dashboard; the plan locks again | Pass (refunded by Robert): both browsers that had it are locked with the Buy button back, and the emailed link refuses the buyer's email |

Live check (Robert, on the day the first paid plan is released, PA-D29): not done.

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|

## Sign-off
Build `0.6.0-rc.62` approved on 2026-12-23 under Robert's instruction of that day to push the release to production while they slept. Do not merge to `main` until the live setup is done (live Stripe key and webhook, email, spam check, compose env lines, database backup).

## Release notes
- **Three new plans to buy.** The power tool and battery wall, the file cabinet workbench and the cold frame. Size one before you buy, then unlock it on Stripe's checkout.
- **Your plans stay yours.** An emailed link opens them on any device, Get my plans back sends it again, and My plans keeps your size and your place in the steps.
- **A fuller build guide.** A cutting diagram, cut notes, an exploded view and step camera views, and steps that lay the pieces flat.
- **A better 3D model.** Doors and lids open, angled cuts and hardware are drawn, and you can turn it any way and zoom.
- **Prices to the cent,** and a support form on the site.

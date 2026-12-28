# REL-0.7.0

| Field | Value |
|---|---|
| Version | 0.7.0 |
| Status | Released |
| Branch | `release/0.7.0` |
| Previous release | 0.6.0 (rollback target: image `ghcr.io/r0bduff/c1x-app:0.6.0`) |
| Released | 2026-12-27, 1b4499e |

## Scope
The PDF: every build's sized plan made on the server, downloaded or emailed from the plan page, behind an email for the free plan and only for the buyer of a paid one (order and dependencies in [BUILD-ORDER](../BUILD-ORDER.md) row 16, release map in [MAP-to-1.0](MAP-to-1.0.md)).
- [EP-Builds-and-Guide](../EP-Builds-and-Guide/epic.md): ST-08 (the PDF on the server), ST-09 (pictures), ST-12 (email the PDF), ST-13 (the plan page's PDF box goes live).
- [EP-Paid-Plans](../EP-Paid-Plans/epic.md): CR-12 (send the build link again on a second device).

### Scope changes
- 2026-12-19, Robert ("Next release has working paid plans"; PA-D12): the money work planned here (the lock, Stripe checkout and webhook, emailed links, the buy panel, plan cards with cents, the test purchase) moved to 0.6.0. 0.7.0 keeps the PDF and the free PDF's email gate (PA-D19: "PDF in 0.7"). Release plan item 43's order number on the PDF stays here (ST-08); its build-page half is in 0.6.0 (EP-Paid-Plans ST-03).
- 2026-12-22, review of 0.7.0 against the repo after 0.6.0's money work: ST-08 and ST-09 updated for the 0.6.0 lock, saved builds, sheet layouts, cut notes and the three paid plans; ST-12 (the "email the PDF" endpoint EP-Paid-Plans ST-04 handed on) and ST-13 (the PDF box, drawn as a draft by EP-Plan-Page CR-13) written.
- 2026-12-22, Robert: ST-09 draws a step's own pieces laid out when the step has a layout (EP-Plan-Engine CR-40, added to 0.6.0 after the review above), so the PDF matches the step player.
- 2026-12-23, the coordinator, under Robert's go-ahead to push things along: on a second device that may not open the saved build, the PDF is emailed and the page says to check the inbox (ST-12, ST-13); follow-up #437 joins 0.7.0 as EP-Paid-Plans CR-12.
- 2026-12-25, Robert ("lets fix all this except #8"): the code review's cleanup joins 0.7.0. Unused code goes (samples, SS-D26; repeating groups, PE-D39), the PDF gets its own rate limit, limits count an IPv6 network as one visitor, and PDF links open the site that made them.
- 2026-12-25, Robert, testing on UAT: the 3D models sit still and change size at once (EP-Model-Viewer MV-D23).
- 2026-12-26, Robert ("This goes straight to 0.7 release"): the ink look on eight pages, built from the mockup without story files (EP-Site-Shell SS-D27), in three steps: Support, Get my plans back and Legal with the header and footer; Plans and Show us your build; About and Home. Not in it: attaching an image on Support, which the server can't take yet.
- 2026-12-26, Robert ("This needs to go in and we will be building this into 0.7"): Show us your build says a 50% code works only for the email on file and covers the whole order, however many plans. The server does neither yet, so 0.7.0 can't go live until both are built. *(Settled 2026-12-27: the cart below covers the whole order, and the email rule is dropped with its sentence.)*
- 2026-12-27, Robert ("Okay these templates are all approved"): new designs for the six customer emails, with the logo. This replaces EP-Paid-Plans ST-04 requirement 2's "no images" and its closing line: the footer now gives support@cutonce.build, which is also the Reply-To. Still no tracking pixels. The purchase and failed-payment designs show each plan's price, any code, any tax added on top and the total, read from the Stripe session.
- 2026-12-26, Robert ("go after building the tote wall changes first. I'll review then we can continue"): the tote wall's new plan page and build page, without story files (PE-D40, TW-D40, SS-D28), as version 2 of the plan. The engine says what each step's picture shows; the pages only draw it, at every size. Live builds saved at version 1 keep version 1's pages. The workbench follows after Robert's look in UAT; the cold frame and tool wall stay as they are.
- 2026-12-27, Robert ("hand this off to that other thread to build it into 0.7"): the Power tool shelf (was the power tool and battery wall) gets the new plan page and build page, as version 2 of the plan, without story files (PW-D53 to PW-D57, PE-D44). Only the cold frame waits.
- 2026-12-27, Robert ("We should ensure they get wiped away with this upgrade so only what is in use is in the repo"): version 1 of the Power tool shelf and the file cabinet workbench, never sold, is removed with its old tool models (PW-D58, FC-D63). The tote wall keeps version 1, since it is live.
- 2026-12-27, Robert (cart mockup and handoff): a cart, so several plans are bought in one checkout and a 50% code covers them all, without story files ([PA-D34](../EP-Paid-Plans/decisions.md)).

## Build order
First, [DF-010](../defects/DF-010_Two-builds-of-one-plan.md) (one build per plan): the PDF's email gate, EP-Paid-Plans CR-12 and CR-13 rely on it.

1. ST-08, the PDF endpoint and builder.
2. ST-09 and ST-12, in either order.
3. ST-13, the plan page's box, last, since it needs both endpoints.

EP-Paid-Plans CR-12 can be built at any point after DF-010.

Two defects from the 0.6.0 release review are in this release (Robert, 2026-12-23): [DF-011](../defects/DF-011_Display-name-email-skips-mail-limit.md) at any point, and [DF-012](../defects/DF-012_Second-email-locks-bought-plan.md) after DF-010.

Scope may change by agreement before the branch goes to `In UAT`; record changes here.

## Fixes from the readiness review
Added 2026-12-23 (Robert, after the review of UAT and the code). They don't depend on the PDF and can be built beside it, in this order where it matters:
1. [EP-Plan-Engine](../EP-Plan-Engine/epic.md) CR-41 (remove "coming soon" plans, correct the project notes), first.
2. EP-Plan-Engine CR-42 (a released plan never changes), then CR-44 (one shared way to number steps), which relies on it. CR-43 (one overlap check) at any point.
3. [EP-Paid-Plans](../EP-Paid-Plans/epic.md) CR-13 (saved builds keep their version), CR-14 (the support form says "Sent" only when it is), CR-15 (open the plan while a slow payment clears), CR-16 (no country limit in the words, and the charge's name in the purchase email).
4. [EP-Plan-Page](../EP-Plan-Page/epic.md) CR-16 (At a glance fits long words), [EP-Cold-Frame](../EP-Cold-Frame/epic.md) CR-02 and [EP-Power-Wall](../EP-Power-Wall/epic.md) CR-02 (common sizes and wording).

**Robert, before UAT of CR-15:** add the two new payment events to both webhook endpoints in the Stripe dashboard.

## Added by Robert, 2026-12-23
They don't depend on the PDF.
1. [EP-Site-Shell](../EP-Site-Shell/epic.md) ST-16, ST-18, ST-17, then ST-19 ("Show us your build", with an emailed code for 50% off the next purchase). ST-16 comes after EP-Paid-Plans CR-14.
2. [EP-Home-and-About](../EP-Home-and-About/epic.md) CR-12 ("First build" becomes the New project discount), at any point.

**Robert, before UAT of ST-18, and again in live before release:** if the Stripe key is a restricted one, let it write coupons and promotion codes (ST-18's handoff). The server makes the coupon itself.

## The redesign, added by Robert, 2026-12-26
The new site pages, then the tote wall's and the file cabinet workbench's plan and build pages, each plan as a new version whose engine describes every step's picture (PE-D40 to PE-D43, TW-D40, FC-D58 to FC-D62). The cold frame and the power tool wall keep their pages until Robert finalizes their revisions.

### Written after they were built
The redesign and the other changes made straight on this branch were built before their stories existed. These stories record what was built, so the board matches the code (2026-12-27):
- [EP-Ink-Look](../EP-Ink-Look/epic.md) (new): ST-01 the header, footer, Support, Get my plans back and Legal (#560); ST-02 Plans and Show us your build (#561); ST-03 Home and About (#562).
- [EP-Drawn-Plans](../EP-Drawn-Plans/epic.md) (new): ST-01 steps describe their pictures (#563, #566); ST-02 the drawn build page (#564, #569); ST-03 the drawn plan page (#565, #569); ST-04 fewest sheets, ST-05 tools as finished 3D models, ST-06 a paid plan on the drawn pages, ST-07 the PDF's lumber and hardware (all #566).
- [EP-Tote-Wall](../EP-Tote-Wall/epic.md) CR-12 (tote wall version 2, #563) and [EP-File-Cabinet-Workbench](../EP-File-Cabinet-Workbench/epic.md) CR-05 (workbench version 2, #566).
- [EP-Model-Viewer](../EP-Model-Viewer/epic.md) CR-22 (models sit still, #559), [EP-Plan-Engine](../EP-Plan-Engine/epic.md) CR-46 (the code review's cleanup, #558), [EP-Site-Shell](../EP-Site-Shell/epic.md) CR-20 (robots.txt and llms.txt, #568).
- Already covered: DF-009's fix (#567) is in its defect file. The build loop's fix (#549) is tooling with no card, like the loop's earlier fixes.
- Not part of this write-up: the server half of Show us your build's code (only the email on file, the whole order), which isn't built yet and still blocks going live (scope change of 2026-12-26).

## Rolling back
Going back to 0.6.0 needs one step more than changing the image. [DF-010](../defects/DF-010_Two-builds-of-one-plan.md) lets the database hold only one build per person and plan, and 0.6.0 adds one for every size, so without this step a returning builder gets an error when they start a new size. Stop the app, run this on the database, then start 0.6.0:

```sql
BEGIN;
DROP INDEX ix_builds_person_plan;
ALTER TABLE builds DROP COLUMN hidden, DROP COLUMN revision;
CREATE UNIQUE INDEX ix_builds_person_plan_query_hash ON builds (person_id, plan_id, query_hash);
DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261223202313_OneBuildPerPlan';
COMMIT;
```

No build is lost. The older doubles show again until 0.7 is back; it then runs the change again by itself when it starts.

The cart's database change (`SeveralPlansPerOrder`) can stay: 0.6.0 works with it. Until 0.7 is back, though, 0.6.0 can't claim or refund an order that holds several plans.

## QA
On UAT: the free PDF behind an email (ST-13 Verified when 1 and 2), a bought power tool wall's PDF with its order number (ST-08, ST-12), a browser that hasn't bought it getting no PDF, every PDF email in Mailpit, and the default PDF of each released plan opened and compared with its build page.

## UAT builds
| Build | Commit | Deployed | Tested by | Result | Notes |
|---|---|---|---|---|---|

## Defects found
| Defect | Severity | Found in build | Status |
|---|---|---|---|
| [DF-010](../defects/DF-010_Two-builds-of-one-plan.md) | Major | 0.6.0 on UAT | Fixed (#544) |
| [DF-011](../defects/DF-011_Display-name-email-skips-mail-limit.md) | Minor | 0.6.0 release review | Fixed (#545) |
| [DF-012](../defects/DF-012_Second-email-locks-bought-plan.md) | Major | 0.6.0 release review | Fixed (#553) |

## Sign-off
Robert, 2026-12-27: "once 607 passes. Move 0.7 to prod with the paid plans still feature flagged off." That is build `0.7.0-rc.52` (607 merged). Shipped as `0.7.0-rc.53`, which adds only a fix to one browser test. Robert backed up the live database before the merge. Paid plans stay hidden in production.

## Release notes
- **Get your plan as a PDF.** Your size, with the cut list, shopping list and pictured steps. Download it or have it emailed.
- **A new look.** Home, Plans, About, Support, Legal and the header and footer are redrawn.
- **A new plan page and build page for the tote wall.** Each step shows just what you're doing, with the parts and direction marked. Builds you already saved keep their old pages.
- **Models sit still.** The 3D model no longer spins, and it changes size at once.
- **Better emails.** The emails we send have a new design.
- **Get your plans back.** One build per plan in My plans, and a second email on a device no longer locks anything.

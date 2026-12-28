# EP-Site-Shell

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Approved by Robert 2026-12-12; cards filed in Backlog (move to Ready to build) |
| Release | [0.4.0](../releases/REL-0.4.0.md) |
| Branch | none: stories branch from and PR into `release/0.4.0` (RP-D22) |
| Agents | Front end (ST-02 to ST-09), Back end (ST-01, ST-10) |
| Key | `SS` |
| Design | [decisions.md](decisions.md); the C1X site design artifact (https://claude.ai/artifact/X4R6zGv2VLnn5R5VvpAGrG, finalised 2026-12-11), boards **Header · used on every page**, **Footer · used on every page**, **Legal**, **404** (desktop and phone); brand tokens `web/src/styles/c1x-tokens.css` |
| Builds on | EP-Release-Pipeline ST-04 (UAT banner and the production version in the footer), EP-Model-Viewer (the pages the shell wraps) |

## Why
Every page of the 0.4.0 site sits inside the same frame: a header with the Plans menu, a footer, shared brand building blocks, and the pages around the edges (Legal, Support, 404). The finished design changes that frame (new links, a "Plan your build" button, a Plans menu, a four-column footer) and the live address moves to **www.cutonce.build**. The other 0.4.0 epics (Home and About, the Plan page, Drawings part 1) all render inside this frame, so it is written and built first.

## Goals
- One header and one footer, as designed, on every page, at 375 × 812 (touch) and 1280 × 800.
- A Plans menu in the header (and the same plans in the footer) that lists whatever plans the engine lists, so a new plan appears without front-end changes.
- Shared building blocks (buttons, status chips, text-page frame) that the other 0.4.0 epics reuse instead of each making their own.
- Legal, Support and 404 pages, so no link in the footer goes nowhere and a mistyped address lands somewhere useful.
- The live site answers at **www.cutonce.build**; UAT stays at `c1x-uat.duffhome.net`.
- "Show us your build" is out of the header, footer and routes until 1.1.
- CI loses a duplicated check and its browser-test time limit comes down (a small chore, ST-10).

## Non-goals
- Home page, About page and the Plans index page (the Home and About epic). The shell only links to `/`, `/plans` and `/about`.
- The Plan page, share link, Checks and the Plan → Build step indicator (the Plan page epic).
- Drawings (Drawings part 1 epic).
- Real HTTP 404 status codes, page titles and descriptions for search, sitemap and canonical tags (0.12 hardening). The 404 page in this epic is the visible page only.
- Analytics, cookie banners, and the final legal text review (0.12). This epic ships the Legal copy as designed with Robert's fixes (SS-D8).
- Accounts, "Show us your build" (1.1), the coffee tip link's real URL (0.13).
- Choosing an email-sending service (deferred; `donotreply@` is not needed yet).

## Anti-goals
- Any plan name, id or count written in the header, footer or menus. They come from `GET /api/v1/plans`.
- A colour, radius or font written as a literal where a brand token exists.
- Hover-only controls or information (phones first, requirements README).

## Already decided
- The artifact is the design source of truth and is newer than `docs/design/` and the handoff zip (Robert, 2026-12-11); where they differ, the artifact wins (SS-D1).
- Production is `www.cutonce.build`; UAT stays `c1x-uat.duffhome.net` (Robert, 2026-12-12; SS-D2).
- "Show us your build" was hidden until 1.1; it now ships in 0.7.0 (Robert, 2026-12-23; SS-D21).
- Contact addresses `support@`, `robert@` and `info@cutonce.build` forward to Robert's Gmail through Cloudflare Email Routing (set up).

## Stories

| ID | Title | Agent | Size | Depends on |
|---|---|---|---|---|
| [ST-01](ST-01_Live-address-moves-to-www-cutonce-build.md) | The live site moves to www.cutonce.build | Back end | S | none |
| [ST-02](ST-02_Shared-page-look.md) | Shared page look: tokens and building blocks | Front end | M | none |
| [ST-03](ST-03_Site-header.md) | Site header | Front end | M | ST-02 |
| [ST-04](ST-04_Plans-menu.md) | Plans menu | Front end | M | ST-03 (and ST-02 through it) |
| [ST-05](ST-05_Site-footer.md) | Site footer | Front end | M | ST-03 (the shared plan list), ST-02 |
| [ST-06](ST-06_Legal-page.md) | Legal page | Front end | S | ST-02 |
| [ST-07](ST-07_Support-page.md) | Support page | Front end | S | ST-02 |
| [ST-08](ST-08_Page-not-found.md) | Page not found | Front end | S | ST-02 |
| [ST-09](ST-09_Show-us-your-build-hidden-until-1-1.md) | "Show us your build" hidden until 1.1 | Front end | S | ST-08 |
| [ST-10](ST-10_CI-chore-duplicate-Docker-check-and-time-limit.md) | CI chore: duplicate Docker check and browser-test time limit | Back end | XS | none |
| [CR-11](CR-11_Plans-menu-is-a-plain-link.md) | "Plans" in the header is a plain link (→ ST-04) | Front end | S | ST-04 |
| [CR-12](CR-12_Privacy-names-the-traffic-stats.md) | The Privacy section names the traffic stats (→ ST-06). Draft, filed on Robert's yes; blocks shipping 0.4.0 | Front end | XS | none |
| [CR-13](CR-13_Groundwork-for-the-new-pages.md) | Groundwork for the new pages: design system tokens, garage mode theme, UAT-only drafts (→ ST-02) | Front end | S | ST-02 |
| [CR-14](CR-14_Legal-Privacy-Resend-and-Corrections-pages.md) | Legal and Privacy pages to the revised design; Resend and Corrections pages as drafts (→ ST-05, ST-06, CR-12) | Front end | M | CR-12, CR-13 |
| [CR-15](CR-15_AI-help-in-the-footer-and-Legal-page.md) | The footer and Legal page say the site is made with AI help (→ ST-05, CR-14). 0.6.0 | Front end | XS | none |
| [ST-16](ST-16_Take-in-a-build.md) | Take in a finished build from someone who has the plan, and email it to support. 0.7.0 | Back end | M | EP-Paid-Plans CR-14 |
| [ST-18](ST-18_Email-the-50-percent-off-code.md) | Email the builder a one-use 50% off code at once. 0.7.0 | Back end | M | ST-16 |
| [ST-17](ST-17_Show-us-your-build-page.md) | The "Show us your build" page (replaces ST-09). 0.7.0 | Front end | M | ST-18 |
| [ST-19](ST-19_Point-to-Show-us-your-build.md) | The offer on the finish line, My plans, Home, About and the footer. 0.7.0 | Front end | S | ST-17 |
| [CR-21](CR-21_Cart.md) | A cart in the header for buying several plans at once; Add to cart on paid plan pages (→ ST-03, ST-17). 0.7.0 | Front end | M | EP-Paid-Plans CR-17 |

No golden cases: the epic has no computed values.

## Work for other epics and for Robert (not stories here)
- **Shared pieces others consume.** ST-03 owns the one plans service (`web/src/app/core/plans.service.ts`); the Home and Plan page epics extend it. ST-08 owns the reusable 404 component; the Plan page renders it for unknown plan ids (its `/:planId` route would otherwise swallow every unknown one-segment address).
- **Plans the menu lists.** The menu and footer show every plan `GET /api/v1/plans` returns, with its status (`live` or `coming`). Today the catalogue lists only the tote wall; the home page uses two hard-coded stand-ins for coming plans (MV-D6). Registering the two coming plans from the design ("Power tool & battery rack", "File cabinet workbench") as `coming` plans in the engine is a back-end change that the Home and About epic needs too (plan cards from PlanStatus). It is **not** written here (Q6). Until it ships the menu shows the tote wall and "All plans →".
- **Pages the shell links to but does not build:** `/` (Home), `/plans`, `/about`, and the plan page's address (`/tote-wall` today). The shell's tests check where a link goes, not what the destination shows.
- **After approval, requirements Claude** updates the live-address mentions inside `docs/requirements/`, `CLAUDE.md` and ADR 0012's required-checks list through one requirements PR (the build agent may not edit those files), and updates REL-0.4.0 and BUILD-ORDER once all 0.4.0 epics are approved.
- **Robert and the homelab agent** do the Cloudflare and tunnel steps in ST-01's handoff, and Robert removes `Docker image builds` from `main`'s required checks (ST-10).

## Open questions (Q1, Q4, Q5, Q6 and part of Q2 were answered on 2026-12-12 under Robert's delegation: see decisions.md SS-D9, SS-D11 to SS-D14. Q2 host wording and Q3 email roles were then answered by Robert: SS-D15. Nothing is open.)
1. **Old address.** After the switch, should `c1x.duffhome.net` redirect to `www.cutonce.build` (same path and query kept), and should the bare `cutonce.build` redirect to `www`? Recommended: yes to both (SS-D9). Alternative: retire the old address. Old shared links keep working only with the redirect.
2. **Privacy page blanks.** The design's Privacy text has two bracketed blanks (who hosts the site and how long logs are kept; analytics) and a "Your saved designs stay in your browser" paragraph. Saved designs arrive in 0.5 and may be stored on the server (build records with short ids), so that paragraph may become untrue. Recommended: drop the saved-designs paragraph for 0.4.0 and say plainly that the settings in a share link are only the plan's numbers; tell me the host and log-retention facts to fill in; "no analytics" until 0.12. Also: which date should "Effective …" show (recommended: the day 0.4.0 goes live)?
3. **Support page.** The design has no Support page (About has a "Questions or a plan idea?" box with `support@`). ST-07 specifies a text page in the Legal page's style. What are `robert@` and `info@` for? Recommended: `support@` for questions and bug reports, `robert@` for anything personal (feedback, ideas, press), `info@` for general and business enquiries; footer shows only `support@`.
4. **The old "Show us your build" page** (`/share`). Recommended (ST-09): delete the page and its tests now, so `/share` shows the 404 until 1.1 rebuilds it from the new design. Alternative: keep it reachable by address but unlinked.
5. **CI chore.** I read "the duplicate Docker check" as the `Docker image builds` job, which builds the same Dockerfile that `UAT stack starts` already builds (with build arguments) and then runs. Is that the one? And is **10 minutes** right for the browser-test limit (recent runs take 4 to 7 minutes; the limit is 15)? Removing the job means removing it from `main`'s required checks first, or the release PR will wait for a check that never runs.
6. **Coming plans in the menu.** Is it right that the Home and About epic's back-end story registers the two coming plans, and the shell just shows them? The alternative is a small back-end story here.

Also noted for you: the footer in the design has no contact details; Robert asked for them there, so ST-05 adds a "Help" column (Support link and `support@`). That is a deliberate change from the artifact.

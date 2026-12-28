# Product rules

Robert's standing product decisions, in one place, for every agent writing or building C1X stories. Each rule names where it came from. A story that would break one stops and asks; it never works around one.

Release plan to 1.0, item 9. Kept short on purpose: the reasons live in the decision logs named here. When Robert changes a rule, change it here in the same PR as the story it affects.

## The site
1. **Every plan shown is live.** No "coming soon", "coming later", "when it's ready" or "in the next release", on any page, card, button or note. A feature that isn't built isn't shown. (Robert, 2026-12-14; PP-D14, EP-Plan-Page CR-09)
2. **No ads**, ever. (Robert, 2026-12-13)
3. **No founder or family story** in any copy, marketing or plan. (Robert, 2026-12-13)
4. **Robert's own words win** unless a change is plainly better. (Robert, 2026-12-14 review)
5. **No separate calculator pages.** (Robert, 2026-12-14)
6. **No Checks section** on any page. The engine still returns checks as data; the size panel shows its warnings (EP-Plan-Page CR-11), and a test belongs inside the step that needs it. (Robert, 2026-12-14; writing guide §2)
7. **The site reads as a multi-plan app**, not a tote wall funnel. (Robert, 2026-12-14)
8. **No plan words in `web/`.** Every label, number and message a plan needs comes from the API (foundational decision 1); each front-end story adds its files to the plan-words scan. Prototype code from the design canvas is never copied into `web/`.

## Plans and pages
9. **Where things live.** The plan page has the header, common sizes, the size settings, one dimensions drawing, the shopping list, tools, finishing and questions. The build guide has the cut list, cutting diagrams and the steps; the step player plays them. Build steps don't belong on the plan page. (Robert, 2026-12-14 and 2026-12-15; writing guide §2)
10. **Part letters, never codes.** Builders see letters (A, B, C, no I or O); a part keeps its letter at every size. Part numbers (U-01) stay inside the engine and tests. (Robert, 2026-12-14; EP-Plan-Engine CR-22)
11. **Every number comes from the engine.** No hand-typed sizes, counts or prices of ours in a page. (Foundational decisions 1 and 5)
12. **Lengths:** inches with fractions for anything you cut, feet and inches for overall sizes and lengths you buy. (PE-D23)

## Buying materials
13. **Stores: Home Depot and Lowe's**, one at a time, with a toggle the device remembers. **No Amazon for lumber.** (Robert, 2026-12-14; writing guide §2)
14. **Prices are guesses the builder can change.** C1X shows its own price guesses, in cents, kept in the reference data with the date they were checked, and every price field is editable. No live store prices. (Robert, 2026-12-14 and 2026-12-15; EP-Plan-Engine CR-25, EP-Plan-Page CR-12)
15. **One disclosure line** wherever store links carry an affiliate tag (none until Robert has the store accounts), at the top of the list, in the Legal page's words: "C1X is paid a commission by Home Depot and Lowe's when you buy through store links on this site. It doesn't change your price or what we recommend." No disclosure on hover, no logos. (Robert, 2026-12-14: one line, legally required)

## Paid plans
16. **Launch list: 14 plans, all at 1.0.** Tote wall (free, always); power tool shelf ($10); file cabinet workbench ($15); fold-down bench; table saw outfeed; router table cabinet; shop vac cart; entryway locker wall; cold frame; covered garden bed; compost bin; firewood rack; arch trellis; birdhouse. Price bands: small $5, standard $10, large $15, plus 3-plan bundles. (Robert, 2026-12-13 to 2026-12-15)
17. **New project discount** (called the first-build price before 0.7.0). A plan Robert hasn't built himself sells at half price, with cents (for example $7.50). It goes to full price after Robert's own build or 5 customer builds, whichever comes first. This applies to wall-hung plans too. Prices are stored with cents. (Robert, 2026-12-15; renamed 2026-12-23)
18. **Stripe Managed Payments** sells every plan as seller of record and handles sales tax, wherever Stripe sells. (Robert, 2026-12-12 and 2026-12-23)
19. **Product page, then build page.** Before buying, a paid plan's page lets a visitor size the model with the plan's own size controls, common sizes first, what's in the plan, the buy card, tools, finishing and questions, and nothing reads as locked. After buying, it opens the same plan page the free plan has, with the build guide. (Robert, 2026-12-14, 2026-12-15 and 2026-12-16; EP-Plan-Page CR-14, CR-15)
20. **The lock is on the server.** An unpaid visitor's browser never receives, at any size, a paid plan's cut sizes, dimension labels, full shopping list, step text past the sample, story stick or PDF. A screenshot of a preview gives away no buildable number except the overall size. Unreleased plans never leave the server. (Writing guide §2; EP-Plan-Engine CR-20; EP-Paid-Plans ST-01, release 0.6)
21. **Wall-hung plans make no load promise.** No weight figure, rating or "holds up to" anywhere: plan page, build guide, print, PDF or marketing. Every wall-hung plan shows the same one generic notice instead (its sentence is in EP-Plan-Engine CR-32; EP-Builds-and-Guide ST-10 shows it), and keeps an anchoring step that can't be skipped. (Robert, 2026-12-15: "no promises whatsoever on the load rating. Generic and blanket CYA statement"; anchoring step: Robert, 2026-12-15)

## Other
22. **The PDF is built on the server.** (Robert, 2026-12-14)
23. **Email list is opt-in only**, with one-click unsubscribe. (Robert, 2026-12-14)
24. **Traffic stats: Umami** on every page (agent rule 11). (Robert)
25. **A code for 50% off the next purchase, for a finished build.** Photos and an honest review through "Show us your build", of a plan the sender bought or saved, earn a code that works once, on a whole order however many plans, emailed at once. One per person per plan. The reward never depends on the review being good. (Robert, 2026-12-23 and 2026-12-27; EP-Site-Shell SS-D22 to SS-D24, EP-Paid-Plans PA-D34)

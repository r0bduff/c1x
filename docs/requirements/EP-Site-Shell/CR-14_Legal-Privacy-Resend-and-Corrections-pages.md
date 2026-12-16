# CR-14: Legal, Privacy, Resend and Corrections pages

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Change request (→ ST-05, ST-06, CR-12) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | M |
| Depends on | CR-13 (draft sections and draft pages: this card uses them); CR-12 (it moves CR-12's privacy text, so CR-12 must be merged first) |
| Design refs | `docs/design/revised/Legal.dc.html`, `Privacy.dc.html`, `Resend.dc.html`, `Corrections.dc.html` and their phone boards; design system §§ on prose pages, jump pills, forms; SS-D7, SS-D15, SS-D17, SS-D18 |

## Intent
To lay out the site's fine print the way the revised design does, with Privacy on its own page and the pages a buyer will need (resend my unlock link, plan corrections) in place, so the user can find the rules and, later, get back into a plan they bought, because the revised design splits Privacy out of Legal and Robert wants the whole wireframed site built in 0.5.0, wired up later.

## What changes
- **ST-06** built one Legal page with Safety, Terms and Privacy sections. Legal now follows the revised board (Safety, Terms, Paid plans, Store links, Email, a line pointing to Privacy, Contact), and Privacy moves to its own page at `/privacy`.
- **CR-12** wrote the privacy text that names the traffic stats. That text moves to the Privacy page unchanged; nothing it says is reworded here.
- **ST-05** built the footer. Its Legal column gains Privacy (live), and "Resend my unlock link" and "Corrections" (drafts, SS-D18).
- **New:** `/resend` and `/corrections` as draft pages.

## Definition of done
This change is complete when Legal and Privacy are two pages laid out as the revised boards, every sentence shown in production is true of the live site, and the Resend and Corrections pages and the paid-plan, store-link and email sections show in UAT only.

## Verified when
1. On UAT, at phone and desktop size, Legal, Privacy, Resend and Corrections all open from the footer and match their boards' layout.
2. On production, Legal and Privacy open, Privacy says what CR-12's section said, and the footer shows no Resend or Corrections link.
3. On production, `/resend` and `/corrections` show the 404 page.

## Requirements
1. **Legal page** (`/legal`): the board's layout, jump pills and section order. Safety and Terms keep the built page's wording. Paid plans, Store links and Email are draft sections whose sample is the board's text; they become live with the cards that make them true (paid plans: the 0.7.0 money cards; store links: when EP-Plan-Page CR-12's store links carry Robert's affiliate tag; email: when the email sender is chosen). A line under the title points to the Privacy page.
2. **Privacy page** (`/privacy`): the board's layout and section order (Collects, Doesn't collect, Cookies, Services, How long, Your data, Children, Changes, Contact). In production it says only what is true today: CR-12's wording on the traffic stats, the hosting and log wording of SS-D15, and contact addresses from SS-D7. The board's sentences about email addresses and saved builds are draft paragraphs, shown in UAT only, until those features exist. "Last updated" is the date this page goes live, not the board's.
3. **Old links.** `/legal#privacy-h` (the built Privacy section's anchor) opens `/privacy`, so links already shared keep working.
4. **Resend page** (`/resend`): a draft page with the board's layout: the email field, the "Send it again" button and the confirmation message. Pressing the button shows the board's confirmation without sending anything; the 0.7.0 resend card (release plan item 46) wires it and removes the draft flag.
5. **Corrections page** (`/corrections`): a draft page with the board's layout, listing corrections by plan, newest first. It reads a corrections list shaped as the 0.7.0 money epic will define it; until then its sample is the board's entries.
6. **Footer.** The Legal column gains "Privacy" (live), and "Resend my unlock link" and "Corrections" (shown only where the draft pages match, SS-D18).
7. **Addresses.** `privacy`, `resend` and `corrections` are page words like `legal`: their routes sit above the plan route, and no plan may use them as its id. None of today's plan ids does; a plan id is chosen in its plan epic, which checks this list of page words (`legal`, `about`, `plans`, `support`, `privacy`, `resend`, `corrections`).
8. **Phones first.** Every page is checked at 375 × 812 with touch and at 1280 × 800; jump pills keep SS-D17's 44 px touch area; the email field and button are full width on phones.
9. Not in this change: sending a resend email, the corrections data, and the final legal wording for paid plans and store links (release plan item 73, end of 0.9.0).

## Assumptions
- CR-12 and CR-13 are merged.
- The page titles follow the site's pattern ("Privacy · Cut Once").

## Acceptance criteria
1. **CR-14.AC1** Given production, when a visitor opens `/privacy`, then the page shows the board's sections and CR-12's traffic-stats wording, and no sentence about email addresses or saved builds.
2. **CR-14.AC2** Given UAT, when `/privacy` opens, then the email and saved-build paragraphs show with a "Sample" tag.
3. **CR-14.AC3** Given production, when a visitor opens `/legal`, then Safety, Terms, the Privacy pointer and Contact show, and Paid plans, Store links and Email don't.
4. **CR-14.AC4** Given any environment, when a visitor opens `/legal#privacy-h`, then `/privacy` opens.
5. **CR-14.AC5** Given production, when a visitor opens `/resend` or `/corrections`, then the 404 page shows, and the footer has no link to either.
6. **CR-14.AC6** Given UAT, when Robert enters an email on `/resend` and presses "Send it again", then the board's confirmation shows and no request leaves the page.
7. **CR-14.AC7** Given UAT, when `/corrections` opens, then the sample entries show under their plans, newest first, with a "Sample" tag.
8. **CR-14.AC8** Given each page at 375 × 812, then nothing overflows sideways and every link and button has at least a 44 px touch area.

## Questions
(none)

## Implementation notes
**Built.** Legal (`/legal`), Privacy (`/privacy`), Resend (`/resend`) and Corrections (`/corrections`) in `web/src/app/pages/`, laid out as the revised boards. The three new routes sit above the plan route; Resend and Corrections use `draftRoute` (404 in production). Paid plans, Store links and Email on Legal, and the email, saved-build, store-link, payment and retention paragraphs on Privacy, are `app-draft-section`s (UAT only, "Sample" tag); their pills on Legal also show in UAT only. Legal and Privacy share `pages/fine-print/fine-print.ts` (the Contact section, the three addresses, the one `LAST_UPDATED` date); Support reads the same address list. The footer's Legal column links Privacy to `/privacy` and adds Resend and Corrections in UAT only. `/legal#privacy` and `/legal#privacy-h` redirect to `/privacy` (`old-privacy-link.ts`, a route guard).

**Decisions the story left open.**
- Production Privacy keeps the built page's true sentences (no accounts, share links, hosting and logs, Google Fonts, Do Not Track, other sites, children) spread over the board's nine sections. CR-12's Analytics and cookies paragraph moved word for word, under Services > Analytics; the Cookies section says "C1X uses no advertising cookies" and points to it. The board's Cloudflare-cookie sentence is left out: nothing in the requirements says it is true.
- Legal has no Privacy section or pill: the line under the title is the pointer (Requirement 1, AC3).
- Contact descriptions use Support's wording (SS-D7, SS-D15), not the board's, whose lines mention saved builds and purchases.
- The Resend button reads "Send it again" as Requirement 4 and AC6 say; the board's button says "Resend my unlock link".
- "Effective <date>" became "Last updated: <date>" as on the board. **`LAST_UPDATED` is December 15, 2026 and must be set to the day 0.5.0 goes live** (Requirement 2).
- The Corrections sample is the board's three plans, each with no entries; the shape (`PlanCorrections`, `Correction`) is hand-made in `drafts/samples/corrections.ts` for the 0.7.0 money epic to replace. A plan's name links to its page only when the sample gives a path.
- A link inside a sentence gets an invisible 44 px touch area (`.text-page p a::after`).
- Requirement 7's page-word list is written beside the `:planId` route in `app.routes.ts`; there is no back-end check to change.

**Changed existing tests.** `e2e/legal.spec.ts` (ST06): sections and pills follow the new page, the date line is "Last updated", the pill test uses Contact, and the Privacy wording checks (including CR-12's) moved to `e2e/fine-print.spec.ts`. `site-footer.spec.ts` (unit): Privacy goes to `/privacy`.

**Not done.** Sending the resend email, the corrections data, final wording for paid plans and store links (Requirement 9).

**Tests.**
- CR14.AC1: e2e "CR14_AC1" (production sections, CR-12 wording, nothing about email or saved builds).
- CR14.AC2: e2e "CR14_AC2" (UAT paragraphs with the Sample tag; screenshot `<size>-privacy.png`).
- CR14.AC3: e2e "CR14_AC3".
- CR14.AC4: e2e "CR14_AC4" (both anchors, both environments) and unit "CR14_AC4" in `fine-print.spec.ts`.
- CR14.AC5: e2e "CR14_AC5" (production 404s and footer; UAT footer links) and unit "CR14_AC5" in `site-footer.spec.ts`.
- CR14.AC6: e2e "CR14_AC6" (confirmation, no request, bad address not sent; screenshots `<size>-resend.png`, `-resend-sent.png`) and unit "CR14_AC6".
- CR14.AC7: e2e "CR14_AC7" (screenshot `<size>-corrections.png`) and unit "CR14_AC7" (newest first).
- CR14.AC8: e2e "CR14_AC8" on all four pages at 360 px wide (no sideways scroll; every link and button 44 px) at phone and desktop, plus the full-width field and button on a phone.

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
(filled in by the build agent)

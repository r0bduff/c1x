# ST-05: Resend, email the PDF, corrections, legal and footer go live

| Field | Value |
|---|---|
| Epic | EP-Paid-Plans |
| Type | Story (→ EP-Site-Shell CR-14, ST-05; EP-Plan-Page CR-13, CR-14) |
| Agent | Front end |
| Size | S |
| Release | 0.7.0 |
| Depends on | ST-03, ST-04; EP-Plan-Engine CR-33 (corrections) |
| Design refs | `Resend.dc.html`, `Corrections.dc.html`, `Legal.dc.html` and their Phone boards; PA-D10; SS-D18; BUILD-ORDER money notes (the footer's "Free.") |

## Intent
To turn on the last money drafts from 0.5.0, the resend page, "Or email it to me", the corrections page and links, and the Legal page's paid-plans section, and to stop the footer calling the site free once paid plans are on sale, so every page tells the truth the day plans can be bought.

## What changes
- **EP-Site-Shell CR-14**'s Resend and Corrections pages were drafts; they now call the server and lose their draft flags. The Legal page's "Paid plans" section and the footer's "Resend my unlock link" and "Corrections" links follow PA-D10.
- **EP-Plan-Page CR-13**'s "Or email it to me" and **CR-14**'s corrections link are wired.
- **EP-Site-Shell ST-05**'s footer tagline drops "Free." when any paid plan is released (PA-D10).

## Already built, kept as is
The page layouts and wording from 0.5.0. Only data, actions and draft flags change.

## Definition of done
This change is complete when the resend page sends its request and shows the board's confirmation, "Email it" sends the PDF, the corrections page lists the server's corrections, and the Legal paid-plans section, footer links and the tagline change appear wherever a paid plan is released, on UAT now and in production from 1.0.

## Verified when
1. On UAT, entering a buyer's email on `/resend` shows the confirmation and an email arrives.
2. On production, the footer still reads "Free." and no paid-plans section shows until 1.0.

## Requirements
1. **Resend page.** "Send it again" posts to ST-04's resend; it always shows the board's confirmation (the server answers the same either way); a network error shows "That didn't send. Try again." The draft flag is removed.
2. **Email the PDF.** "Email it" on the plan page posts the page's build and the address to ST-04's PDF email (with the token for an owned paid plan), then shows "Sent. Check your inbox in a minute." It isn't drawn for a locked paid plan.
3. **Corrections.** `/corrections` reads `GET /api/v1/corrections` and lists them by plan, newest first, with the board's layout; with none, it says "No corrections yet." The plan page's corrections link (CR-14 Req 8) links to `/corrections#{plan id}`. Both lose their draft flags.
4. **Paid plans released.** One rule from the plans list: any plan with `priceCents` served where the page runs (PA-D10). When true: the Legal page's "Paid plans" section shows with the board's text, the footer shows "Resend my unlock link" and "Corrections", and the tagline reads "Woodworking plans, sized to you. No account." When false, all stay as they are today.
5. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800; fields and buttons full width on phones.
6. Not in this change: the final legal wording for paid plans (release plan item 73), accounts.

## Assumptions
- The board's Paid plans text on the Legal page stands until item 73 rewrites it.

## Acceptance criteria
1. **ST-05.AC1** Given `/resend`, when an address is sent, then the resend endpoint is called once and the confirmation shows.
2. **ST-05.AC2** Given the tote wall plan page, when "Email it" is pressed with an address, then the PDF email endpoint is called with the page's build.
3. **ST-05.AC3** Given corrections from the server, then `/corrections` lists them by plan, newest first, with no Sample tag.
4. **ST-05.AC4** Given a plans list with a paid plan, then the footer tagline has no "Free." and the Legal paid-plans section shows; given only free plans, both are as before.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

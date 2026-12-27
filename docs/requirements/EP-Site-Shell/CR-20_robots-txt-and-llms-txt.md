# CR-20: robots.txt and llms.txt

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Change request (adds two files beside ST-01's site) |
| Agent | Front end |
| Size | XS |
| Release | 0.7.0 |
| Status | Built first, written after (#568); tracked on the board |
| Depends on | none |
| Design refs | none |

## Intent
To tell crawlers which pages to leave alone and give AI tools a short summary of the site, so private and one-time pages stay out of search and the free plan is easy to find.

## Definition of done
This change is complete when `/robots.txt` and `/llms.txt` are served from the site root.

## Verified when
1. `https://c1x-uat.duffhome.net/robots.txt` keeps crawlers out of `/api/`, `/unlock`, `/resend` and `/<plan>/build/save`, and allows the plans, health and tools reads.
2. `/llms.txt` names the free tote wall and the public pages, and no paid plan.

## Requirements
1. **`web/public/robots.txt`**: disallow `/api/`, `/unlock`, `/resend`, `/*/build/save`; allow `/api/v1/plans`, `/api/v1/health` and `/api/v1/tools`, because a crawler that renders the pages needs them.
2. **`web/public/llms.txt`**: the site's one-line summary, the free tote wall with its plan and build pages, and the public pages (Plans, About, Support, Legal).
3. Paid plans are not named while they are hidden in production (EP-Plan-Engine CR-45).
4. Not in this change: a sitemap, page titles and descriptions for search.

## Assumptions
- Files in `web/public` are served from the site root.

## Acceptance criteria
1. **CR-20.AC1** Given `/robots.txt`, then it reads as Req 1.
2. **CR-20.AC2** Given `/llms.txt`, then it names only the free plan and the public pages.

## Questions
(none)

## Implementation notes
Built in #568, before this change was written. Static files only; checked by opening them. When a paid plan is switched on in production, `llms.txt` doesn't list it until someone adds it.

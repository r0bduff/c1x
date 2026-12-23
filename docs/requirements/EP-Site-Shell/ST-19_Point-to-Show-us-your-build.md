# ST-19: Tell builders about "Show us your build" around the site

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Front end |
| Size | S |
| Release | 0.7.0 |
| Depends on | ST-17 (the page) |
| Design refs | SS-D24; the design system (`docs/design/system/`) |

## Intent
To tell people, where they would act on it, that showing us a finished build gets them a code for 50% off their next purchase.

## What changes
- **EP-Builds-and-Guide ST-02, the finish line:** "Built it? Send a photo" opened an email. It now opens the page.
- **EP-Home-and-About ST-06 Req 3 and HA-D6:** Home may now carry this one link. The "Built with C1X" strip stays out.
- **EP-Home-and-About CR-10:** "share your build form on the website" in the About story becomes a link.
- **Footer (ST-05):** "Show us your build" joins the Site column, after About.

## Already built, kept as is
The header (no new link), My plans, and every other word on these pages.

## Definition of done
This change is complete when the offer shows in all five places in the same words, and in none of them while there is no paid plan to spend a code on.

## Verified when
1. On UAT, each of the five links opens the page at both sizes. From the end of a tote wall build, the plan and size are filled in.
2. Home still reads cleanly at both sizes.

## Requirements
1. **The words**, the same everywhere they appear: "Show us your build and we'll give you a code for 50% off your next purchase!"
2. **Build guide, finish line:** "Built it?" then Req 1's words as the link, carrying the plan and the build page's address.
3. **My plans** (on the Plans page): Req 1's words as one line under the cards, with the link.
4. **Home:** Req 1's words in one slim band after the plan cards, with a button "Show us your build".
5. **About and footer:** the link only, without the offer.
6. **No paid plan listed:** none of the five shows. The finish line keeps "Built it? Send a photo", and the About text stays plain.
7. At 375 × 812 with touch and 1280 × 800, with no sideways scroll.
8. Not in this change: the offer in emails, in the PDF, or in the header.

## Assumptions
(none)

## Acceptance criteria
1. **ST-19.AC1** Given a paid plan is listed, then all five links go to `/share`, and Req 1's words are the same in the three places that show the offer.
2. **ST-19.AC2** Given the finish line of a build, then its link carries that plan and that build's address.
3. **ST-19.AC3** Given only the tote wall is listed, then no page links to `/share`, and the finish line has its email link.
4. **ST-19.AC4** Given no plans on the device, then My plans, and its line, don't show.
5. **ST-19.AC5** Given the header, then it has no such link. Older tests that say Home and the footer have none are changed.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

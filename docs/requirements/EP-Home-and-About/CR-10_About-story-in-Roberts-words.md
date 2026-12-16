# CR-10: About story in Robert's words (→ ST-02)

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Change request (→ ST-02) |
| Agent | Front end |
| Size | XS |
| Release | 0.5.0 |
| Depends on | ST-02 (built) |
| Design refs | Revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`), boards `About`, `AboutPhone` (HA-D15); copy written by Robert, 2026-12-15; SS-D7 (robert@ is for feedback and plan ideas) |

## Intent
To tell visitors in Robert's own words why C1X exists, that AI helped design and build it, where the plan money goes, and how to send feedback, so the About page reads as a person behind the site, because Robert wrote this story himself for the page.

## What changes
- **ST-02 requirement 2:** the story block's one paragraph and the sign-off "— Robert" are replaced by the text below, exactly as written (line breaks between paragraphs; "Thanks," and "Robert" on two lines). The first paragraph keeps the lead size (22/32 on desktop); the other three use the body size (18/28).
- `robert@cutonce.build` in the fourth paragraph is a `mailto:` link in mono, like the support address.
- "share your build form on the website" is plain text with no link: the photo send-in lives on each build page's finish line, and "Show us your build" stays hidden until 1.1 (HA-D6).

> C1X started with one wall of tote shelving in my own basement. I wanted plans I could size to my space instead of redrawing someone else's, so I built a prototype of the tool to plan out my own build.
>
> I want to provide a similar experience for others to enjoy, so I started building C1X. If you haven't figured it out yet, I've used AI to help me design and build the website. If you don't agree with the ethical concerns of using AI or its use in creative projects such as this one I completely understand.
>
> My goal with C1X, and the proceeds from the plans I am selling, is to funnel them back into designing and building future projects. This is simply a fun side project of mine that I'm using to learn some new skills in web development and woodworking. Both long time passions of mine.
>
> If you are excited by this project and want to help out I would love to hear from you! Please use a plan and send me feedback about the build process, if the website helped you, improvements you would like to see, and a future project you'd like me to implement. Send me an email at robert@cutonce.build or fill out the share your build form on the website!
>
> Thanks,
> Robert

## Already built, kept as is
The `h1` "About", the 4:3 photo placeholder, the coffee card (with its "The tip jar opens soon." line), the questions card with `support@cutonce.build` (Robert, 2026-12-15: keep it), the layout and the phone order.

## Definition of done
This change is complete when `/about` shows the four paragraphs and the "Thanks, Robert" sign-off word for word at phone and desktop size, with robert@ as a mail link, and nothing else on the page has changed.

## Verified when
1. `/about` shows the four paragraphs and "Thanks," / "Robert", and no longer shows "— Robert" or "so I built the tool to do it."
2. Tapping robert@cutonce.build opens a new email to that address.

## Acceptance criteria
1. **CR-10.AC1** Given `/about`, when it loads, then the story block holds the four paragraphs above in order, word for word, followed by "Thanks," and "Robert", and no text reads "— Robert".
2. **CR-10.AC2** Given the fourth paragraph, then `robert@cutonce.build` is a `mailto:robert@cutonce.build` link, and "share your build form" is not a link.
3. **CR-10.AC3** ST-02.AC1 is updated to look for the new sign-off instead of "— Robert"; ST-02.AC2 to AC6 still pass unchanged (the questions card and coffee card are untouched).
4. **CR-10.AC4** At 375 × 812 and 1280 × 800 the longer story causes no sideways scroll, and on desktop the photo still sits beside the story.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
**Built.** `web/src/app/pages/about/about.html` now holds Robert's four paragraphs word for word (the first is `story lead`, the rest `story`) and the sign-off "Thanks," / "Robert" on two lines. `robert@cutonce.build` is a mono `mailto:` link; "share your build form" is plain text. In `about.css` the lead paragraph is 22/32 from 900 px up (the other three stay 18/28), and the inline address can wrap, so there is no sideways scroll. Nothing else on the page changed.

**Left open by the story, my call.** ST-02 asked for 22/32 on desktop but the page only had 18/28, so I added 22/32 for the first paragraph only.

**Tests.** `about.spec.ts`: `ST02_AC1_…` now checks "Thanks,Robert" and no "— Robert"; new `CR10_AC1_AC2_…` checks four paragraphs, the new first-paragraph wording, one link and its mailto. `e2e/about.spec.ts` `ST02_AC1` checks the sign-off and the mail link at phone and desktop; `ST02_AC6` (order, photo beside story, no sideways scroll, 44 px) covers CR-10.AC4. ST-02 AC2 to AC6 are untouched.

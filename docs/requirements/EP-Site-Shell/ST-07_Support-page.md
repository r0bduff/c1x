# ST-07: Support page

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-02 (the text-page frame) |
| Design refs | [decisions.md](decisions.md) SS-D7; the artifact's About board ("Questions or a plan idea?" box) and Legal board (the style to follow); epic.md Q3 |

## Intent
To give the user one page that says how to reach a person and what to include, so a stuck builder, a bug or a plan idea gets to Robert with enough detail to act on, because C1X has no accounts, chat or forms and email is the only way in.

## Definition of done
This story is complete when `/support` shows the contact addresses as mail links with a short note on what to send, readable on a phone and desktop, and the footer's Support link opens it.

## Verified when
1. `/support` shows the heading "Support" and `support@cutonce.build` as a tappable mail link.
2. It lists what to include in a message (which plan, the page address, what you expected).
3. It looks like the Legal page: same frame, one reading column, readable on a phone.

## Requirements
1. Route `/support`, browser title "Support · C1X". There is **no design for this page in the artifact**; build it in the text-page frame (ST-02) in the Legal board's style: eyebrow "Help", heading "Support", then sections. Robert may supply a board later (then a change request).
2. **Copy** (draft; Robert edits at review):
   - Intro: "C1X is made and run by one person. Write to me and I will read it."
   - **Who to write to** (section "Contact"): `support@cutonce.build`, "Questions, something wrong in a plan, or a bug"; `robert@cutonce.build`, "Feedback, ideas for plans, or anything personal"; `info@cutonce.build`, "General and business questions". (Roles confirmed by Robert, 2026-12-12.) Each address is a `mailto:` link in mono 14 px; each has its one-line purpose beside or under it.
   - **What to include** (section "Helping me help you"): "The page address. It holds your plan's settings, so I can see what you saw."; "Which phone, tablet or computer and browser you used."; "What you expected, and what happened instead."; "A photo, if it is about a build or a cut."
   - **Before you cut**: "Plans are for guidance. Check every measurement against your own lumber and space, and read the safety notes." with "safety notes" linking to `/legal#safety`.
3. No reply-time promise is made on the page.
4. No form, no phone number, no account. The addresses are plain text in the page's source (no obfuscation), since they are Robert's public contact points.
5. Phone (375 × 812): one column, 16 px side padding, each address on its own line as a 44 px-tall tappable row; desktop: a 760 px reading column.
6. Not in this story: a contact form, a bug-report button on plan pages, and an auto-reply from the mailboxes.

## Assumptions
- ST-02 is merged.
- The three addresses forward to Robert (set up in Cloudflare Email Routing).
- Robert confirmed what each address is for (SS-D7).

## Acceptance criteria
1. **ST-07.AC1** Given `/support` at 1280 × 800, when it loads, then it shows the eyebrow "Help", the heading "Support", the three addresses each as a `mailto:` link to that exact address, and a one-line purpose for each.
2. **ST-07.AC2** Given the page, when read, then it lists the four things to include and links "safety notes" to `/legal#safety`.
3. **ST-07.AC3** Given the page's source, when searched, then it contains no form, no input and no tracking script.
4. **ST-07.AC4** Given a phone (375 × 812, touch), when the page loads, then it is one column with no sideways scroll at 360 px, and each address row is at least 44 px tall (browser tests at both sizes; screenshots in the PR).
5. **ST-07.AC5** Given the footer's Support link or its `support@` address on any page, when the link is followed, then `/support` opens; no header link is marked current.

## Questions
(none)

## Implementation notes
**Built:** `/support` (title "Support · C1X") in `web/src/app/pages/support/`, in the ST-02 text-page frame: eyebrow "Help", heading "Support", the intro, then Contact (three `mailto:` addresses in mono 14 px, each with its purpose under it), "Helping me help you" (four items) and "Before you cut" (with "safety notes" linking to `/legal#safety`). Plain text in the page source; no form, input or script. Route added in `app.routes.ts`.

**Decisions the story left open:** each address row is an inline-flex link with a 44 px minimum height, purpose on the line below it (one layout for phone and desktop). Section headings are my wording of the story's section names ("Contact", "Helping me help you", "Before you cut").

**Not done, and why:**
- AC5's footer link: the footer today is the old one and has no Support link (ST-05 builds the new footer with the Help column). This story makes `/support` open and leaves every header link unmarked; the test checks the page and the header, not a footer click. ST-05's tests should follow the link.
- `/legal` does not exist yet (ST-06); the link is correct but lands on the fallback until then.
- No design board exists for this page; screenshots are in the PR.

**Proof by acceptance criterion** (`web/e2e/support.spec.ts`, phone and desktop):
- AC1: `ST07_AC1 shows the eyebrow, heading and each address as a mail link with its purpose`
- AC2: `ST07_AC2 lists the four things to include and links safety notes to /legal#safety`
- AC3: `ST07_AC3 the page has no form, input or script of its own`
- AC4: `ST07_AC4 one column, no sideways scroll, address rows at least 44 px tall` and `ST07_AC4 holds at 360 px wide`; screenshots `web/test-results/shots/phone-support.png` and `desktop-support.png`
- AC5: `ST07_AC5 /support opens and no header link is marked current` (footer click: see above)

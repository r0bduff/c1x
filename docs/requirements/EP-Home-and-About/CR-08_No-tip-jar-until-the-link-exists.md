# CR-08: No tip jar until the link exists (→ ST-02)

| Field | Value |
|---|---|
| Epic | EP-Home-and-About |
| Type | Change request → ST-02 (built), touches EP-Site-Shell/ST-05's footer button |
| Agent | Front end |
| Size | XS |
| Status | Withdrawn (Robert, 2026-12-15: "not hidden. I'll get a link for it eventually") |
| Release | 0.4.0 |
| Design refs | HA-D8 (superseded by this change), PP-D14, HA-D12 |

> **Withdrawn.** Robert chose to keep the tip jar visible as built (EP-Home-and-About ST-02). Kept for the record; not built.

## Intent
To keep the site from promising anything that isn't live, every tip jar stays hidden until the tip link is set, because Robert's rule since 2026-12-14 is that nothing on the site says "coming soon".

## What changes
Today, with no tip link, the About page's coffee card says "The tip jar opens soon.", and Home's coffee card and the footer's "Buy me a coffee" button both link to that card. This change hides all three while `TIP_URL` (in `web/src/app/about/tip-url.ts`) is empty, and shows them, unchanged, once it is set. The link itself comes with the money release (0.7).

## Definition of done
This change is complete when, with no tip link, no page shows a coffee card, a "Buy me a coffee" button or the words "opens soon", and with a tip link every one of them shows as it does today.

## Acceptance criteria
1. **CR-08.AC1** Given no tip link, when Home, About or any page with the footer loads, then no coffee card, no "Buy me a coffee" button and no text "opens soon" is on the page, and nothing links to `/about#coffee`.
2. **CR-08.AC2** Given a tip link, when the same pages load, then Home's coffee card and the footer button link to `/about#coffee`, and About's card shows "Buy me a coffee" opening the tip link in a new tab with `rel="noopener"` (ST-02.AC2).
3. **CR-08.AC3** Both cases are covered by unit tests on the coffee card and the footer; the e2e tests that expect "The tip jar opens soon." are updated.

## Notes
- No layout gap is left where the card was: Home's and About's sections close up.
- HA-D8 becomes "superseded by CR-08".

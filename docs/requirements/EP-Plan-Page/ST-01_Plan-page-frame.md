# ST-01: The plan page frame and Plan → Build steps

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Story (replaces the layout built in EP-Model-Viewer ST-04) |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | EP-Site-Shell/ST-08 (the reusable 404) and EP-Site-Shell/ST-03 (the shared plans list and plan-to-address service). |
| Design refs | Design canvas boards "Plan · tote wall" (desktop, phone); decisions PP-D2, PP-D8, PP-D10–PP-D12; EP-Model-Viewer ST-04 (what it replaces) |

## Intent
To give every plan one page with its final layout (back link, Plan → Build steps, action buttons, model, and places for settings, Checks, drawings and shopping list), so the user can see where they are and what comes next, because every later story fills a place in this frame.

## Definition of done
This story is complete when the plan page for the tote wall opens in the new layout at phone and desktop sizes, shows the default build in the model with its summary, and has the step indicator, the back link and the action row in place, with the parts later stories fill shown as empty places.

## Verified when
1. `/tote-wall` shows "← See all plans", the steps "1 Plan" (current) and "2 Build", the model with "Drag to turn" and the summary pill, as in the design.
2. On a phone the order is model, settings, Checks, drawings place, shopping list; on a desktop the model sits left and the settings column right.
3. Opening an address for a plan that doesn't exist shows the site's not-found page.

## Requirements
1. **One generic page** for any live plan, found by the plan's id in the address (PP-D2). It loads the plan's description and its default configuration through the generated client. Whether an id is a live plan comes from the shell's shared plans service, not a call of this page's own. Because this page answers any one-word address, an address that isn't a live plan (`/no-such-page`, `/share`) renders the shell's reusable 404 component.
2. **Top row:** a "← See all plans" link to the plans index; the Plan → Build step indicator; the action row (Save design and Share link, built in ST-07 and ST-06; empty places until then).
3. **Step indicator:** an ordered list "1 Plan" (current, `aria-current="step"`) and "2 Build". In 0.4.0 Build is plain text with a short "Coming soon" note, not a link (PP-D8). No "Start building" button, and no sticky bottom bar, in 0.4.0.
4. **Model area:** the generic viewer in `drag` mode (16:9 desktop, square phone), "Drag to turn" label, the summary as one pill (the API's single summary values joined with " · "). Keeps the 0.3.0 dimension lines and tap-a-tote. The 3D / Front / Side buttons are removed (PP-D10).
5. **Places for later stories**, in this order on a phone and in the right column (settings, Checks) or below the model (drawings place) on desktop: settings, Checks, drawings place, shopping list. Each empty place is simply absent from the page until its story fills it, except the drawings place, which keeps its space only when the Drawings epic puts a figure in it. This story adds no visible empty boxes.
6. **Failure:** if the plan can't be loaded, the viewer's quiet empty state shows (MV-D5) and nothing else invents data.
7. **Phones:** one column at 375 × 812 and 360 wide, no sideways scroll; a sideways drag turns the model, a vertical swipe scrolls the page (`touch-action: pan-y`); tap targets at least 44 px.
8. Not in this story: the settings, live changes, address, checks, share, shopping list, Save design.

## Assumptions
- EP-Model-Viewer ST-01, ST-02, ST-04, ST-05, ST-06, ST-07, ST-09 and ST-10 are released and working.
- The site shell and plans index epics deliver the header, footer, not-found page and `/plans`. Until they land, the page uses the current header and a plain link target.
- Design tokens are used for every colour and size; no hex values.

## Acceptance criteria
1. **ST-01.AC1** Given the default fixture, when `/tote-wall` opens, then the page shows the back link, "1 Plan" as current, "2 Build" as non-link text with "Coming soon", the model, "Drag to turn" and the summary pill built from the fixture's single summary values, in order.
2. **ST-01.AC2** Given `/no-such-page`, or the id of a plan that isn't live, when the address opens, then the shell's 404 shows and no configure call is made.
3. **ST-01.AC3** Given the default fixture, the page code contains no tote-wall words or keys, and a made-up plan fixture (one input, one single summary value) renders the same frame.
4. **ST-01.AC4** Given the configure call fails, then the empty state shows in the model's place and the summary is absent.
5. **ST-01.AC5** Browser tests at phone (375 × 812, touch) and desktop (1280 × 800): the phone order is model then, once built, settings, Checks, shopping list; desktop has the two-column layout; no sideways scroll at 375 or 360; a sideways drag turns the model and a vertical swipe scrolls; no console errors. PR screenshots at both sizes.
6. **ST-01.AC6** The 3D / Front / Side buttons are gone, and the dimension lines and tap-a-tote still work (the EP-Model-Viewer ST-09 and ST-10 tests still pass).
7. **ST-01.AC7** Manual check in UAT on Robert's phone and a desktop: the page looks like the design boards.

## Questions
(none — build agents add questions here and stop)

## Implementation notes
**Built** (front end, `web/`)
- `web/src/app/pages/plan/` (`plan.ts`, `.html`, `.css`, `.spec.ts`) replaces `pages/tote-wall/`. One page for the route `:planId`, placed after the fixed pages (`/legal`, `/support`) and before the catch-all in `app.routes.ts`. It reads the id from the address and asks the shared plans service (EP-Site-Shell/ST-03) whether it is a live plan. Yes: it loads the plan's description (`get`) and default build (`configure` with no inputs) through the generated client. No: it renders the shell's `NotFound` and makes neither call (AC2).
- The page shows: back link, the Plan → Build steps, the plan's name as the one `h1`, the viewer in `drag` mode, "Drag to turn", and the summary as one pill (each single summary value as `text label`, joined with " · "). Settings, Checks, drawings, shopping list and the action row are not in the page, as the story says; `plan.css` already orders them for a phone (model, settings, Checks, drawings, shopping list: classes `.model`, `.settings`, `.checks`, `.figures`, `.shopping`) and puts the right-hand column at 900 px and up.
- The tab title is set from the plan's name by the page (`Tote Wall · C1X`, or `Page not found · C1X` for an unknown id). The route has no `title`, because the router would overwrite the page's.
- The 3D / Front / Side buttons are gone (PP-D10). The old tote-wall "Take it to the shop" buttons, copy-link box, table outputs and warnings are gone with the page they belonged to; later stories (ST-05, ST-06, ST-07) bring their replacements.

**Decisions the story left open**
- Where the plan's name goes: an `h1` under the top row. The page needs one heading, and the story's list doesn't place it.
- If the description call fails but the build loads, the model and pill still show, the `h1` is absent and the tab title is plain "C1X". If the build fails, the viewer's quiet empty state shows and the pill and "Drag to turn" are absent (AC4); the back link and steps stay.
- Summary pill text is `text label` per value ("91 1/2" Wide · 20 Totes · …"), as the old page showed them.

**Changes to existing tests (needed because the buttons left the page)**
- The browser tests used the Front / Side / 3D buttons to stop the spin and set a view (`dimension-lines`, `model-update`, `parts-viewer`, `tote-pull`, `screenshots`). They now use `showView` in `e2e/helpers.ts`, which sends the canvas a `c1x:set-view` event; `PartsViewer` listens for it next to its existing test-only events (`c1x:set-model`, `c1x:locate`). Nothing in the product sends it. What those tests check is unchanged (AC6).
- `parts-viewer.spec.ts` "vertical swipe scrolls the page": the page is short until later stories add content, so the test adds bottom padding to give the swipe room to scroll. Without it the swipe only had 122 px to scroll and the two screenshots differed by a pixel in the labels' position.
- `not-found.spec.ts`: a one-word address now goes through the plan page, so the test answers the plans list (empty) before checking the 404; the `/plans` test inserts its route above `:planId`.
- `scripts/viewer-generic.test.mjs`: the "tote wall page names none of its summary's fields" check now covers the plan page and also asserts it names no plan id, plan name or plan word (AC3).

**Not done / notes**
- After merging `release/0.4.0` into this branch (EP-Plan-Engine/CR-17 made the plans list's `summary` field required), the made-up plan in `plan.spec.ts` ST01_AC3 gained a `summary` text so it still type-checks. Nothing else changed.
- The same merge brought announced plans (`status: coming`) into the plans list. The page now treats only `status: live` ids as live, so an announced plan's address shows the 404 (test `ST01_AC2 an announced plan…`). While a new id loads, the tab title is plain "C1X" rather than the previous page's.
- Requirement 4 asks for a 16:9 model on desktop and square on a phone: done (`aspect-ratio`).
- `/plans` (the back link's target) doesn't exist yet, so the link currently opens the 404 page until the plans index story lands (the story's Assumptions allow this).
- ST-02 will reuse the description call this page already makes.
- Risk, as Requirement 1 specifies it: liveness comes only from the shared plans service, which turns a failed list call into an empty list for the rest of the page load. If that one call fails, a live plan's address shows the 404 until the page is reloaded. Robert may want the page to double-check with its own call before showing the 404; that would change Requirement 1.

**Tests that prove each AC**
- AC1: `plan.spec.ts` `ST01_AC1…` (unit, in order) and `e2e/plan.spec.ts` `ST01_AC1…` (browser, phone and desktop).
- AC2: `plan.spec.ts` `ST01_AC2…` (`/no-such-page`, `/share`: no description or build call) and `e2e/plan.spec.ts` `ST01_AC2…`.
- AC3: `plan.spec.ts` `ST01_AC3…` (made-up plan with one input and one single value) and `scripts/viewer-generic.test.mjs` `ST01_AC3…` (no plan words, ids or summary keys in the page code).
- AC4: `plan.spec.ts` `ST01_AC4…` (build call fails) and `ST01_Req6…` (an `invalid` answer).
- AC5: `e2e/plan.spec.ts` `ST01_AC5 phone…` (order, square model, no sideways scroll at 375 and 360, 44 px targets) and `ST01_AC5 desktop…` (two columns, 16:9); sideways drag turns it and vertical swipe scrolls: the existing `parts-viewer.spec.ts` `ST02_AC9` tests on `/tote-wall`; no console errors: the shared fixture fails any test that logs one. Screenshots: `e2e/screenshots.spec.ts` (`test-results/shots/`, both sizes).
- AC6: no 3D / Front / Side buttons: `e2e/plan.spec.ts` `ST01_AC1…`; dimension lines and tap-a-tote: `dimension-lines.spec.ts` and `tote-pull.spec.ts` still pass.
- AC7: manual, in UAT (Robert).

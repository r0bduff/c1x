# ST-01: The plan page frame and Plan → Build steps

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Story (replaces the layout built in EP-Model-Viewer ST-04) |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | Site shell ST-08 (the reusable 404) and ST-03 (the shared plans list and plan-to-address service). Their final IDs are updated once the shell thread files them. |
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
(filled in by the build agent)

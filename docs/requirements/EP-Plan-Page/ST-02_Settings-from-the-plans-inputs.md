# ST-02: Settings built from the plan's inputs

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-01 (the frame it fills); EP-Plan-Engine/CR-18 (typed fractions like `1 1/2`). Wants EP-Tote-Wall/CR-08 (max width) and EP-Plan-Engine/CR-19 (collapsed group), not required to build |
| Design refs | Design canvas "Customize your plans" panel; EP-Plan-Engine ST-04 (input schema), PE-D3, PE-D10; EP-Tote-Wall TW-D12–TW-D14; decisions PP-D3 |

## Intent
To show one control for every input the plan declares, with the plan's own labels, help, limits and steps, so the user can change any part of the design with a finger or a keyboard, because a form written by hand for the tote wall would have to be rewritten for every plan.

## Definition of done
This story is complete when `/tote-wall` shows a settings panel built only from the plan's description, in the plan's order and groups, where every control works and the current values are held in one place for the next stories to use.

## Verified when
1. The panel shows Bays, Rows, Gap, Tote and the optional Ceiling height with the engine's labels and help, and "More options" (rip rails, treated bottom, mounting, if the plan marks them) starts closed.
2. Choosing "Custom size" for the tote shows the custom tote measurements; choosing a named tote hides them.
3. Typing `1.6` in Gap and leaving the box shows `1 1/2` with a note that it was snapped.

## Requirements
1. **Controls by input type**, all from the plan's description:
   1. *Number:* a stepper (− value +) with the value also typeable (`inputmode="decimal"`), unit shown, steps and limits from the plan. The typed text is sent to the engine exactly as typed; the page parses nothing (CLAUDE.md decision 3: one tested length utility, in the engine). The value is sent when the person leaves the box or presses Enter; the engine answers with the value it used and a notice if it changed it (ST-03 shows it).
   2. *Choice* (few options): a pill toggle showing every option's label. *Bool:* a switch. *Catalogue* (tote): a select showing each option's display name (brand and store), with a "Custom size" option when the plan allows it.
   3. *Optional* number: shown as a "+ Set a max" button until used, then the stepper with a × that clears it.
2. **Order, groups and help** exactly as the plan describes them; help text under the label; no label or limit written in the front end.
3. **Hidden inputs** (the plan's "shown when" rule) are not shown, not sent and not kept in the address (PE-D10).
4. **Collapsed group:** a group the plan marks collapsed shows as a closed "More options" disclosure (button, `aria-expanded`). It opens by tap or key, and opens by itself if any input in it is not at its default (so a shared link never hides a changed value).
5. **Tote facts:** under the tote select, the chosen tote's measurements from the answer's reference data (rim width, depth, height with lid), and its note ("Measured from a real tote" only if the data says verified). No tote picture in this story.
6. **One source of values:** the controls read and write one shared set of current values (as strings keyed by input key), which ST-03 sends to the engine and ST-04 keeps in the address.
7. **Phones:** controls stack in one column, 44 px minimum targets, steppers' buttons at least 48 px wide, numeric keyboard on the typeable value, nothing sideways at 360 wide, the on-screen keyboard never covers the focused box.
8. **Waiting on the engine:** the "More options" group needs the plan to mark a group collapsed (EP-Plan-Engine/CR-19). Until it exists, this story shows every group open and the closed behaviour is tested with a made-up plan.
9. Not in this story: sending values to the engine (ST-03), the address (ST-04), messages (ST-03, ST-05). A maximum width control needs no work here: it appears as an ordinary optional number once EP-Tote-Wall/CR-08 declares it.

## Assumptions
- ST-01 is built. EP-Configurator ST-07's display step may arrive later; until then lengths show as the API's text.
- The plan description's input shapes are those in EP-Plan-Engine ST-04 and the generated client.

## Acceptance criteria
1. **ST-02.AC1** Given the tote wall's description, then the panel shows exactly its inputs in its order and groups with its labels, help and units, and nothing else.
2. **ST-02.AC2** Given a made-up plan description with one input of each type, then each type draws its control, and the page code contains no tote-wall keys or labels.
3. **ST-02.AC3** Given a number input, when + or − is pressed, then the value moves by the plan's step and stops at the plan's limits (the button disabled at each limit, announced to a screen reader).
4. **ST-02.AC4** Given a typed `1 1/2`, `1.5`, `3/4` or `abc`, then each is sent to the engine unchanged and the field shows what the engine used, with its notice for `abc`; none throws or blanks the field.
5. **ST-02.AC5** Given the tote is Custom, then the custom measurement inputs show; given a named tote, they are hidden and absent from the shared values.
6. **ST-02.AC6** Given an optional number, then it starts as "+ Set a max"; pressing it shows the stepper at the engine's default start (or the plan's minimum if none), and × removes the value.
7. **ST-02.AC7** Given a made-up plan with a collapsed group, then it starts closed, opens by tap and by keyboard, and starts open when a value in it is not the default.
8. **ST-02.AC8** Browser tests at phone and desktop: every control reachable and at least 44 px; at 375 and 360 no sideways scroll; focusing a typeable value on the phone project keeps it in view; no console errors. PR screenshots at both sizes.
9. **ST-02.AC9** Manual check in UAT on Robert's phone: each control works with a finger and the number keyboard appears for typed values.

## Questions
(none — build agents add questions here and stop)

## Implementation notes

**What was built**
- `web/src/app/settings/plan-settings.*`: the settings panel. One control per input the plan declares, in its groups and `order`: number → stepper with a typeable box (`inputmode="decimal"`, unit, plan step and limits); choice → pill radio group; bool → switch; catalogue → select with the plan's display names, plus "Custom size" when `allowCustom`; optional number → "+ Set a max", then the stepper and ×. Collapsed groups show a "More options" disclosure (`aria-expanded`, `aria-controls`). The engine's notices for an input show under it (ST-03 fills them).
- `web/src/app/settings/catalog-facts.ts`: the chosen tote's rim width, depth and height with lid from the answer's reference data, and "Measured from a real tote" only when the row is verified. It is the one piece that knows a catalogue's fields, so the panel itself names nothing from a plan.
- `web/src/app/pages/plan/plan.*`: the page holds the one set of current values (`values`, input key → text), seeded from the engine's default answer; the panel reads and writes it (`[(values)]`). ST-03 sends it, ST-04 puts it in the address.
- `web/src/app/api/models.ts`: names for the generated client's input, group, notice and reference types. No API change.

**Decisions the story left open**
- "+ Set a max", "More options", "Custom size" and "Measured from a real tote" are the story's own words, so they are written in the front end; every label, help, limit, step and default comes from the plan.
- Typed text is stored exactly as typed. The stepper steps from the typed value when it is a plain number, else from the default, until the engine's answer replaces it (ST-03). This is marked as a `shortcut:` in the code.
- At a limit, + or − stays focusable with `aria-disabled="true"` and announces "<label> is at its maximum/minimum" through a polite live region instead of being removed from the tab order, so keyboard users hear why nothing moved.
- Hidden inputs are dropped from the values on every write (PE-D10); a collapsed group starts open when any value in it differs from the plan's default or the engine has a notice for it (a thrown-away value comes back at the default, and its notice must not hide), and the person's own open/close wins after that.
- + and − move to the next point on the plan's step grid (anchored at the minimum) in the pressed direction, so a value between steps never skips one. The engine still decides the value it uses.
- A repeating group draws no control: no plan declares one yet.

**Not done, and why**
- Sending values to the engine, the snapped "1 1/2" display with its note (Verified-when 3), and the address: ST-03 and ST-04, as req 9 says. AC4's "shows what the engine used, with its notice" is proved in the unit test with a recorded answer.
- AC9 is Robert's manual check on his phone in UAT.
- The tote facts (req 5) name the `totes` catalogue's fields in `catalog-facts.ts`, so another plan's catalogue shows no facts until the engine sends display facts per row. Kept as the story asks; a follow-up card covers making it generic.
- Lengths show as the API's decimals (`20.25 in`) until EP-Configurator/ST-07's fraction display step exists (story assumption).

**Tests that prove each AC**
- AC1: `plan-settings.spec.ts` "ST02_AC1 …" (the tote wall's recorded description: inputs, groups, order, labels, help, units, nothing else).
- AC2: `plan-settings.spec.ts` "ST02_AC2 …" (a made-up plan with one input of each type); `scripts/viewer-generic.test.mjs` "PP_ST02_AC2 …" (the panel's code contains none of the tote wall's keys, labels, help, options or group names).
- AC3: `plan-settings.spec.ts` "ST02_AC3 …" (also a value between steps); `e2e/settings.spec.ts` "ST02_AC3 …" (stops at the limit, `aria-disabled`, announced).
- AC4: `plan-settings.spec.ts` "ST02_AC4 …" (`1 1/2`, `1.5`, `3/4`, `abc` stored unchanged; the box then shows the engine's value and its notice); `e2e/settings.spec.ts` "ST02_AC4 …" (nothing throws or blanks the box).
- AC5: `plan-settings.spec.ts` "ST02_AC5 …" (both); `e2e/settings.spec.ts` "ST02_AC5 …".
- AC6: `plan-settings.spec.ts` "ST02_AC6 …"; `e2e/settings.spec.ts` "ST02_AC6 …" (focus moves to the box, then back to "+ Set a max").
- AC7: `plan-settings.spec.ts` "ST02_AC7 …" (made-up plan; starts open when a value is changed or has a notice); `e2e/settings.spec.ts` "ST02_AC7 …" (the tote wall's real collapsed "Build" group, by tap and by Enter/Space).
- AC8: `e2e/settings.spec.ts` "ST02_AC8 …" ×2 at phone (375 and 360) and desktop: every control reachable by Tab and at least 44 px, step buttons at least 48 px, no sideways scroll, focused typed boxes stay in view above the keyboard, no console errors (fixtures.ts). Screenshots: `test-results/shots/{phone,desktop}-plan-settings{,-page}.png`.
- `plan.spec.ts` "ST02 the settings start from the engine's default answer …": the page's one set of values.

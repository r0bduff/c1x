# ST-04: The address holds your design

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Story |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-02, ST-03 |
| Design refs | CLAUDE.md decision 6; EP-Plan-Engine PE-D10; decisions PP-D4 |

## Intent
To keep the current settings in the page address, so the user can bookmark a design, use Back, or send the address to someone and have the same design open, because no account exists to store it.

## Definition of done
This story is complete when the address always describes the settings on screen, and opening that address on another device shows the same design.

## Verified when
1. After changing Bays to 3, the address ends `?bays=3`; changing it back to the default removes it.
2. Opening `/tote-wall?bays=3&rows=4&gap=1` in a new tab shows a 3 × 4 wall with a 1 in gap (TW-GC-03).
3. Opening `/tote-wall?bays=99` shows the engine's answer (clamped, with its note), not an error page.

## Requirements
1. **Keys are the engine's input keys** (PP-D4). A value equal to the plan's default is left out; with every value default, the address has no query.
2. **Hidden inputs** (not shown by the plan's rule) are not kept in the address.
3. **Opening an address:** the query is read as the starting values and sent to the engine as is; the engine's notices explain anything it changed (ST-03). Unknown keys are ignored and dropped from the address.
4. **While adjusting:** the address updates after each answer, replacing the current history entry while a person is still adjusting, so Back leaves the page, not the last click. (Claude's call: one entry per page visit.)
5. **Reload and copy:** reloading shows the same design; the address in the bar is what ST-06 copies.
6. **Collapsed groups** open on load when the address changes anything in them (ST-02 Req 4).
7. **Phones:** nothing different; addresses stay short enough to share by text.
8. Not in this story: saved designs with short ids (after 1.0, with build records).

## Assumptions
- ST-02's shared values and ST-03's answers exist.

## Acceptance criteria
1. **ST-04.AC1** Given only the default values, then the address has no query; given Bays 3, then `?bays=3`.
2. **ST-04.AC2** Given the TW-GC-03 inputs (bays 3, rows 4, gap 1) in the address, then the page's first configure call carries exactly those values and the settings show them.
3. **ST-04.AC3** Given `?bays=99`, then the engine's clamped value and notice show (fixture), and the page doesn't fail.
4. **ST-04.AC4** Given the tote is changed from Custom to a named tote, then the custom measurements disappear from the address.
5. **ST-04.AC5** Given `?foo=1&bays=3`, then `foo` is dropped from the address after load.
6. **ST-04.AC6** Given several changes then Back, then the browser leaves the plan page rather than stepping through each change.
7. **ST-04.AC7** Browser tests at phone and desktop: change a value, reload, the same design shows; open a prepared address and see it; no console errors.

## Questions
(none — build agents add questions here and stop)

## Implementation notes
**Built** (`web/src/app/pages/plan/plan.ts`): the page reads the address's query as the first configure call's inputs (no query still sends `{}`), and after every answer writes back the engine's used values minus any equal to the plan's default (`defaultText`, now exported from `plan-settings.ts`). Unknown keys never come back from the engine, so they drop out; hidden inputs aren't in the engine's answer either, so the custom sizes vanish when the tote changes (Req 2, AC4). Collapsed groups open from the loaded values with no new code (Req 6).

**Decisions the story left open**
- The address is replaced with `Location.replaceState`, not `Router.navigate`. The app has `scrollPositionRestoration: 'enabled'`, so a router navigation (even query-only) scrolled the page to the top after each change; the existing phone test `ST02_AC8 … stays in view` caught it. `replaceState` also means one history entry per visit (Req 4, AC6).
- Query values go to the engine as the strings the address holds; a repeated key uses its first value.
- An invalid first answer is the empty state (ST-01), so the address is left as typed in that case.

**Tests**
- Unit (`plan.spec.ts`, "ST-04"): `ST04_AC1`, `AC2` (TW-GC-03 recording), `AC3` (clamped answer built from a recording's notice shape; the engine's wording isn't asserted beyond what it sends), `AC4`, `AC5`, `AC6` (history length unchanged).
- Browser (`e2e/address.spec.ts`, phone and desktop): `ST04_AC7` open a prepared address, reload, change a value; unknown key dropped; plain page has no query. `fixtures.ts` now also serves a recorded answer for an address that holds only some of its values.
- Screenshots: `test-results/shots/{phone,desktop}-address-opened.png` and `-address-changed.png`.

**Not done:** the engine's clamped answer for `?bays=99` isn't recorded in `fixtures/`, so AC3 uses a hand-made answer; record one when the endpoint fixture tests next change. `site-header ST04_AC7 desktop` failed once in the full browser run under load and passed alone.

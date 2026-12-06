# EP-Configurator

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Planned: stories not yet written (write after Gate TW-G2) |
| Branch | `epic/EP-Configurator` |
| Agents | Front end |
| Key | `CF` |
| Design | platform design doc §5.8; `docs/design/SPEC.md` "Configurator"; `docs/design/mockups/configurator.mockup.html` |

## Why
Turns the engine into the thing people touch: adjust a plan and watch the 3D model change. It must work for any plan without plan-specific code.

## Already decided (from discussion)
- Form generated entirely from the plan schema; stepped/typed values only (no sliders).
- Inputs live in the URL query while adjusting; each change calls `configure` (debounced).
- Notices and validation messages shown next to their inputs; errors block, warnings advise.
- One generic adapter: Part list → viewer boxes using display hints; `demo-tote-wall.ts` deleted.
- TypeScript client generated from the OpenAPI document.
- Tote select shows brand + store names, never logos, with a "measure your tote" hint and custom tote option.
- Releases together with EP-Tote-Wall.

## Expected stories (outline)
Generated API client · schema-driven form (number, choice, bool, catalog ref, optional, visibleWhen) · URL state · configure calls and notices · viewer adapter from parts · summary values (headline + table) · validation display.
Repeating-group editor: later CR, when a plan needs it.

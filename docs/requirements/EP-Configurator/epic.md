# EP-Configurator

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Planned: epic drafted 2026-12-07; open questions below; stories not yet written |
| Release | [0.4.0](../releases/REL-0.4.0.md), after 0.3.0 proves the back end and front end work together |
| Branch | none: stories branch from and PR into `release/0.4.0` (RP-D22) |
| Agents | Front end (a back-end CR only if the API needs one) |
| Key | `CF` |
| Design | platform design doc §5.8; `docs/design/SPEC.md` "Configurator"; `docs/design/mockups/configurator.mockup.html`; EP-Plan-Engine ST-04 (input schema and normalization) and ST-08 (endpoints); EP-Tote-Wall TW-D12–TW-D14 (the first plan's inputs) |
| Builds on | [EP-Model-Viewer](../EP-Model-Viewer/epic.md) (0.3.0): generated client, generic viewer, `/tote-wall` showing the default build |

## Why
Turns the engine into the thing people touch: adjust a plan to your wall, ceiling, totes and tools, and watch the model, sizes and boards change. It must work for any plan without plan-specific code: the next plan gets a working configurator by declaring its inputs.

## Goals
- `/tote-wall`'s inputs become a real form generated from the plan's input schema (`GET /api/v1/plans/{id}`): every input type the engine supports.
- Each change re-runs `configure`; the model, summary ("91½ in wide · 20 totes · Boards: 8 ft"), rail heights and messages update.
- The current settings live in the URL, so any build can be shared or bookmarked without an account.
- Validation from the API shown where it belongs: errors block (no new model), warnings advise, notices explain what changed ("snapped to 1 1/2").
- **Home page showcase:** the home page's spinning tote wall slowly changes between a few preset builds, so a visitor sees what "configurable" means before clicking anything (Robert, 2026-12-07). Home page only; `/tote-wall` stays on the visitor's own build.
- **Phone first** (requirements README "Phones first"): most people will configure on a phone, in the garage or at the store. Every story is specified and tested at 375 × 812 with touch and at 1280 × 800.

## Non-goals
- Cut list, shopping list, build steps, saved builds (EP-Builds-and-Guide).
- Repeating-group editor (later CR, when a plan needs it).
- Metric units, sliders, accounts.

## Anti-goals
- Any tote-wall input key, label, range or rule written in the front end. Labels, help text, steps, limits and messages all come from the API.
- Numbers on screen the engine didn't produce.
- A typed value silently changed: every adjustment shows its notice.

## Already decided
- Form generated entirely from the plan schema; stepped/typed values only (no sliders) (PE-D3).
- Inputs live in the URL query while adjusting; each change calls `configure` (debounced) (CLAUDE.md ADR 6).
- Notices and validation messages shown next to their inputs; errors block, warnings advise (PE-D14).
- Tote select shows brand + store names, never logos, with a "measure your tote" hint and custom tote option.
- Hidden inputs (`visibleWhen`) are not shown, not sent and not kept in the URL (PE-D10).
- Builds on EP-Model-Viewer's client and viewer (MV-D4).
- Phones first; browser tests at both sizes on every story (MV-D10, EP-Model-Viewer ST-05).

## Showcase presets (Claude's proposal)
The presets come from the plan, not the front end, so the anti-goal holds (no tote-wall inputs in page code) and plan #2 gets a showcase for free.
- **EP-Plan-Engine CR-10 (back end):** a plan may declare up to 4 named showcase presets (name + inputs); `GET /api/v1/plans/{id}` returns them; each must pass validation with no errors (checked by a test over every plan).
- **EP-Tote-Wall CR-03 (back end):** declare the tote wall's presets. Proposed, each showing a different thing the app does:
  1. **Default** — 4 × 5, free-standing (the 0.3.0 model).
  2. **Small, on the wall** — 2 bays × 3 rows, screwed to the wall (brace goes away, rack shrinks).
  3. **Wide** — 6 bays × 4 rows, free-standing (two braced sections, 12 ft boards).
- **ST-07 (front end):** cycles whatever presets the API returns; with none, the hero shows the default build as in 0.3.0.

## Proposed phone layout (Claude's proposal; confirm with Q3)
Below 900px: the model sticks to the top of the screen at about 40% of the height, with the summary line under it; the form scrolls beneath, so every change is visible as you make it. Steppers are 44px targets with the value typed in a numeric keypad (`inputmode="decimal"`). Messages sit beside their input, not in a toast. Rail heights and the shop buttons come after the form. Landscape phones fall back to the desktop side-by-side layout when wide enough.

```
┌─────────────────────┐
│  [ 3D model, sticky ] │
│ 91½ in wide · 20 totes│
├─────────────────────┤
│ Bays      [−] 4 [+]  │  ← scrolls
│ Rows      [−] 5 [+]  │
│ Gap       [−] 1½ [+] │
│ Mounting (Free|Wall) │
│ …                    │
└─────────────────────┘
```

## Stories (outline, to write after the open questions)

| ID | Title | Covers |
|---|---|---|
| ST-01 | Schema-driven form | Render every input type from the schema: number (stepper − / value / + plus typing, unit), choice, bool, catalog ref with custom, optional (empty = not set), `visibleWhen`; groups in order; labels and help from the API. |
| ST-02 | URL state | Inputs ↔ query string; defaults left out of the URL; back/forward works; a pasted link restores the build; unknown or bad values handled by the API's notices. |
| ST-03 | Live configure | Debounced calls, latest answer wins, the model and summary update in place (viewer animates changes per part id), loading state that never blanks the model. |
| ST-04 | Messages | Errors on their input and blocking; warnings in the advisory box; notices beside the changed input; the invalid state of the model. |
| ST-05 | Copy link (if agreed) | "Share this build": the page URL in mono and a Copy link button. |
| ST-07 | Home page showcase | The hero cycles through the plan's showcase presets (from the API, see below) while it spins: hold each about 6 s, then morph to the next using ST-03's per-part animation (parts that stay move and resize, new parts grow in, removed parts fade out). A small caption under the model shows the preset's name and its summary line from the API. All presets are fetched once after the first is drawn; one that fails is skipped. Stops on the first preset with `prefers-reduced-motion`; pauses when the tab is hidden or the hero is off screen. Same on phones. Needs ST-03. |
| ST-06 | UAT checks | QA agent checks for the configurator against the tote wall golden cases through the live page, at both sizes; Robert signs off on his phone. |

## Open questions (for Robert)
1. **Mockup refresh.** The approved mockup shows the old inputs (Floor gap, Tote gap). The plan now also has rip rails, treated bottom, mounting, ceiling height and custom tote sizes. Refresh the mockup first, or write generic control rules (number → stepper, bool → switch, choice → pill toggle, catalog → select) in the house style and let the builder follow them?
2. **Invalid builds.** When an input makes the build invalid (e.g. taller than the ceiling), does the model keep showing the last valid build, dimmed, with the error, or go empty?
3. **Phone layout.** SPEC has no phone layout for the configurator. Proposed above: model pinned on top, form scrolling below. Agree?
4. **Share link.** Put "Copy link" in this epic (the URL already holds the build) or leave it with EP-Builds-and-Guide's saved builds?

## Release
0.4.0, after 0.3.0 is live. `/tote-wall`'s inputs are disabled in 0.3.0 ("Adjusting comes next"); this epic turns them on.

# CR-34: Catalogue facts for any plan

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-07, ST-08) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | S |
| Depends on | none |
| Design refs | `docs/design/revised/Plan.dc.html`, "Size your build": the line of facts under the tote choice; card #213 |

## Intent
To have the configure answer carry, for each catalogue choice it used, the facts the page shows under that choice, already written out, so the size panel can show them for any plan's catalogue, because foundational decision 1 says a new plan needs no front-end changes, and today the tote facts are written in the front end (`web/src/app/settings/catalog-facts.ts`, #213). The power tool wall's tool presets and the birdhouse's bird presets use the same line.

## What changes
- **ST-07 / ST-08:** the configure response's `reference` holds the full specs of the totes and stock it used (`totes` by input key, `stock` by id). It gains `choices`: one entry per catalogue input, keyed by input key, with the chosen row's name and its facts. `totes` and `stock` stay as they are.
- Nothing else in configure, and nothing in plan detail, changes.

## Definition of done
This change is complete when configuring any plan with a catalogue input returns that input's chosen row with its facts written out, and the OpenAPI document and client describe it.

## Verified when
1. Configuring the default tote wall returns, under `reference.choices.tote`, Greenmade 27 with three facts (Rim width, Depth, Height with lid) as inches with fractions and the note "Measured from a real tote".
2. Configuring with a custom tote size returns no entry for `tote`.

## Requirements
1. **Shape.** `reference.choices` is a map from input key to `{ id, name, facts, note }`: `id` the chosen row's id, `name` its display name, `facts` a list of `{ label, text }` in display order, `note` an optional line.
2. **Who writes them.** The shared reference code writes a catalogue's facts, not the plan, so every plan using the catalogue shows the same line. For totes: "Rim width", "Depth" and "Height with lid", each `text` from the shared inch formatter in the Cut style (`20 1/4"`, PE-D5, PE-D23), and `note` "Measured from a real tote" only when the row is verified. A new catalogue (tool presets, bird presets) adds its own facts in the same place when its plan is built.
3. **Only rows used.** An entry appears for each catalogue input whose value is a catalogue row. A custom value (a measured tote) has no entry, as today the page shows no facts for it.
4. **Plain text.** Labels, texts and notes are plain ASCII (PE-D26).
5. **API.** The OpenAPI document and the generated client describe `choices`.
6. Not in this change: the page (EP-Plan-Page CR-11 shows the facts), more tote brands (they wait on Robert's measurements), plan detail's catalogue options (they keep their raw sizes for the picker).

## Assumptions
- ST-07's tote rows carry `Verified`, and the shared inch formatter exists (PE-D23).

## Acceptance criteria
1. **CR-34.AC1** Given TW-GC-01, then `reference.choices.tote` has id `greenmade-27`, its display name, facts Rim width, Depth and Height with lid in that order, each `text` equal to the shared formatter's Cut-style output for that row's value, and note "Measured from a real tote".
2. **CR-34.AC2** Given a tote row that isn't verified, then its entry has the same three facts and no `note`.
3. **CR-34.AC3** Given a tote wall configured with a custom tote size, then `reference.choices` has no `tote` entry.
4. **CR-34.AC4** Given a test plan with no catalogue input, then `reference.choices` is empty.
5. **CR-34.AC5** Given the committed OpenAPI document, then it describes `choices`, and the generated client compiles.

## Questions
(none)

## Implementation notes
- **Where.** `Plans.Core/Reference/CatalogChoice.cs` writes a tote's facts (Rim width, Depth, Height with lid via `InchFormatter.Format`, the Cut style; note only when `Verified`). `ReferenceValues.Choices` is derived from `Totes`, so it has the same keys and a custom or hidden tote has no entry; no constructor or plan changes. The API maps it as `reference.choices` (`CatalogChoiceDto`, `CatalogFactDto`), and the OpenAPI document and `web/src/app/api/schema.ts` are regenerated.
- **Web.** Only two spec fixtures gained `choices: {}` so the new required field compiles. `catalog-facts.ts` is untouched: showing the facts from `choices` is EP-Plan-Page CR-11.
- **Tests.** `CatalogChoiceTests` (Core): CR34_AC1 to AC4; AC1 and AC3 configure through the engine (TW-GC-01 loaded from golden-cases.json). AC4 checks `ReferenceValues.Empty` (no catalogue input means nothing resolved). CR34_AC5 in `OpenApiTests`.

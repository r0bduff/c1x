# ST-05: Tote wall showcase builds and tote names

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-02, EP-Plan-Engine CR-10 |
| Design refs | [decisions.md](decisions.md) TW-D30, TW-D31; [golden-cases.json](golden-cases.json) TW-GC-01, TW-GC-03, TW-GC-17, TW-GC-13 |

## Intent
To give the tote wall four example builds and plain names for its totes, so the home page can cycle through real, signed-off racks and a tapped tote can say what it is, because the home page and the tote pop-up only show what the plan tells them.

## Definition of done
This story is complete when the tote wall declares its four showcase builds and every tote part is named after its tote.

## Verified when
1. `GET /api/v1/plans/tote-wall` lists "Default", "Three by four", "Five wide" and "On the wall", in that order.
2. Each one configures to the racks of its golden case.
3. A tote in the default build is named "Greenmade 27 gal tote".

## Requirements
1. **Showcase presets** (TW-D30), each the inputs of a confirmed golden case: "Default" (TW-GC-01), "Three by four" (TW-GC-03), "Five wide" (TW-GC-17), "On the wall" (TW-GC-13).
2. **Tote part names** (TW-D31): catalog tote → "{brand} {model} tote" from the catalog (e.g. "Greenmade 27 gal tote"); custom → "Custom tote".
3. Not in this story: other part names (already set in ST-02), the home page.

## Assumptions
- ST-02 and EP-Plan-Engine CR-10 are merged.

## Acceptance criteria
1. **ST-05.AC1** Given the plan endpoint, then `showcase` has exactly the four names in Req 1, in order, and each preset's inputs equal its golden case's inputs.
2. **ST-05.AC2** Given each preset, when configured, then the result matches its golden case (reuses the ST-02 golden-case assertions).
3. **ST-05.AC3** Given TW-GC-01, then every tote part's name is "Greenmade 27 gal tote"; given TW-GC-06, "Custom tote".

## Questions
(none)

## Implementation notes
**Built:** `ToteWallV1.Showcase` declares the four presets in TW-D30's order, each with exactly its golden case's inputs (keys from `ToteWallInputs.Keys`). `ToteWallGenerator.AddTotes` names each tote part "{Brand} {Model} tote" from the catalog, or "Custom tote" for a custom tote (TW-D31); the catalog's own display name ("Greenmade 27 gal (Costco)") is no longer used for parts.

**Decisions left open by the story:** none of substance. The custom case keys off the custom tote id rather than its placeholder brand/model, so it reads "Custom tote", not "Custom Custom tote".

**Side effect:** the front end's recorded responses (`web/src/testing/fixtures/tote-wall-default.json`, `tote-wall-5x5.json`) were re-recorded with `C1X_RECORD_FIXTURES=1`, as ST-02 Req 7 prescribes; the only change is the 45 tote names.

**Tests:**
- ST-05.AC1: `ToteWallApiTests.ST05_AC1_TheShowcaseListsTheFourBuildsInOrder_EachWithItsGoldenCasesInputs` (through the real endpoint; inputs compared to `golden-cases.json`).
- ST-05.AC2: `ToteWallGeneratorTests.ST05_AC2_EachShowcaseBuildConfiguresToItsGoldenCase` (each preset builds exactly the golden case's rack, which the ST-02 golden-case tests hold to `golden-cases.json`). CR-10's every-plan test also proves the presets configure with no error or notice.
- ST-05.AC3: `ToteWallGeneratorTests.ST05_AC3_EveryToteIsNamedAfterItsTote` (TW-GC-01 and TW-GC-06).

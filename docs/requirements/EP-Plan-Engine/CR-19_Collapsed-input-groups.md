# CR-19: A plan can mark an input group as "More options"

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-04, ST-08); also EP-Tote-Wall TW-D12 |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only. Release [0.4.0](../releases/REL-0.4.0.md). |
| Depends on | none |
| Design refs | EP-Configurator epic "Already decided" (Robert, 2026-12-08); design artifact, Plan page |

## Intent
To let a plan say which groups of inputs are tucked away until asked for, so the plan page can show the few main inputs first and keep the rest under "More options", because phone screens are small and most people only change a few things.

## What changes
- **ST-04** gave every input a group name and nothing more. A plan can now also declare, per group, that it starts collapsed.
- **ST-08** returned each input's group name. The plan detail now also lists the groups in form order with that flag.
- **TW-D12** listed the tote wall's inputs and groups. It now says which group is collapsed (see Questions).

## Definition of done
This story is complete when a plan can declare a group collapsed, the plan detail tells the front end, and the tote wall's detail marks the right group.

## Verified when
1. The tote wall's detail lists its groups in order, and exactly one is marked collapsed.
2. A plan that declares no collapsed group returns every group as not collapsed.
3. Configuring any build gives the same result as before.

## Requirements
1. **Declaration.** The input schema gains an optional list of group settings (group name, starts-collapsed). A group not listed is open. Every listed name must match a group some input uses; a typo fails at startup like other schema mistakes.
2. **API.** Plan detail gains `groups`: every group in form order (the lowest input order in each), each `{ name, collapsed }`. Inputs keep their `group` name; nothing about configure changes.
3. **Hidden inputs** stay governed by `visibleWhen`; collapsing only changes where the form puts them. Custom tote measurements still show when "custom" is chosen, inside the Tote group as today.
4. **Tote wall.** The tote wall collapses its **Build** group (Robert, 2026-12-12).
5. Not in this story: how the page draws "More options" (Plan page epic), per-input collapsing.

## Assumptions
- EP-Plan-Engine ST-04 (schema) and ST-08 (detail endpoint) are released.
- Robert, 2026-12-12: rip rails and treated bottom stay in the form.

## Acceptance criteria
1. **CR-19.AC1** Given a test plan with groups Size and Extras and Extras declared collapsed, then its detail lists Size (open) then Extras (collapsed).
2. **CR-19.AC2** Given a test plan with no declaration, then every group in its detail is `collapsed: false`.
3. **CR-19.AC3** Given a declaration naming a group no input uses, then the schema check fails with a clear message.
4. **CR-19.AC4** Given `tote-wall`, then its detail marks exactly `Build` as collapsed, and every other group open, in the order of the inputs' `order` values.
5. **CR-19.AC5** Every existing schema, API and golden-case test passes unchanged; the OpenAPI document and generated client carry `groups`.

## Questions
- (none: Robert confirmed 2026-12-12 that the tote wall collapses **Build** only: rip rails and treated bottom. Size, Spacing, Tote and Room stay open.)

## Implementation notes
**Built.** `InputSchema` takes an optional list of collapsed group names and exposes `Groups` (every group in form order with its collapsed flag). A name no input uses is reported by `Check()`, so a typo fails registration at startup. The plan detail gains `groups` (`{ name, collapsed }`). The tote wall declares `Build` collapsed. The OpenAPI document, generated client types and the recorded tote wall fixtures were regenerated; `configure` is untouched.

**Decisions left open by the story.** The typo case reuses the existing "invalid definition" problem kind rather than adding a new one. Groups are read from top-level inputs only (a repeating group's own items keep their own group names, as before). One front-end test file, `web/src/app/api/plans-api.spec.ts`, got `groups: []`-style data because its hand-written plan detail no longer type-checks without the new field.

**Not done.** How the page draws "More options" (Plan page epic, per the story).

**Tests:**
- AC1: `CR19_AC1_ADeclaredGroupIsCollapsedAndGroupsKeepFormOrder`
- AC2: `CR19_AC2_NoDeclarationLeavesEveryGroupOpen` (schema), `CR19_AC2_TheDetailListsGroupsInFormOrderAllOpenWhenNoneIsDeclared` (API)
- AC3: `CR19_AC3_ADeclarationNamingAGroupNoInputUsesFailsTheSchemaCheck`
- AC4: `CR19_AC4_TheToteWallCollapsesBuildOnly`, `CR19_AC4_TheToteWallDetailMarksOnlyBuildCollapsed`
- AC5: the full .NET suite passes (the tote wall fixture test was re-recorded as its own note says); the api client check shows no drift after regenerating.

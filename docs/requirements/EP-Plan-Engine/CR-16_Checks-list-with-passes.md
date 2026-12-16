# CR-16: The result lists every check, passed or not

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, ST-05, ST-06, ST-08) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only. Release [0.4.0](../releases/REL-0.4.0.md). |
| Depends on | none |
| Design refs | EP-Plan-Engine PE-D14; design artifact, Plan page "Checks" |

## Intent
To have the engine return a list of checks, each marked passed, watch-out or failed, with its own short title and detail, so the plan page can show "Fits under your ceiling · 3 in to spare" next to "Top row needs a step stool", because today the engine only reports what is wrong and the page would have to invent the good news.

## What changes
- **ST-03 / ST-08** returned errors and warnings only. The result and the configure response now also carry passed checks.
- **ST-06** (the ceiling rule) used to be an error that stopped the build when the rack was taller than the ceiling. It is now a **warning** that never blocks, raised when the size **reaches or passes** the limit (Robert, 2026-12-12: "warn only"; "hits or exceeds"). It becomes one shared "size within limit" rule used for both max height and max width, with no margin.
- **ST-05 / ST-06** let a plan's `Validate()` and the shared rules return nothing for a pass. They now return a message every time.

## Definition of done
This story is complete when a configure call returns a `checks` list that a plan fills in through the shared rules, today's `validation` list is unchanged, and a plan that reports no checks still works.

## Verified when
1. Configuring a plan that reports checks returns them in order, each with a status of `ok`, `warn` or `fail`; a `fail` from a warning-severity rule doesn't block the build.
2. `validation` equals `checks` without the `ok` entries, and nothing else in `validation` changed.
3. Configuring a plan that reports no checks returns an empty list, not an error.

## Requirements
1. **Check shape.** `{ code, status, title, detail, inputKey?, view?, limit?, values }`. `limit` is `{ axis, value, valueText, label }` (`axis` is the existing `Axis`: `Y` for a height limit, `X` for a width limit; `value` in inches; `valueText` written by the engine's length formatter in inches, like every overall size (PE-D33), so the front end never formats a number; `label` is the limit input's own label, "Max height" or "Max width"), set by the shared size-limit rule whenever a limit is given, passing or not, and absent otherwise. It lets the page and the drawings draw the limit box or line from the checks list alone, coloured by the check's status, with no plan-specific code. `status` is `ok`, `warn` or `fail`. `title` is a short plain statement ("Fits under your ceiling"); `detail` carries the numbers ("3\" to spare", written with the engine's length formats). `inputKey` points at the input a person would change. `view` is an optional view id (text, null by default) naming a declared drawing view, because figure numbers are positional (EP-Drawings DR-D10); the views are declared under EP-Plan-Engine/CR-15. `values` is the same kind of number map `validation` messages carry today.
2. **One method, no second one.** `Validate()` returns every check, passes included: `ValidationMessage` gains a `Pass` severity plus `title` and `detail`. There is no separate `Checks()` method, so the geometry is worked out once and the two lists can't drift. The engine still blocks only on `Error`.
3. **Shared rules always answer.** The ceiling, reach and tip-over rules (ST-06) return a message every time (a `Pass` when fine) instead of null. Failing cases keep today's text and code.
4. **A rule sets its check's status; only `Error` blocks.** A check's `status` is `ok`, `warn` or `fail` and is chosen by the rule, because the design shows a build that is too tall as a red × (`fail`) while the model still draws. Severity still decides blocking: `Error` blocks generation, `Warning` and `Pass` never do; `outcome` says whether the build is blocked. Usual pairings: `Pass` → `ok`, `Warning` → `warn`, `Error` → `fail`; the fit rules (max height, max width) are the exception: severity `Warning`, status `fail`. A plan may mark a check `ok` with a note (for example, "No max height set").
5. **Blocked builds still list checks.** When a build is blocked, the checks that could be worked out are still returned (a custom tote that fails its own checks stops the rest, as today).
6. **API.** The configure response gains `checks`, the full list from `Validate()`. `validation` is the same list without the passes, exactly as today. Both are described in OpenAPI so the generated client gets the types. Lengths in `detail` are written by the engine's inch formatter (PE-D33), so they read `3"`, never `in`.
7. Not in this story: which checks the tote wall reports (EP-Tote-Wall/CR-07), the view ids (CR-15), any `web/` change.

## Assumptions
- EP-Plan-Engine is released and its tests pass.
- The shared rules already return `ValidationMessage` data and never throw (PE-D14).

## Acceptance criteria
1. **CR-16.AC1** Given a test plan whose checks are one `ok`, one `warn` and one `fail`, when it is configured, then `checks` returns all three in the order the plan gave them, each with its code, status, title and detail.
2. **CR-16.AC2** Given the same test plan, then `validation` holds exactly one warning and one error, with the codes and messages of the `warn` and `fail` checks, and no entry for the `ok` check.
3. **CR-16.AC3** Given a plan that declares no checks, when it is configured, then `checks` is an empty list and the response is otherwise identical to before.
4. **CR-16.AC4** Given the shared size-limit rule with limit 100, and a size of 90, 99.75, 100, 100.25 and a case with no limit set, then it returns `ok` ("10\" to spare"), `ok` ("1/4\" to spare"), `fail`, `fail` and `ok` ("No max height set"), in that order. Each `fail` has severity `Warning`, code `CEILING_EXCEEDED` for height or `WIDTH_EXCEEDED` for width, and names how far the size is at or over the limit ("0\" over" at 100). Nothing in this rule is an error, and none of them blocks.
5. **CR-16.AC5a** Given the shared size-limit rule with a limit of 100 on `Y`, then the check carries `limit { axis: Y, value: 100, valueText: "100\"", label: "Max height" }` whether it passes or fails; with no limit set, the check has no `limit`. Given the same on `X` with label "Max width", the axis is `X` and the label is that one.
5. **CR-16.AC5** Given the same for the reach rule at and just over 72 in, and the tip-over rule free-standing and anchored, then `warn` appears only where today's warnings appear, and the anchored tip-over check is `ok` with a note that the rack is anchored.
6. **CR-16.AC6** Given the OpenAPI document, then `checks` is described with the three statuses, and the generated client builds with the new type.
7. **CR-16.AC7** Given the new `Pass` severity, then none of the places that read `ValidationSeverity` treat it as a warning or error: the engine's error check that stops generation (`PlanEngine`), the API's mapping to the response (`ConfigureResponseDto`), and the showcase check that fails on errors (`ShowcaseCheck`). A passing-only plan generates and is `ok`; a test for each place names it.
8. **CR-16.AC8** Every existing engine and API test passes unchanged, except tests that list every field of the configure response or assert a rule returns null for a pass (`SharedRulesTests`, `PlanEngineTests`); each changed test is named in the implementation notes.

## Questions
- (none) Detail wording is fixed in the tests; the tote wall's titles are the design's panel text (EP-Tote-Wall/CR-07).

## Implementation notes

**What was built**
- `ValidationMessage` (Plans.Core/Results) gains the `Pass` severity, `Status` (`CheckStatus` ok/warn/fail; when the rule doesn't set it, it follows severity: Pass → ok, Warning → warn, Error → fail), `Title`, `Detail`, `View` and `Limit` (`CheckLimit { Axis, Value, ValueText, Label }`). One `Validate()`, no second method (Req 2).
- `SharedRules.CheckCeiling` is replaced by `CheckSizeLimit(size, limit, axis, limitLabel, inputKey)`: `Y` → `CEILING_EXCEEDED`, `X` → `WIDTH_EXCEEDED` (new code, value keys `overallWidth` / `maxWidth`). At or over the limit it is a `Warning` with status `fail`; below it, or with no limit, a `Pass`. The check carries `limit` whenever a limit is given. Height messages keep today's text ("… tall, but your ceiling is …: … too tall."); width uses CR-08's pattern. `CheckReach` and `CheckTipOver` return a `Pass` instead of null; failing cases keep their text and codes.
- `ConfigureResult` gains `Checks` (everything `Validate()` returned, in order, also when blocked); `Validation` is now `Checks` without the passes. `PlanEngine` still blocks on `Error` only.
- The configure response gains `checks` (`CheckDto`, `CheckLimitDto`); `validation` is unchanged. OpenAPI document, generated client (`web/src/app/api/`) and the recorded tote wall fixtures (`web/src/testing/fixtures/`, re-recorded with `C1X_RECORD_FIXTURES=1`; the only change is the new `checks` field) are updated. `plans-api.spec.ts` (generated-client folder) gains `checks: []` on its hand-built response so the web tests compile.

**Decisions the story left open**
- **The tote wall keeps today's results until EP-Tote-Wall/CR-07.** CR-07.AC7 keeps TW-GC-04 (`invalid` with a `CEILING_EXCEEDED` error) until CR-07 ships, and AC8 here keeps every tote wall test unchanged, so `ToteWallV1` raises the ceiling as before (an error, only when over) by taking the shared size-limit check and setting `Severity = Error`, and leaves the passes out. Marked `shortcut:` in the code; CR-07 removes it. Its `checks` therefore equal its `validation` for now.
- **Title and detail are optional** on `ValidationMessage`, so the tote wall's own messages and every existing test plan keep compiling unchanged. In the API, a check with no title shows its message as the title; `detail` is null when none was given.
- **Shared rule wording** (CR-07 may override it per plan): size limit "Fits under your ceiling" / "Too tall for your ceiling" and "Fits your width" / "Too wide for your space" (the design's panel text); detail `3" to spare`, `0" over`, "No max height set" (from the limit's label). Reach "<what> in easy reach" / "<what> needs a step stool", detail "At 79 7/8", above 72"". Tip-over "Won't tip" / "Could tip over", detail "<h> tall on a <d> deep base", anchored "Anchored to the wall".
- Differences too small to show read "less than 1/16"" (over or to spare); exactly at the limit reads `0"`. A `Z` axis on the size-limit rule throws `ArgumentOutOfRangeException` (a programming error, not user input).
- `axis` serializes as `"y"` / `"x"`, like every enum in the API (lowercase).
- **`validation` keeps its two severities on the wire.** The API has its own `ValidationSeverity` (error, warning) for validation messages, so the OpenAPI document and generated client still read `"error" | "warning"` (Req 6, "exactly as today"); mapping a pass into it throws, because passes only go in `checks`.
- With no limit set, the size-limit check's title is still the passing one ("Fits under your ceiling") with the detail "No max height set", as CR-07 Req 5 and CR-08.AC1 describe it.

**Not done:** which checks the tote wall reports (CR-07), the width input (CR-08), view ids (CR-15), any page change.

**Tests that prove each AC**
- AC1: `ChecksTests.CR16_AC1_ChecksAreReturnedInThePlansOrderWithTheirStatusTitleAndDetail`, `CR16_AC1_AFailFromAWarningSeverityRuleDoesNotBlock`; `ChecksApiTests.CR16_AC1_ChecksComeBackInOrderWithCodeStatusTitleAndDetail`. Test plan: `ChecksPlan` (Plans.Core.Tests/Engine).
- AC2: `ChecksTests.CR16_AC2_ValidationIsTheChecksWithoutThePasses`; `ChecksApiTests.CR16_AC2_ValidationHoldsTheWarnAndFailButNotTheOk`.
- AC3: `ChecksTests.CR16_AC3_APlanThatReportsNoChecksHasAnEmptyList`, `CR16_AC3_APlanWithOnlyMessagesListsThemAsChecksToo`; `ChecksApiTests.CR16_AC3_APlanWithNoChecksReturnsAnEmptyList`.
- AC4: `SharedRulesTests.CR16_AC4_SizeLimitIsOkBelowTheLimitAndFailsAtOrOverItAsAWarning`, `CR16_AC4_WidthUsesItsOwnCodeAndWords`.
- AC5a: `SharedRulesTests.CR16_AC5a_TheLimitIsCarriedWhetherTheCheckPassesOrFails`; `ChecksApiTests.CR16_AC5a_ASizeLimitCheckCarriesItsLimitAndDoesNotBlock`.
- AC5: `SharedRulesTests.CR16_AC5_ReachWarnsOnlyJustOver72AndPassesAtIt`, `CR16_AC5_AnchoredUnitPassesWithANoteThatItIsAnchored`, `CR16_AC5_FreeStandingWarnsOnlyWhereItDidBefore`.
- AC6: `OpenApiTests.CR16_AC6_ChecksAreDescribedWithTheThreeStatuses`; the generated client builds (web build and web tests pass).
- AC7: `ChecksTests.CR16_AC7_PlanEngineDoesNotTreatAPassAsAnError`, `CR16_AC7_ShowcaseCheckDoesNotTreatAPassAsAnError`; `ChecksApiTests.CR16_AC7_ConfigureResponseDtoMapsAPassOnlyToTheChecks`, `CR16_AC7_ValidationMessageDtoRefusesAPass`.
- AC2 on the wire: `OpenApiTests.CR16_AC6_ChecksAreDescribedWithTheThreeStatuses` also asserts `ValidationSeverity` is still `error`, `warning`.
- AC8: every other engine, API and data test passes unchanged. Changed tests: `SharedRulesTests` (calls `CheckSizeLimit`; null-for-pass assertions now assert a `Pass`; `ST06_AC1_NoCeilingGivesNoMessage` → `ST06_AC1_NoCeilingPasses`; `ST06_AC1_TallerThanCeilingIsAnErrorNamingBothHeights` → `…IsAWarningNamingBothHeights`; `ST06_AC1_ExactlyAtCeilingIsNotAViolation` removed, replaced by AC4's at-limit `fail`; `ST06_AC2_ExactlyAtReachIsNotAViolation` replaced by `CR16_AC5_ReachWarnsOnlyJustOver72AndPassesAtIt`; `ST06_AC3_AnchoredUnitIsNeverATipRisk` replaced by `CR16_AC5_AnchoredUnitPassesWithANoteThatItIsAnchored`; `ST06_AC2_AboveReachIsAWarningShowingTheHeight` drops its `Contains("74 3/8\"")` line (the exact-message assertion below it covers it) and gains status, title and detail; `ST06_AC3_RatioExactlyAtMaxIsNotAViolation` → `…Passes`; `ST06_Negative_HugeOppositeSignsDoNotOverflowTheCeilingMessage` → `…TheMessages`), `OpenApiTests.ST08_AC8_HasTheThreePathsAndTheConfigureResponseSchema` (its full field list gains `checks`), and the `ToteWallFixtureTests` fixtures (re-recorded, not edited). `PlanEngineTests` needed no change.

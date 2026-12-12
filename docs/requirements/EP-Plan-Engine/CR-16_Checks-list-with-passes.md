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
1. **Check shape.** `{ code, status, title, detail, inputKey?, view?, limit?, values }`. `limit` is `{ axis, value, valueText, label }` (`axis` is the existing `Axis`: `Y` for a height limit, `X` for a width limit; `value` in inches; `valueText` written by the engine's length formatter in the style the plan uses for overall sizes (feet and inches once CR-13 ships), so the front end never formats a number; `label` is the limit input's own label, "Max height" or "Max width"), set by the shared size-limit rule whenever a limit is given, passing or not, and absent otherwise. It lets the page and the drawings draw the limit box or line from the checks list alone, coloured by the check's status, with no plan-specific code. `status` is `ok`, `warn` or `fail`. `title` is a short plain statement ("Fits under your ceiling"); `detail` carries the numbers ("3\" to spare", written with the engine's length formats). `inputKey` points at the input a person would change. `view` is an optional view id (text, null by default) naming a declared drawing view, because figure numbers are positional (EP-Drawings DR-D10); the views are declared under EP-Plan-Engine/CR-15. `values` is the same kind of number map `validation` messages carry today.
2. **One method, no second one.** `Validate()` returns every check, passes included: `ValidationMessage` gains a `Pass` severity plus `title` and `detail`. There is no separate `Checks()` method, so the geometry is worked out once and the two lists can't drift. The engine still blocks only on `Error`.
3. **Shared rules always answer.** The ceiling, reach and tip-over rules (ST-06) return a message every time (a `Pass` when fine) instead of null. Failing cases keep today's text and code.
4. **A rule sets its check's status; only `Error` blocks.** A check's `status` is `ok`, `warn` or `fail` and is chosen by the rule, because the design shows a build that is too tall as a red × (`fail`) while the model still draws. Severity still decides blocking: `Error` blocks generation, `Warning` and `Pass` never do; `outcome` says whether the build is blocked. Usual pairings: `Pass` → `ok`, `Warning` → `warn`, `Error` → `fail`; the fit rules (max height, max width) are the exception: severity `Warning`, status `fail`. A plan may mark a check `ok` with a note (for example, "No max height set").
5. **Blocked builds still list checks.** When a build is blocked, the checks that could be worked out are still returned (a custom tote that fails its own checks stops the rest, as today).
6. **API.** The configure response gains `checks`, the full list from `Validate()`. `validation` is the same list without the passes, exactly as today. Both are described in OpenAPI so the generated client gets the types. Lengths in `detail` are written by the engine's own formatters (Cut style today; Size style for overall sizes once CR-13 ships), so they read `3"`, never `in`.
7. Not in this story: which checks the tote wall reports (EP-Tote-Wall/CR-07), the view ids (CR-15), any `web/` change.

## Assumptions
- EP-Plan-Engine is released and its tests pass.
- The shared rules already return `ValidationMessage` data and never throw (PE-D14).

## Acceptance criteria
1. **CR-16.AC1** Given a test plan whose checks are one `ok`, one `warn` and one `fail`, when it is configured, then `checks` returns all three in the order the plan gave them, each with its code, status, title and detail.
2. **CR-16.AC2** Given the same test plan, then `validation` holds exactly one warning and one error, with the codes and messages of the `warn` and `fail` checks, and no entry for the `ok` check.
3. **CR-16.AC3** Given a plan that declares no checks, when it is configured, then `checks` is an empty list and the response is otherwise identical to before.
4. **CR-16.AC4** Given the shared size-limit rule with limit 100, and a size of 90, 99.75, 100, 100.25 and a case with no limit set, then it returns `ok` ("10\" to spare"), `ok` ("1/4\" to spare"), `fail`, `fail` and `ok` ("No max height set"), in that order. Each `fail` has severity `Warning`, code `CEILING_EXCEEDED` for height or `WIDTH_EXCEEDED` for width, and names how far the size is at or over the limit ("0\" over" at 100). Nothing in this rule is an error, and none of them blocks.
5. **CR-16.AC5a** Given the shared size-limit rule with a limit of 100 on `Y`, then the check carries `limit { axis: Y, value: 100, valueText: "100\"", label: "Max height" }` (`8' 4"` instead if CR-13 has shipped) whether it passes or fails; with no limit set, the check has no `limit`. Given the same on `X` with label "Max width", the axis is `X` and the label is that one.
5. **CR-16.AC5** Given the same for the reach rule at and just over 72 in, and the tip-over rule free-standing and anchored, then `warn` appears only where today's warnings appear, and the anchored tip-over check is `ok` with a note that the rack is anchored.
6. **CR-16.AC6** Given the OpenAPI document, then `checks` is described with the three statuses, and the generated client builds with the new type.
7. **CR-16.AC7** Given the new `Pass` severity, then none of the places that read `ValidationSeverity` treat it as a warning or error: the engine's error check that stops generation (`PlanEngine`), the API's mapping to the response (`ConfigureResponseDto`), and the showcase check that fails on errors (`ShowcaseCheck`). A passing-only plan generates and is `ok`; a test for each place names it.
8. **CR-16.AC8** Every existing engine and API test passes unchanged, except tests that list every field of the configure response or assert a rule returns null for a pass (`SharedRulesTests`, `PlanEngineTests`); each changed test is named in the implementation notes.

## Questions
- (none) Detail wording is fixed in the tests; the tote wall's titles are the design's panel text (EP-Tote-Wall/CR-07).

## Implementation notes
(filled in by the build agent)

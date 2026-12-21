# CR-27: Plan content for the plan and build pages

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-05, ST-08, CR-21) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Size | M |
| Depends on | CR-21 (step text), CR-22 (part letters) |
| Design refs | `docs/design/revised/Plan.dc.html` (At a glance, How it goes together, Tools, Finishing, Questions) and `Build.dc.html` (Before you start, Tools); release plan items 11, 13, 14, 17; 0.6.0 dev review (2026-12-16: `use` on each tool) |

## Intent
To have each plan supply the written content the plan and build pages show in draft in 0.5.0 (glance facts such as people needed, a short name, a sentence per lettered part, tools with a cheaper way, finishing notes and common questions), so those sections go live by themselves with real words, because the page must never hold a plan's wording.

## What changes
- **ST-05**'s plan contract gains optional content members. A plan that leaves one out sends nothing for it, and its section stays hidden in production (SS-D18).
- **ST-08**'s plan detail gains `shortName`, `tools`, `finishing` and `questions`; the configure response gains `glance` and `assembly`, which can depend on the inputs.

## Definition of done
This change is complete when the tote wall supplies all of this content, the plan and build pages' draft sections for it show the tote wall's own words on UAT without a "Sample" tag, and the OpenAPI document and client describe the new fields.

## Verified when
1. The tote wall plan page on UAT shows its own glance cells, assembly sentences, tools, finishing and questions, with no "Sample" tags in those sections.
2. Switching to "On the wall" changes the glance's People note if the plan says it does.

## Requirements
1. **Short name.** `shortName` ("tote wall"): the words the page uses in "Size your {short name}".
2. **Glance facts** (configure response, may depend on inputs): `glance`, a list of `{ key, value, note? }`. Keys the page knows: `people`, `time`, `skill`, `holds`; a fact with the same key as a plan-detail field replaces it on the page. `note` is a short line ("New skill: ripping rails to width"). The plan also marks which summary items show in the glance's Holds cell.
3. **Assembly notes** (configure response): `assembly`, a list of `{ letters, text }`, one plain sentence per lettered part or group of parts, in build order. Every letter in the parts appears in exactly one entry; a test checks it.
4. **Tools** (plan detail): a list of `{ name, use, needed, cheaper? }`. `use` is a short phrase on what the tool does in this build ("Rip the rails", "Drive the stud screws"), so the page says why it's on the list; `needed` is `required` or `helpful`; `cheaper` is one sentence on a cheaper way or a tool to borrow ("A circular saw and a straight board work instead of a table saw.").
5. **Finishing** (plan detail): a short list of `{ title, text }`.
6. **Questions** (plan detail): a list of `{ question, answer }`, plain text, at most eight.
7. **Tote wall content.** Written for the tote wall from its design (`docs/requirements/EP-Tote-Wall/decisions.md`) and the revised board; Robert's wording on the board is the starting point and is kept unless the build gives a reason to change it. No family or personal story in any of it.
8. **API.** OpenAPI and the generated client describe the new fields.
9. Not in this change: the pages (they read these fields already as drafts: EP-Plan-Page CR-10 and CR-13, EP-Builds-and-Guide ST-01), story stick marks (CR-28), any content for paid plans (each plan epic writes its own).

## Acceptance criteria
1. **CR-27.AC1** Given the tote wall's plan detail, then `shortName`, `tools`, `finishing` and `questions` are present and non-empty, and every tool has a non-empty `use`.
2. **CR-27.AC2** Given TW-GC-01, then `glance` has a `people` fact and `assembly` covers every part letter exactly once.
3. **CR-27.AC3** Given a plan with none of the content members, then none of these fields is sent and its tests pass.
4. **CR-27.AC4** Given the committed OpenAPI document, then it describes the new fields and the generated client compiles.

## Questions
(none)

## Implementation notes
The plan detail sends the short name, tool list, finishing notes and questions. Successful configurations send the glance facts and the assembly notes for the parts in that build. The API omits unused content. Plan registration limits questions to eight.

The tote wall keeps two people for standing the frames in either mounting mode, as the build steps specify. The People note points to that step and mentions fastening on the wall-mounted build. Assembly uses the same part-number-to-letter map as the engine. It groups stringers and brace lengths, and omits groups whose parts are absent. The tote count is marked for Holds. Pages use marked values first and fall back to the existing count selection for older responses.

Robert approved wiring the size heading and Holds selection and refreshing the browser fixtures in #285. Existing sections consume the generated types. The separate Cost and exploded-view samples remain under their existing draft rules. The tote wall copy follows the revised board, with wording adjusted where rail fit, mounting or stock options affect the build.

| AC | Proof |
| --- | --- |
| CR-27.AC1 | CR27_AC1_ToteWallDetailSuppliesItsOwnContent and the Playwright plan and build content checks |
| CR-27.AC2 | CR27_AC2_AssemblyCoversEachPartLetterOnceAndPeopleMatchesMounting, using TW-GC-01, TW-GC-13 and TW-GC-17 |
| CR-27.AC3 | CR27_AC3_APlanWithoutContentOmitsTheFields, using the test shelf |
| CR-27.AC4 | CR27_AC4_OpenApiDescribesOptionalPlanContent, API client regeneration and the Angular build |

The deployed UAT check follows the release merge.

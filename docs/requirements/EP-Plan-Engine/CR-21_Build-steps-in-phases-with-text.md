# CR-21: Build steps in phases, with words

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, ST-05, ST-08) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Depends on | none |
| Design refs | C1X plan writing guide §4 (phases, step size, step record); revised design, Watch it build and the step player; concept tote wall steps (`review/lib/c1x-wall-v2.js`) |

## Intent
To have every plan describe its build as short, one-action steps grouped into phases, each with the words a builder reads, so the site can play the build step by step and later walk someone through it in the garage, because today a plan has only four broad steps with a title each, and the approved Home page plays the build one action at a time.

## What changes
- **ST-03** defined a step as a number, a title and the part numbers and hardware it uses. A step now also has a **phase**, a **caption**, optional **check** and **caution** lines, a **people** count, and parts it **works on** without installing them.
- **ST-05** let a plan return any steps. A plan's steps are now checked by shared rules (below) when the plan is registered and in its tests.
- **ST-08**'s configure response carries the new step fields.

## Already built, kept as is
`AssemblyStep` (number, `TitleKey`, title, part numbers, hardware codes) and `Part.Step` stay; the new fields are added to that same record, not a new step type. The tote wall's four steps keep working untouched until EP-Tote-Wall CR-09 replaces them.

## Definition of done
This change is complete when a plan can describe its build as steps in named phases, each with a caption and the optional check, caution, people and worked-on parts, the configure response carries them, and a plan whose steps break the shared rules fails its tests.

## Verified when
1. A test plan with steps in three phases returns every new field in its configure response, in order.
2. A test plan with a step missing its caption, or a phase that comes back after another phase started, fails the shared step check with a clear message.
3. The tote wall's configure response still passes every existing golden case, and its four steps pass the shared step check.

## Requirements
1. **Phase.** Every step names its phase: a short title in sentence case, 1 to 3 words ("Cut", "Frames", "Rails"). Steps of one phase are consecutive; a phase never comes back after another one starts. The plan writing guide's six phases are guidance for plan authors, not a fixed list.
2. **Caption.** Every step has a caption: 1 to 3 sentences, plain ASCII text (PE-D5), built from the build's own numbers in the Cut style (PE-D23), at most 300 characters. The title stays as today: verb first, 2 to 5 words, sentence case.
3. **Check and caution.** A step may have one **check** (a quick test the builder can do now, with what passing looks like) and one **caution** (a safety line). Each is one or two sentences, at most 200 characters. No separate checks list is added; these live in the step.
4. **People.** A step says how many people it needs, 1 or 2. Default 1.
5. **Parts added and parts worked on.** A part's existing step number (ST-03, `Part.Step`) still says which step installs it, and the step's part numbers still list them. A step may also list part ids it **works on** without installing them (a cut, a mark, a test fit before install), so a viewer can highlight them. Every part id listed must exist in the result.
6. **Counts and sample.** Not in this change: a page counts a step's parts itself, and the paid-plan sample step comes with 0.7.
7. **Shared step check.** One rule set, run in each plan's tests (and at registration for the fixed parts): steps numbered 1 … n without gaps; every installed part's step exists; every step has a phase, title and caption within the limits above; phases consecutive; people is 1 or 2; worked-on ids exist. A plan that breaks a rule fails its tests with a message naming the step.
8. **Total steps.** No upper limit. The writing guide's target (about 12 to 16 steps for a simple build) is guidance for authors.
9. **API.** Steps in the configure response gain `phase`, `caption`, `check` (optional), `caution` (optional), `people`, and `worksOn` (part ids). For a plan that hasn't declared phases and captions yet (requirement 10), `phase` and `caption` are absent and `people` is 1, so the generated client types them as optional. The OpenAPI document and the generated client follow. Nothing else in the response changes.
10. **Opt-in, like part letters (CR-22).** The shared step check runs for a plan once it declares phases and captions; until then its steps carry none of the new fields. The tote wall declares them in EP-Tote-Wall CR-09.
11. Not in this story: a camera angle per step, exploded-view offsets, tools per step, dimensions drawn in a step, right/wrong panels, and step text edited outside the code (release plan item 12's camera and exploded parts come with the 0.6 exploded view and step player); withholding step text from an unpaid visitor (0.7).

## Assumptions
- Step text is written in each plan's generator, in code, so it regenerates identically for a given build (foundational decision 2). An agent drafts it and Robert edits it in the plan's change request.
- Part ids are stable across resizes (TW-D21 shows the pattern every plan follows).

## Acceptance criteria
1. **CR-21.AC1** Given a test plan with steps in phases "Cut", "Frames", "Rails", when configured, then each step in the response has its phase, title, caption, people, and `worksOn`, in step order.
2. **CR-21.AC2** Given a step that works on 10 parts, then `worksOn` lists their 10 ids.
3. **CR-21.AC3** Given a test plan whose phases run "Cut", "Frames", "Cut", then the shared step check fails, naming the step where "Cut" returns.
4. **CR-21.AC4** Given a step with an empty caption, a caption over 300 characters, or a check over 200 characters, then the shared step check fails, naming the step and the field.
5. **CR-21.AC5** Given the tote wall before EP-Tote-Wall CR-09, then its steps are unchanged and the shared step check isn't run on it.
6. **CR-21.AC6** Given a step that lists a part id that isn't in the result, then the shared step check fails, naming the id.
7. **CR-21.AC7** Given a configure call that returns errors (PE-D14), then the response has no steps, as today.
8. **CR-21.AC8** Given the committed OpenAPI document, then it describes the new step fields and the generated client compiles.

## Questions
- Limits: 300 characters for a caption and 200 for a check or caution. Proposed from the writing guide (1 to 3 sentences under 25 words each); change them if you want shorter.
- Release plan item 12 put a camera angle per step, exploded-view offsets and the free sample step in 0.5. This change leaves them out: nothing in 0.5 uses them (Watch it build keeps the camera still), the exploded view and step player come in 0.6 and the sample step in 0.7. Proposed: they join those releases' stories. Say if you want them in 0.5 anyway.
- Field name: a step's `check` sits beside the result's `checks` list (CR-16), which is a different thing. Proposed: keep `check`, as the writing guide calls it; the alternative is `verify`.

## Implementation notes
(filled in by the build agent)

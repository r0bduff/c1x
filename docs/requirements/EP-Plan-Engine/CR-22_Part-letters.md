# CR-22: Every part a builder makes has a letter

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request (→ ST-03, ST-05) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Depends on | none |
| Design refs | PE-D7; C1X plan writing guide §3 "Part letters" (Robert's rule, 2026-12-14); design system, part letter pill and part letter text |

## Intent
To give every kind of part a builder cuts a single letter (A, B, C) and a plain name, the same everywhere it appears, so the builder can pencil it on each piece as they cut it and find it again in the steps and the 3D view, because Robert's rule is that builders see simple letters, never codes like U-01 or S-01.

## What changes
- **PE-D7** gave each distinct part a part number (`U-01`, `R-01`) and showed it to the builder. Part numbers stay, but only inside the engine, tests and golden cases. Each cut part also gets a **letter**, which is what every page shows.
- **ST-03**: a part gains a letter. **ST-05**: a plan declares its letters, and shared rules check them.

## Already built, kept as is
`Part.PartNumber` and the rules that number identical parts (PE-D7), and every golden case that uses part numbers, stay. A letter is a new property on the same `Part` record and a new declaration on the plan; nothing that reads part numbers changes.

## Definition of done
This change is complete when every cut part in a configure response carries a letter its plan assigned, identical parts share one letter, a part keeps its letter at every size, and a plan whose letters break the rules fails its tests.

## Verified when
1. A test plan's configure response gives each cut part its declared letter, and reference parts (a tote, a drill) none.
2. Resizing the test plan changes counts and lengths but no part's letter.
3. A test plan that uses I or O, gives two letters to one part number, or leaves a cut part without a letter fails the shared letter check.

## Requirements
1. **Who gets one.** Every part with role `cut` gets a letter. Reference parts (role `reference`: totes, drills, the things a plan is built around) get none.
2. **What a letter is.** One capital letter, A to Z, skipping I and O (they read as 1 and 0). After Z, two letters: AA, AB, … (still skipping I and O).
3. **Assigned by the plan, not computed.** Each plan declares which letter goes with which part number. The plan writing guide's rule for choosing them: in the order the builder first cuts them, so A is the first part made. Letters never depend on the build's size or options, so pencil marks on cut boards stay right when someone changes the plan.
4. **One letter per part number.** Identical parts (one part number, PE-D7) share one letter. Two part numbers that never appear in the same build (for example a ripped rail and a whole-board rail, chosen by an option) may share a letter; the plan says so and the shared rule allows it only when the two can't both appear.
5. **A name with each letter.** The letter goes with the part's plain name as the plan gives it ("A Upright", "B Rail"); the name rules are the existing ones.
6. **Gaps are fine.** When an option leaves a part out of a build, its letter is simply missing from that build; other parts keep theirs.
7. **Shared letter check.** Run in each plan's tests: every cut part has a letter; no I or O; no letter on a reference part; one part number never has two letters; two part numbers share a letter only when declared exclusive (requirement 4), and a test build where both appear fails. The check runs for a plan once it declares letters; until then the plan's parts carry no letter. The tote wall declares its letters in EP-Tote-Wall CR-10, and every later plan declares them from its first story.
8. **API.** Parts in the configure response gain `letter` (string, absent for reference parts). The OpenAPI document and the generated client follow. Part numbers stay in the response for tests and support.
9. Not in this story: the tote wall's letters (EP-Tote-Wall CR-10), and where the front end shows letters (cut list, steps, 3D labels).

## Assumptions
- Part numbers keep their current rules (PE-D7); golden cases keep using them.
- A plan's set of part numbers is known from its code, so its letters can be declared once.

## Acceptance criteria
1. **CR-22.AC1** Given a test plan declaring U-01 → A and R-01 → B, when configured, then every U-01 part has letter A, every R-01 part has letter B, and its reference parts have no letter.
2. **CR-22.AC2** Given the same plan at its smallest and largest sizes, then no part's letter differs between them.
3. **CR-22.AC3** Given a plan that declares a letter I or O, then the shared letter check fails, naming the letter.
4. **CR-22.AC4** Given a plan with a cut part whose part number has no letter, then the shared letter check fails, naming the part number.
5. **CR-22.AC5** Given two part numbers declared exclusive and sharing letter B, and a test build where both appear, then the shared letter check fails.
6. **CR-22.AC6** Given the 25th distinct letter a plan needs (after A to Z without I and O, which is 24 letters), then it is AA.
7. **CR-22.AC7** Given the committed OpenAPI document, then parts describe an optional `letter` and the generated client compiles.

## Questions
- None for the engine. The tote wall's letters are a question in EP-Tote-Wall CR-10.

## Implementation notes
(filled in by the build agent)

# CR-11: Size panel to the revised design

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Change request (→ ST-02, ST-08) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | M |
| Depends on | EP-Site-Shell CR-13 (draft sections, for common sizes and fixes until EP-Plan-Engine CR-26 lands); EP-Plan-Engine CR-34 (catalogue facts) |
| Design refs | `docs/design/revised/Plan.dc.html` and `PlanPhone.dc.html`, section "Size your wall"; design system: Segmented, Stepper, check rows; PP-D13, PP-D14, PP-D15, SS-D18; release plan items 19 and 20 |

## Intent
To turn the settings card into the revised design's size panel, with common sizes to start from and the plan's warnings shown where the user is choosing, so the user can pick a sensible size in one tap and fix a problem the moment it appears, because Robert dropped the separate Checks section and wants warnings in the size panel instead.

## What changes
- **ST-02** built the settings from the plan's inputs, with errors under their input. It becomes the board's "Size your …" panel: the same controls, plus a common sizes row at the top and the plan's warnings at the bottom. Choice inputs with two to four options draw as the design system's Segmented control (Mounting: "Free-standing, braced" / "Screwed to the wall"); longer lists stay a select.
- **ST-08** draws the limit box in the model for max height and width. Unchanged; the matching warnings now also show in the panel.
- One merged item: release plan items 19 (warnings in the size panel) and 20 (common sizes) are one panel and one card.

## Already built, kept as is
Every control, its limits, steps, notices and errors (ST-02); typed fractions (EP-Plan-Engine CR-18); "More options" groups (CR-19); "+ Set a max" for optional limits (ST-08); the address update on every change (ST-04).

## Definition of done
This change is complete when the size panel matches the board at phone and desktop size, a common size sets only the inputs it names, and every warning or failure the server reports shows in the panel with its fix when the server gives one.

## Verified when
1. On UAT, the tote wall's size panel matches the board; pressing "Closet" sets 3 bays and 4 rows and leaves the gap, tote and mounting as they were.
2. Setting a max height below the build shows the max-height warning in the panel and the red limit box in the model, and the build still shows (warning only).
3. On production, the panel shows the plan's warnings as soon as this card ships; the common sizes row and fix buttons show once the server sends them.

## Requirements
1. **Heading.** "Size your build", or "Size your {short name}" when the plan gives a short name (EP-Plan-Engine CR-27; not a draft: the generic heading is right until then).
2. **Common sizes.** A row headed "Start from a common size" with one pill per entry in the plan detail's `commonSizes` (EP-Plan-Engine CR-26: a list of `{ name, label, inputs }`), showing the name and the label (e.g. "Closet", "3 x 4, 12 totes"). Pressing one sets only the inputs it lists, keeps every other value, and updates the model and the address as any change does. The entry whose inputs all match the current values shows as pressed. A draft section until `commonSizes` exists, with the board's four tote wall sizes as its sample.
3. **Warnings in the panel.** At the bottom of the panel, every check in the response's `checks` (EP-Plan-Engine CR-16) whose status is `warn` or `fail`, in the order sent, each as the board's row: the status icon with its spoken label, the title, the detail. Passed checks aren't shown (no Checks section, PP-D14). With no warnings, nothing shows and no space is left.
4. **Fixes.** When a check carries a `fix` (CR-26: `{ text, label, inputs }`), its row adds the fix sentence and a small pill with the label; pressing it sets those inputs like a common size does. Without `fix`, the row has no sentence and no button. No fix is worked out in the front end. "Fit to my space" isn't built (SS-D19).
5. **Errors stay where they are.** A failing input still shows its error under the input (ST-02), not in the warnings list.
6. **Segmented choices.** A choice input with two to four options draws as Segmented (design system: track `--paper-tint`, segments 44 px tall, selected `--paper` with `--orange-ink` text, `aria-pressed`). Five or more options, or a choice with a custom value (the tote), stay as built.
7. **Catalogue facts for any plan (#213).** The line under a catalogue choice comes from the response's `reference.choices` for that input (EP-Plan-Engine CR-34): its facts as "label text" pairs on one line, then its `note` as a hint line. `catalog-facts.ts`, the one settings piece that knows a tote's fields, is replaced by this and added to the plan-words scan. No entry (a custom size) shows nothing, as today. A collapsed group's "More options" button carries the group's title in its accessible name, so two collapsed groups don't read the same. Until CR-34 lands, the built tote facts stay as they are.
8. **Generic.** No plan's input keys, names, sizes or messages in the front end; the tote wall's sizes appear only in the sample file.
9. **Phones first.** At 375 × 812 the common size pills wrap two to a row, each at least 44 px tall; the warnings list reads top to bottom under the controls. Checked at 1280 × 800 too.
10. Not in this change: "Fit to my space" (after 1.0), the info popovers on the board (the built help line stays), the shopping list (CR-12).

## Assumptions
- EP-Plan-Engine CR-16 (checks list) is merged; EP-Plan-Engine CR-26 lands in 0.5.0.
- Golden cases TW-GC-01, 03 and 04 still describe the default, over-the-max-height and over-the-max-width builds.

## Acceptance criteria
1. **CR-11.AC1** Given UAT and no `commonSizes` in the plan detail, when the plan page opens, then the sample common sizes show with a "Sample" tag; given production, no common sizes row shows.
2. **CR-11.AC2** Given a plan detail with `commonSizes`, when the visitor presses one, then exactly its inputs change, every other input keeps its value, and the address holds the new values.
3. **CR-11.AC3** Given TW-GC-03 (over the max height), then the panel shows the response's failing check with its title and detail, and the model still shows the build with its limit box.
4. **CR-11.AC4** Given TW-GC-01 (no warnings), then the panel shows no warnings list and no empty space for one.
5. **CR-11.AC5** Given a check with a `fix`, when the visitor presses its pill, then the fix's inputs are set and the page re-configures; given a check without one, no pill shows.
6. **CR-11.AC6** Given the Mounting input, then it draws as a Segmented control with two segments, the current one pressed, at 375 × 812 and 1280 × 800.
7. **CR-11.AC7** Given an input that fails validation, then its error shows under the input and not in the warnings list.
8. **CR-11.AC8** Given TW-GC-01 with CR-34's `reference.choices`, then the line under the tote choice reads the three facts and "Measured from a real tote" from the response, `catalog-facts.ts` no longer exists, and the plan-words scan covers the settings folder; given a custom tote size, no facts line shows.

## Questions
(none)

## Implementation notes
**What was built**
- `web/src/app/settings/plan-settings.*`: the panel is now "Size your build" (`SETTINGS_HEADING`; the shopping list's "Fix the problem under …" line follows it). At the top, a "Start from a common size" row of pills from the plan detail's `commonSizes` (inside the shared draft section, so UAT draws the sample with a "Sample" tag while the plan sends none, and production draws nothing). Pressing one, or a check's fix pill, calls `apply(inputs)`: it sets only the inputs listed, keeps every other value and drops inputs the plan now hides. A pill shows pressed when every input it lists matches the current values (default counted when a value is unset). At the bottom, every check in the latest answer that isn't `ok`, in the order sent: icon, spoken "Warning: " label, title, detail, and the fix sentence plus pill when the check has a `fix`. No warnings: no list and no space.
- Choice inputs with two to four options draw as Segmented (`aria-pressed` buttons, 44 px); five or more keep the pills. Catalogue and custom-value inputs are unchanged.
- Catalogue facts come from `reference.choices[input key]` (the "label text" pairs on one line, drawn through `app-length`, then the note as a hint). `catalog-facts.ts` is deleted; the settings folder is now in the plan-words scan.
- A collapsed group's button reads "More options, <group>" to assistive tech (visible text unchanged).
- `web/src/app/drafts/samples/common-sizes.ts`: the board's four tote wall sizes, the only place they appear in the front end. `plan.html` passes `answer().checks` to the panel. `api/models.ts` names `CommonSize`.

**Decisions the story left open**
- The generated client already carries `commonSizes`, `fix` and `reference.choices` (CR-26 and CR-34 are merged), so only the sample for an empty `commonSizes` is a draft; the rest is live in every environment.
- Warnings read the latest answer's checks, not the last good model's, so they follow what the inputs say now. An invalid answer carries no checks, so its errors show under their inputs (AC7) and no warnings list shows.
- The heading is the generic "Size your build" (no `shortName` in the plan detail yet, CR-27).
- Failing and warning rows both say "Warning: " to a screen reader, as the board does; the red × versus orange ! carries the difference by shape and colour.
- `scripts/viewer-generic.test.mjs` PP_ST02_AC2 now strips the panel's own heading before matching words, because "Size" is also a tote wall group name.

**Not done, and why**
- AC4 names TW-GC-01 as "no warnings", but TW-GC-01's recorded checks include `REACH_HIGH` (warn). I did not change the requirement; the test for AC4 uses the default answer with every check set to `ok`, and the default build correctly shows its one reach warning. Robert may want the AC wording corrected.
- "Fit to my space", the info popovers and the shopping list are out of scope (req 10).
- Manual check on UAT (Verified when 1 to 3) is Robert's.

**Tests that prove each AC**
- AC1: `plan-settings.spec.ts` "CR11_AC1 …" (UAT sample with tag, production nothing); `e2e/size-panel.spec.ts` "CR11_AC1 …".
- AC2: "CR11_AC2 …" (exactly its inputs change, pressed state); e2e "CR11_AC2 CR11_AC9 …" (Closet leaves the gap alone, address too).
- AC3: "CR11_AC3 …" (title, detail, order, after the controls); e2e "CR11_AC3 CR11_AC5 …". The model and limit box still show: `plan.spec.ts` ST08 tests, unchanged.
- AC4: "CR11_AC4 …" and e2e "CR11_AC4 …".
- AC5: "CR11_AC5 …" and e2e "CR11_AC3 CR11_AC5 …" (pill sets rows, panel re-configures).
- AC6: "CR11_AC6 …" (two segments, pressed, five options stay pills); e2e "CR11_AC6 …" at both sizes.
- AC7: "CR11_AC7 …".
- AC8: "CR11_AC8 …" and e2e "CR11_AC8 …"; `scripts/viewer-generic.test.mjs` "PP_ST02_AC2 …" covers the whole settings folder and that `catalog-facts.ts` is gone.
- Req 9: e2e "CR11_AC2 CR11_AC9 …" (two to a row at 375, pills 44 px or taller, no sideways scroll); screenshots `test-results/shots/{phone,desktop}-size-panel-{common-sizes,sample,warnings,segmented}.png`.

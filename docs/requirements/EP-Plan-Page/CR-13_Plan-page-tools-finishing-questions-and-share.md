# CR-13: Plan page: tools, ready to build, finishing, questions, more plans, share and PDF

| Field | Value |
|---|---|
| Epic | EP-Plan-Page |
| Type | Change request (→ ST-01, ST-06, CR-09) |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.5.0 |
| Size | M |
| Depends on | EP-Site-Shell CR-13 (draft sections); CR-10 (the "Start building →" rule) |
| Design refs | `docs/design/revised/Plan.dc.html` and `PlanPhone.dc.html`, from "Get this sized plan as a PDF" to the end of the page; design system; release plan items 13, 14, 17, 35 (PDF section only), 47 (share) |

## Intent
To finish the plan page below the shopping list as the board draws it (the PDF and email box, Tools, Ready to build, Finishing, Questions, More plans and Share this build), so the 0.5.0 plan page is the whole wireframed page, with each section filled from the server when its data exists and shown as a UAT-only sample until then, because Robert wants the wireframed site built first and wired up later.

## What changes
- **ST-01** built the page frame and **CR-09** removed the "coming soon" outlines. These sections are new, placed after the shopping list (EP-Plan-Page CR-12) in the board's order.

## Definition of done
This change is complete when the plan page on UAT shows every section listed here in the board's layout at phone and desktop size, the share section and More plans work with live data, and in production only the live sections show.

## Verified when
1. On UAT, the tote wall page shows each section, with "Sample" tags on Tools, Finishing, Questions and the PDF box, and none on Ready to build, More plans or Share this build.
2. On the live site, Tools, Finishing, Questions and the PDF box don't show; Share this build and More plans do.
3. Copying the share link and opening it in a new tab gives the same build.

## Requirements
1. **Get this sized plan as a PDF.** The board's box: "Get this sized plan as a PDF", its lead line, "Download the PDF", and "Or email it to me" with an email field and "Email it". An action draft (SS-D18): on UAT it shows with a "Sample" tag and its buttons show "Coming in a later release" when pressed (no request is sent); in production it isn't drawn. EP-Builds-and-Guide's PDF card (0.7.0) and the email sender wire it and remove the flag.
2. **Tools.** Heading "Tools", the lead "What the build calls for, and the cheaper way to do each job if you don't own the bigger tool.", then one row per tool from the plan detail's `tools` (EP-Plan-Engine CR-27): name, what it's for, "Required" or "Helpful", and "Cheaper:" with its sentence when present. A display draft until `tools` exists; the sample is the board's tote wall list.
3. **Ready to build.** The board's card: "Ready to build", its sentence, and "Start building →", following CR-10's rule for when that link shows. When the link doesn't show, the card doesn't either.
4. **Finishing.** Heading and one paragraph per entry of the plan detail's `finishing` (CR-27). A display draft until then; the sample is the board's three tote wall lines.
5. **Questions.** Heading and one disclosure (button with `aria-expanded`) per entry of `questions` (CR-27): the question opens its answer, "+" turns to "−". A display draft until then.
6. **More plans.** Up to three other live plans from the plans list (EP-Plan-Engine CR-24), in the list's order, skipping this plan: each card shows "Paid plan" and its price when it has one, the name, the plan's one-line description and "See the plan →". No plan names or wording are written in the front end. Hidden when there are no other plans.
7. **Share this build.** The board puts the share panel in the page as a section near the end, not only as a dialog. Reuse ST-06's share component (`web/src/app/share/`) as is, drawn inline: the heading becomes "Share this build", and its sentence, address, Copy link and Web Share button behave exactly as ST-06 says (the Web Share button reads "Share to an app…"). The top row's "Share link" (CR-10) keeps opening ST-06's dialog on phones and scrolls to this section on desktop. No second copy of the copy or share code.
8. **Phones first.** Checked at 375 × 812 with touch and 1280 × 800.
9. Not in this change: a working PDF or email (0.7.0), Save (after 1.0), plan content (CR-27), paid states (CR-14).

## Assumptions
- CR-24's plans list gives each plan's name, one-line description and price, and only live plans.

## Acceptance criteria
1. **CR-13.AC1** Given UAT and no `tools`, `finishing` or `questions` in the plan detail, then those three sections show their samples with a "Sample" tag; given production, they aren't drawn.
2. **CR-13.AC2** Given a plan detail with `tools`, then one row per tool shows, with "Cheaper:" only for tools that have one, and no "Sample" tag.
3. **CR-13.AC3** Given UAT, when the visitor presses "Download the PDF" or "Email it", then no request is sent and the button says "Coming in a later release"; given production, the box isn't drawn.
4. **CR-13.AC4** Given the plans list holds this plan and two others, then More plans shows the two others with their names, descriptions and prices as sent.
5. **CR-13.AC5** Given any build, when the visitor presses "Copy link" in Share this build, then the clipboard holds the page's current address and "Copied" is announced, using ST-06's component (no new copy code).
6. **CR-13.AC6** Given a question, when the visitor presses it, then its answer shows and the button reports `aria-expanded="true"`.
7. **CR-13.AC7** Given 375 × 812, then every section stacks in the board's phone order with nothing wider than the screen.

## Questions
(none)

## Implementation notes
**Built** (front end, `web/`)
- `pages/plan/plan-tail.*` (`PlanTail`) draws everything below the shopping list, in the board's order: the PDF box, Tools, Ready to build, Finishing, Questions, More plans, Share this build. The plan page shows it once there is a model. It names no plan.
- Tools, Finishing and Questions use `app-draft-section` (SS-D18): the plan detail's `tools`, `finishing`, `questions` when they have entries, otherwise UAT-only samples with a "Sample" tag (`drafts/samples/tools.ts`, `finishing.ts`, `questions.ts`, each with the hand-made shape CR-27 names). The PDF box is a sample-only draft (UAT only). Pressing "Download the PDF" or "Email it" only changes that button's words to "Coming in a later release"; no request is sent.
- Ready to build shows only when the top row's "Start building →" does (`showBuild`, CR-10), with the same address query.
- More plans reads the shared plans list: up to three other `live` plans, list order, skipping this one; "Paid plan" and the price only when the plan has a price; link text "See the plan →", described by the plan's name.
- Share this build is ST-06's `ShareLink`, now with an `inline` input that draws the same panel as a section (id `share-build`) instead of a button and dialog. The address shown and copied is the page's current address. In both modes the heading now reads "Share this build" and the Web Share button "Share to an app…" (the board's words). The top row's "Share link" still opens the dialog on a phone; at 900 px and up, when the page has the section, it scrolls to it and focuses it.

**Decisions the CR left open**
- CR-13 asks for each tool's "what it's for", but CR-27's `tools` is `{ name, needed, cheaper? }` with no such field. The front end reads an optional `use`; the sample has it. A live tool without `use` shows no line. Robert/CR-27 may want to add the field.
- CR-27's `finishing` entries are `{ title, text }`: each is one paragraph, title in bold.
- The "Required" / "Helpful" label shows beside the tool's name (CR-13 asks for it; the board has none).
- More plans cards have no 3D picture (the board's cards do): the requirement lists none and each picture would cost a configure call per plan.
- The existing ST-06 browser tests for the dialog now run on the phone project only, because on a desktop the button scrolls instead; the desktop behaviour is tested in `e2e/plan-tail.spec.ts`.

**Tests that prove each AC**
- AC1: `plan.spec.ts` `CR13_AC1 UAT…` and `CR13_AC1 production…`; `e2e/plan-tail.spec.ts` `CR13_AC1 in production…`.
- AC2: `plan.spec.ts` `CR13_AC2 … (production)` and `(UAT)`.
- AC3: `plan.spec.ts` `CR13_AC3…`; `e2e/plan-tail.spec.ts` `CR13_AC3…` (no request); production: `CR13_AC1 production…`.
- AC4: `plan.spec.ts` `CR13_AC4…` (two tests: the cards, and none when no other live plan).
- AC5: `plan.spec.ts` `CR13_AC5…`; `e2e/plan-tail.spec.ts` `CR13_AC5…` (copies the address, a new tab opens the same build: Verified when 3).
- AC6: `plan.spec.ts` `CR13_AC6…`; `e2e/plan-tail.spec.ts` `CR13_AC6…`.
- AC7: `e2e/plan-tail.spec.ts` `CR13_AC7…` at 375 × 812 and 1280 × 800 (order, nothing sideways, 44 px targets, Sample tags only on the drafts); screenshots `test-results/shots/<size>-plan-tail.png`.
- Req 7: `plan.spec.ts` `CR13_Req7…`; `e2e/plan-tail.spec.ts` `CR13_Req7…` (address follows the settings; Share link dialog on a phone, scroll on a desktop).
- Verified when 1 and 2 on UAT and live: manual (Robert).

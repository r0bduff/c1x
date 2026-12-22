---
name: record-decision
description: "Step: when an agent hits a genuine fork (README agent rule 4: a contradiction, a missing requirement that changes data, URLs, money or security, a technical blocker, or checks red after three fixes), ask it on the card with the question label and stop. Once Robert answers, record real decisions in the epic's decisions.md (or an ADR) through update-requirements."
---

Step skill. If not already read this run, read `docs/story-stick/rules.md` and `docs/story-stick/plain-language.md`.

Arguments: $ARGUMENTS — the card number and the question.

## Verdict

`QUESTION: ASKED #<n> | RECORDED <decision id> in <file>`

## When to use it

Only at a genuine fork, the list in README agent rule 4 (Robert, 2026-12-22):
- **Contradiction:** two requirements can't both be true (in the story, or against another card,
  a decision or a golden case), so no build satisfies both.
- **Missing requirement:** the build needs a fact nothing gives, and a wrong guess changes data,
  URLs, money or security.
- **Technical blocker:** it can't be built as written in this codebase.
- **Checks still red** after three fixes, or something irreversible or security-related needs a yes.

**Not** for questioning an approved requirement: wording that reads oddly, a design you'd do
differently, an AC that seems unneeded, a value that looks odd but doesn't contradict anything.
Build it as written and put the point under **Notes for Robert** in the PR. Anything else the story
leaves open, decide from the story's plainest reading, the code or the conventions, and write it in
`## Implementation notes`.

## Ask

1. **Comment on the card** (`gh issue comment <n> --body-file <file>`), answerable from a phone:
   the question in one sentence; 2–3 real options with what each means; your recommendation and
   what's uncertain.
2. **Label it:** `gh issue edit <n> --add-label question`. The card stays in its column; the loop
   skips labelled cards.
3. **Stop work on this card.** Do not continue on the recommended option. Release the claim
   (`board.sh clear <n> "Claimed by"`).

Robert answers on the card and removes the label.

## Record (after Robert answers)

If the answer is a decision someone will need later (it changes what gets built, or why), add it
to the epic's `decisions.md` as the next `<KEY>-D<n>` (question, decision, why, date, "Robert"), or
draft an ADR in `docs/adr/` for an architectural one, through `update-requirements`. A story's
wording that the answer changes is updated in the same PR. Never write these files on `main` or a
release branch (a hook blocks it).

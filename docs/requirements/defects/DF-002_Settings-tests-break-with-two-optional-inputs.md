# DF-002: Plan settings browser tests break now the plan has two optional inputs

| Field | Value |
|---|---|
| Status | Open |
| Severity | Blocker (no pull request can merge into release/0.4.0 until it is fixed) |
| Found in | EP-Plan-Page/ST-02 (the settings tests), after EP-Tote-Wall/CR-08 added a second optional input |
| Found in build | release/0.4.0 branch tip, found by the browser tests on PRs #231 and #232 (card #235) |
| Fixed in build | pending UAT |
| Found by | Review of #155 |
| Golden case that should have caught it | none — the fixed tests must work for any number of optional inputs |

## Steps to reproduce
1. Run the browser tests on release/0.4.0: `web/e2e/settings.spec.ts`.
2. Three tests fail: ST02_AC6 ("+ Set a max" opens the stepper and × takes it away), ST02_AC8 (every control reachable by keyboard, at least 44 px, no sideways scroll) and ST02_AC8 phone (a focused typed box stays in view).

## Expected
The tests pass whatever number of optional inputs a plan has.

## Actual
The settings panel now has two "+ Set a max" buttons (max height and max width). The tests pick one optional input (`plan.inputs.find((i) => i.optional)`) and click "the" button, so Playwright stops with a strict mode violation (`resolved to 2 elements`).

## Fix notes
Test-only fix on `fix/DF-002`: click the "+ Set a max" button inside the chosen input's own control (or loop over every optional input), and do the same in `showEverything`. Check the page itself behaves correctly with two buttons; if it doesn't, fix that too. Done when the three tests pass at phone and desktop size and a test with two optional inputs would fail on the old selector.

### Build notes (card #235)
- The fix was already on `release/0.4.0` when this card was built: commit 5f2c9c5 (EP-Configurator/ST-07, #238, merged 14 Dec 21:47 CST) changed `showEverything` and ST02_AC6 in `web/e2e/settings.spec.ts` to click `#start-<key>` (the chosen input's own button) instead of "the" `+ Set a max` button. The failing runs on #231 and #232 started before that merge.
- The page needs no change: every button already has its own id (`start-<key>`, `value-<key>`) and its own `Clear <label>` name, so two optional inputs don't clash. The old text selector matches both buttons and fails with a strict mode violation; the by-id selector does not.
- Proof: `npx ng build` then `npx playwright test settings.spec.ts` on this branch (no code changes): 13 passed, 1 skipped (the phone-only test is skipped on desktop), including ST02_AC6, ST02_AC8 and ST02_AC8 phone.
- This PR changes no code or tests; it records the above.

# Review rules

`review-code` has `/ponytail-review` apply this file (and Claude Code's `/code-review` reads it from
the default branch when ponytail isn't installed). These are Cut Once (C1X)
rules from `CLAUDE.md` and `docs/requirements/README.md`. Keep it short; it applies to every review.

- **Units.** Internal lengths are `decimal` inches, never `double`; fractions only at display, to the
  nearest 1/16" through the one tested formatting utility. Flag anything else.
- **Layers.** `Plans.Core` references nothing: no ASP.NET, no EF. `Api → Core`, `Api → Data`,
  `Data → Core` only. Flag a reference in the wrong direction.
- **Server owns the math.** Plan, part and cut-list calculations belong in `Plans.Core`. Flag that
  logic appearing in `web/`, where anyone can read and change it.
- **Validation returns results.** The engine returns errors and warnings as data, not exceptions;
  every API endpoint checks the type and range of each input.
- **Tests prove the ACs.** Each acceptance criterion has a test named after it (`ST02_AC3_…`);
  golden cases are loaded from `golden-cases.json`, never copied into test code or edited. No picture
  comparisons (`toMatchSnapshot`, `toHaveScreenshot`): check sizes, places and colours as numbers (MV-D21).
- **Phones first.** Front-end changes work at 375×812 with touch (44px targets, no hover-only
  controls, vertical swipes scroll) and at 1280×800, with Playwright tests at both.
- **No secrets in the repo.** Keys, tokens and connection strings come from the environment.
- **Money code.** A change touching checkout, the webhook, the lock, device keys, links, saved builds,
  the support form or email is also checked against every rule in `docs/requirements/README.md`
  "Money code". A broken one is a must-fix.

## What must fix means here

A bug this PR adds that breaks an acceptance criterion or golden case, puts a wrong number in front
of a user, leaks data or a secret, or blocks a rollback. Style, naming and refactoring are notes at
most. A bug that was there before this PR is **pre-existing**: reported, never blocking.

## Evidence

Every finding names a `file:line` and shows the problem in the code, or the input that breaks it.
Not an inference from a name, a comment or a guess about code you didn't open.

## Keep it short

- At most five notes per review.
- Don't report anything CI already enforces: build warnings, failing tests, formatting.
- Don't review generated files: `web/src/app/api/schema.ts` and `openapi.json` (regenerate with
  `npm run api:generate` instead), lockfiles.
- Don't flag naming preferences unless the name is misleading.

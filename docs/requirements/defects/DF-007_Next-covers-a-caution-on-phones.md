# DF-007: Next covers a step's caution on phones, and the build page's print tip names a missing diagram

| Field | Value |
|---|---|
| Status | Fixed |
| Severity | Major |
| Found in | EP-Builds-and-Guide/ST-03 (step player); EP-Builds-and-Guide/ST-02 requirement 7 (print tip) |
| Found in build | 0.5.0, UAT viewed as production (whole-release review, 2026-12-16) |
| Fixed in build | 0.5.0-rc.28 |
| Found by | Claude, whole-release review |
| Golden case that should have caught it | none: page layout, covered by browser tests (see Fix notes) |
| Card fields | Front end · Sonnet · Size XS · Release 0.5.0 · Depends on: none |

## Steps to reproduce
1. On a 375 × 667 phone open `/tote-wall/build/steps` and go to step 2, "Rip the rail stock".
2. On the live site (not UAT) open `/tote-wall/build` and read the line beside "Print this page".

## Expected
1. Nobody can press Next past a caution they were never shown.
2. The page gives no tip about something that isn't on it.

## Actual
1. Next floats at the bottom of the screen over the step's card. The caution ("Table saw rip: use the fence and a push stick...") is wholly behind or below it; at 375 × 812 its last line is cut off. Steps 13 and 15 do the same.
2. "Printing the cutting diagram? Set the scale to 100%..." shows, but the diagram is a UAT-only sample until ST-11 (0.6.0).

## Fix notes
- A step with a caution puts Back and Next after its card instead of floating over it. Other steps are unchanged.
- Changing step while scrolled down starts the new step at the top of the player, so reading a caution doesn't leave the next step half off the screen.
- The print tip shows only where the sample diagram does.
- Tests: `DF007_AC1` in `web/e2e/steps.spec.ts` (at 375 × 667 every caution sits wholly above Next, and the next step starts at its top) and `DF007_AC2` in `web/e2e/build.spec.ts` (no print tip in production).

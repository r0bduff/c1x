# CR-08: Tote wall can be limited to a width

| Field | Value |
|---|---|
| Epic | EP-Tote-Wall |
| Type | Change request (→ ST-01) |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only. Release [0.4.0](../releases/REL-0.4.0.md). |
| Depends on | CR-07 (adds one more check to its list); EP-Plan-Engine/CR-16 (the shared rule it generalizes) |
| Design refs | EP-Tote-Wall TW-D12, TW-D14; design artifact, Plan page "Max width" |

## Intent
To let a person say how wide a space they have and be told when the rack won't fit it, so they can choose bays that suit their wall, because the design offers "Max width" next to "Max height" and the tote wall only knows the height.

## What changes
- **TW-D12** listed eight inputs, the last an optional ceiling height. It gains an optional `maxWidth` input in the "Room" group (after the ceiling).
- **TW-D14** listed five checks. It gains a sixth: overall width over `maxWidth` is a **warning** `WIDTH_EXCEEDED`, key `maxWidth`, built on a new shared rule next to the ceiling rule (PE-D14, never an exception).
- CR-07's checks list gains "Fits your width" (or "Too wide for your space") after the ceiling check.
- The ceiling input's label becomes "Max height" (Robert, 2026-12-12); the key `ceilingHeight` never changes.

## Definition of done
This story is complete when a person can set a maximum width, a rack as wide as or wider than it gets a plain warning and a watch-out check (the build still shows), and a rack that fits shows a passing check with the spare width.

## Verified when
1. With no max width set, nothing about the default build changes except one extra "No max width set" check.
2. A max width smaller than the default build's 91 1/2 in gives a failed (red ×) check with warning severity and a warning, with the message naming how many inches over.
3. A max width larger than the build gives a passing check naming the spare width.

## Requirements
1. **Input.** `maxWidth`: optional number, inches, step ½, 24 to 240 (Robert, 2026-12-12), group "Room", label "Max width", help text in the same plain style as the ceiling's. Hidden and empty means no limit.
2. **One shared rule, warning only.** A build as wide as or wider than the limit (`>=`) gets a warning, never an error; the over-width rack still draws. `CheckCeiling` becomes one "size within limit" rule taking the dimension (height or width), its limit, label and code, so height and width share it; ceiling messages and codes stay exactly as today. Width: warning `WIDTH_EXCEEDED` when `overallWidth >= maxWidth`, message "91 1/2 in wide, but your space is 72 in: 19 1/2 in too wide." (same pattern as the ceiling); values carry both numbers. It also returns the passing check (ST-01).
3. **Overall width** is the engine's existing overall width (TW-D10). Nothing about the size formula changes.
4. **Order of checks.** The width check follows the ceiling check. The existing "wider than the longest board" error (`STRINGER_TOO_LONG`) is unchanged and still comes first.
5. **No fit suggestions.** The message states the problem only; it never suggests a number of bays (non-goal).
6. **Defaults and URLs.** An unset `maxWidth` stays out of every response's normalized inputs, as an unset ceiling does today, so existing links and golden cases don't change.
7. Not in this story: the design's 1 in ceiling clearance. Robert ruled 2026-12-12: no margin; reaching the limit counts.

## Assumptions
- EP-Plan-Engine/CR-16 and CR-07 are merged.
- The input schema already supports optional numbers (PE-D10; the ceiling is one).

## Acceptance criteria
1. **CR-08.AC1** Given the default inputs, when configured, then `maxWidth` is not echoed, `validation` is unchanged, and the checks list ends with an `ok` width check whose detail is "No max width set".
2. **CR-08.AC2** Given the default inputs and `maxWidth` 72, then the outcome is `ok` with parts, `validation` holds one `WIDTH_EXCEEDED` warning on `maxWidth` naming 19 1/2" over, and the width check is `fail` (severity `Warning`, so the build still shows).
3. **CR-08.AC3** Given the default inputs and `maxWidth` 100, then the outcome is `ok` and the width check is `ok` with "8 1/2\" to spare".
4. **CR-08.AC4** Given `maxWidth` exactly 91.5 (the default build's width), then the width check is `fail` (severity `Warning`, the build still shows) and the message says the rack is at the limit ("0\" over"). Reaching the limit warns, the same as for max height.
5. **CR-08.AC5** Given a value outside the allowed range, then the input is clamped or snapped with a notice, like every other number input (EP-Plan-Engine ST-04).
6. **CR-08.AC6** Every existing tote wall golden case (TW-GC-01–19, except TW-GC-04, see CR-07.AC7) produces its confirmed expected values unchanged.

## Questions
- (none: range and label answered by Robert, 2026-12-12)
- New golden cases for AC2 to AC4 take their inputs from TW-GC-01 and the numbers above (91 1/2 wide); the build agent adds them as the next TW-GC numbers after CR-07's, in the same PR.

## Implementation notes
**Built.** The shared "size within limit" rule already existed (EP-Plan-Engine/CR-16), so this CR only wires the tote wall to it:
- `ToteWallInputs`: new optional `maxWidth` (Room, "Max width", 24 to 240, step ½, no default, order 90, after the ceiling); the ceiling input's label is now "Max height" (key unchanged).
- `ToteWallV1.Validate`: a sixth check, `SharedRules.CheckSizeLimit(overallWidth, maxWidth, Axis.X, "Max width", "maxWidth")`, added after the ceiling check and after `STRINGER_TOO_LONG`. No other file in `Plans.Core` changed.
- Golden cases: TW-GC-22 (max width 72), TW-GC-23 (100), TW-GC-24 (91.5), each copied from TW-GC-21's build. The five cases that list checks (TW-GC-01, 04, 13, 20, 21) gained the sixth "No max width set" line; no existing expected value changed.
- The web fixtures under `web/src/testing/fixtures/` were re-recorded (`C1X_RECORD_FIXTURES=1`), as ST-02 Req 7 says to when the response changes on purpose. The generated API client did not change.

**Left open by the story, decided here.** Help text: the story says "same plain style as the ceiling's", but the ceiling has none, so `maxWidth` has none either.

**Not done.** Nothing; the front end showing the field is a later card.

**Tests.** `ToteWallChecksTests`: `CR08_AC1_…` (default build, no echo, passing "No max width set"), `CR08_AC2_AC3_AC4_…` (TW-GC-22/23/24: severity, status, detail, still builds), `CR08_AC2_TheWarningNamesHowFarOver…` (message text), `CR08_AC5_…` (10 clamps to 24, 500 to 240, with a notice). AC6: every golden case still runs through the existing golden-case theories (`ToteWallValidationTests`, `ToteWallGeneratorTests`, geometry, API); case counts updated to 24.

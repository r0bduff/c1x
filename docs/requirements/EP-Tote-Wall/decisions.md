# EP-Tote-Wall decisions (physical design)

Sources: the prototype in `prototypes/tote-wall-model/` (`tote-wall-generator.js`, Robert's free-standing redesign of 2026-12-06), Robert's basement build (artifact "Basement Tote Wall", Nov 2026) for tote measurements and rail practice, CLAUDE.md §6, Robert's Gate TW-G1 answers (2026-12-06).
Status: every row is **Decided**: Robert agreed, built it, or put it in the prototype. Gate TW-G1 passed 2026-12-06. Changes from here are change requests.

All lengths in inches. `T` = 2x4 thickness 1.5, `W` = 2x4 width 3.5 (from stock `2x4`), `k` = saw kerf ⅛. Tote values: rim width `r`, depth `d`, height with lid `h`, lip height (bottom to underside of lip) `L`. Inputs: `B` bays, `R` rows, `g` gap. Coordinates per CLAUDE.md: origin floor at back-left, X right along the wall, Y up, Z out into the room.

> **The basement build is no longer the golden case.** The free-standing design adds a bottom stringer under the totes and replaces floor gap + tote gap with one gap, so Robert's built rail tops (13⅜ … 74⅜) no longer come out of the formula. Robert's build still supplies the Greenmade measurements and the rail-on-lip idea.

> **Where these differ from the prototype** (the requirements win; the prototype is not changed to match): bay opening and rack depth are derived, not inputs (TW-D2, TW-D6); the no-table-saw rail option (TW-D22); pressure-treated bottom stringers (TW-D3); the wall-attachment step (TW-D4).

## Structure

| ID | Decision | Why | Status |
|---|---|---|---|
| TW-D1 | **Two frames, back and front.** Each frame is a bottom stringer and a top stringer (2x4 laid flat: length along X, 1.5 along Y, 3.5 along Z) with `B + 1` uprights (2x4 on edge: 1.5 along X, 3.5 along Z) standing between them. Back frame at Z `0 … W`; front frame at Z `d − W … d`. | The rack must stand on its own (Robert, 2026-12-06). Each frame is a flat assembly screwed together on the floor and stood up. | Decided (prototype) |
| TW-D2 | **Rack depth = tote depth `d`**, derived, not an input. Rails run the full depth, Z `0 … d`. | Totes ride the full length of the rail and the front frame sits at the tote's front; any other depth leaves the tote unsupported or overhanging. | Decided (Robert, 2026-12-06) |
| TW-D3 | **Pressure-treated bottom stringers, recommended, not forced.** Input `treatedBottom` (default on, help text recommends it for garage and basement floors). On: bottom stringers are stock `2x4-treated`. Off: all four stringers are regular `2x4`. **No sill gasket.** | Concrete floors hold moisture; the user decides because a finished room doesn't need PT (Robert, 2026-12-06). | Decided (Robert, 2026-12-06) |
| TW-D4 | **Wall attachment is recommended, not required.** The rack is free-standing. When it is tall for its depth (TW-D14 rule 5, height > 3 × depth: above 90" for a 30" tote), the tip-over warning recommends attaching it to the wall, and the result adds a final step "Attach the rack to the wall (recommended)": screw the top back stringer into each wall stud, ¼" × 3½" structural screws, count `floor(overallWidth / 16) + 1` (studs every 16"). Below that height there is no wall step. | Robert, 2026-12-06: recommend attaching to a wall above that point. Stud spacing is assumed; the step text says "into each stud". | Decided (Robert, 2026-12-06) |
| TW-D5 | **Upright spacing:** upright i (0 … B) starts at X `i × pitch`, `pitch = T + o`. | Prototype. | Decided (prototype) |

## Bays and rails

| ID | Decision | Why | Status |
|---|---|---|---|
| TW-D6 | **Bay opening `o` = `r + 0.75`** (⅜" side play each side), derived, not an input. 21" for the Greenmade. | As built ("side play ⅜ each side"); a fixed default only suits one tote. | Decided (Robert, 2026-12-06) |
| TW-D7 | **Ripped rails (default):** a 2x4 ripped in half, each rail `T` (X) × `(W − k) / 2` = **1 11/16** (Y) × `d` (Z), two per bay per row, one against the inside face of each upright. Left rail X `T + b·pitch`, right rail X `(b + 1)·pitch − T`. The lip overlaps each rail by `(r − (o − 2T)) / 2` = 1⅛". | Matches the prototype (Robert, 2026-12-06). | Decided (Robert, 2026-12-06) |
| TW-D22 | **No-table-saw option.** Input `ripRails` (default on). Off: each rail is a **whole 2x4 on edge**, `T` (X) × `W` = 3½ (Y) × `d` (Z), same X positions and same rail tops; it hangs 3½ below the rail top instead of 1 11/16. Part number `R-02` (different size from `R-01`). Step 2 reads "Install the rails" instead of "Rip and install the rails". | Robert, 2026-12-06: users without a table saw must be able to skip ripping. A whole 2x4 needs no new stock, keeps the lip overlap and screw pattern, and is stronger; it costs twice the rail lumber. (A 2x2 would also work but adds stock and warps easily.) | Decided (Robert, 2026-12-06) |
| TW-D8 | **One even gap `g`** above the bottom stringer, between stacked totes and under the top stringer. | Prototype; matches SnapFind's spacing at 1½. | Decided (prototype) |
| TW-D9 | **Heights:** `railTop(n) = T + g + L + (n − 1)(h + g)`, n = 1 … R. Top stringer bottom `S = railTop(R) + (h − L) + g`. Upright length `S − T`. Overall height `H = S + T`. | Prototype. Default 5 × 5: rail tops 15⅞, 31⅞, 47⅞, 63⅞, 79⅞; uprights 81½; height 84½. | Decided (prototype) |
| TW-D10 | **Overall size:** width `= (B + 1)·T + B·o`; height `H`; depth `d`. Default 5 × 5: 114 × 84½ × 30. | Follows from D1–D9. | Decided (Robert, 2026-12-06) |
| TW-D11 | Totes are **reference parts** (shown, not built), centred in the bay at X `T + b·pitch + (o − r)/2`, bottom at `railTop − L`, Z `0 … d`. | Shows fit and lets the viewer slide them in. | Decided (prototype) |

## Inputs and limits

| ID | Decision | Why | Status |
|---|---|---|---|
| TW-D12 | Inputs (group · key · type · range · step · default): **Size** · `bays` · number 1–8 · 1 · 5; **Size** · `rows` · number 1–6 · 1 · 5; **Spacing** · `gap` · number ½–4 · ¼ · 1½; **Tote** · `tote` · catalog `totes` + custom · `greenmade-27`; **Build** · `ripRails` · bool · on; **Build** · `treatedBottom` · bool · on; **Room** · `ceilingHeight` · optional number 48–144 · ½. | Prototype ranges, with bay opening and rack depth derived (TW-D2, TW-D6), plus the two build choices (TW-D3, TW-D22). | Decided (Robert, 2026-12-06) |
| TW-D13 | **Custom tote** inputs, shown only when `tote = custom`: `customRimWidth` 14–28 (default 20.25), `customDepth` 18–36 (30), `customHeight` 8–24 (14.5), `customLipHeight` 6–22 (12.875), all step 1/16. Custom totes have no rim-thickness input; the viewer uses 1¼" for the visual rim. | Measured dimensions need 1/16" precision; they are measurements, not cuts, so the ¼" cut-step rule doesn't apply. | Decided (Robert, 2026-12-06) |
| TW-D14 | **Validation:** (1) custom tote with `customLipHeight ≥ customHeight` → **error** `TOTE_LIP_INVALID` (key `customLipHeight`); (2) overall width > 192 (longest stock, a 16 ft stringer) → **error** `STRINGER_TOO_LONG` (key `bays`); (3) `ceilingHeight` set and `H > ceilingHeight` → **error** shared `CEILING_EXCEEDED` (key `ceilingHeight`); (4) top rail above **72"** → **warning** shared `REACH_HIGH` (key `rows`, label "Top row rail"); (5) `H / d > 3` → **warning** shared `TIP_RISK` (key `rows`, not anchored), recommending wall attachment (TW-D4). | The default 5 × 5 (top rail 79⅞) shows the reach warning; 5 × 6 (100½ on a 30" base, ratio 3.35) shows the tip warning; 5 × 5 (ratio 2.82) does not. | Decided (Robert, 2026-12-06) |

## Output

| ID | Decision | Why | Status |
|---|---|---|---|
| TW-D15 | **Part numbers:** `U-01` uprights (back and front identical); `S-01` 2x4 stringers (top, and bottom when `treatedBottom` is off); `S-02` treated bottom stringers; `R-01` ripped rails; `R-02` whole-2x4 rails; `B-01` totes. | PE-D7: identical cuts share a number; a different stock or size is a different part. | Decided (Robert, 2026-12-06) |
| TW-D16 | **Assembly steps:** 1 "Build the back and front frames" (S-01, S-02, U-01; 3" screws) · 2 "Rip and install the rails" / "Install the rails" when `ripRails` is off (R-01 or R-02; 2½" screws) · 3 "Slide in the totes" (B-01) · 4 "Attach the rack to the wall (recommended)" (wall screws), only when TIP_RISK fires. Parts belong to the step that installs them. | Prototype's three steps plus TW-D4; drives the viewer's load animation order. | Decided (Robert, 2026-12-06) |
| TW-D17 | **Tote presets at launch:** `greenmade-27` (verified) plus custom only. HDX, Commander, Members Mark are added by migration once someone measures each, especially the lip height. | Other sources' numbers disagree with Robert's measured Greenmade and omit lip height; wrong numbers mean totes that jam or fall. | Decided (Robert, 2026-12-06) |
| TW-D18 | **Hardware:** 3" construction screws `screw-3in` = 8 × (B + 1) (2 through each stringer into each end of each upright); 2½" construction screws `screw-2-5in` = 4 × rails (2 into each upright it spans); ¼" × 3½" structural screws `wall-screw` = `floor(overallWidth / 16) + 1`, only when TIP_RISK fires. No sill gasket. | Simple, explainable counts; boxes and prices come later. | Decided (Robert, 2026-12-06) |
| TW-D19 | **Summary values:** headlines `overallWidth` and `toteCount`; values `overallHeight`, `overallDepth`; table `railHeights` (columns Row, Rail top; rows 1 … R, bottom row first). | Matches the configurator mockup ("114 in wide · 25 totes", Rail heights table). | Decided (Robert, 2026-12-06) |
| TW-D20 | **Display hints:** uprights, 2x4 stringers, rails → `lumber`; treated bottom stringers → `lumber-treated`; totes → `container` with hints lip height `L`, rim `rimThickness` (1¼" custom), bottom inset X 1, Z 1¼. Assemble: bottom stringers `slide-in`, top stringers `drop`, uprights `grow`, rails `drop`, totes `slide-in`. | Prototype's look and load animation in a generic viewer. | Decided (Robert, 2026-12-06) |
| TW-D21 | **Part ids** (stable across resizes): `stringer-{bottom|top}-{back|front}`, `upright-{i}-{back|front}` (i = 0 … B), `rail-b{b}-r{n}-L`, `rail-b{b}-r{n}-R`, `tote-b{b}-r{n}` (b, n 1-based). Ids don't change with `ripRails` or `treatedBottom`. | Prototype ids (its `bin-` renamed `tote-`). The viewer animates changes per id. | Decided (Robert, 2026-12-06) |

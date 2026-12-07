# EP-Plan-Engine paper test (ST-01)

Two very different plans mapped onto the plan contract **before any of it is coded**, to find the gaps while they cost nothing.

| | |
|---|---|
| Story | [ST-01 Paper-test the plan contract](ST-01_Paper-test-the-contract.md) |
| Contract tested | design doc §5.1–5.5, [ST-03](ST-03_Plan-result-model.md) (result model), [ST-04](ST-04_Input-schema-and-normalization.md) (inputs), with [ST-05](ST-05_Plan-contract-catalog-and-pipeline.md)–[ST-08](ST-08_Plan-API-endpoints.md) where they touch it |
| Plan 1 | **Tote wall**: [EP-Tote-Wall decisions](../EP-Tote-Wall/decisions.md) (TW-D1–TW-D22), [ST-02 generator table](../EP-Tote-Wall/ST-02_Generator.md), `prototypes/tote-wall-model/`, and the diagonal back brace from [EP-Tote-Wall epic.md "Reopened 2026-12-06"](../EP-Tote-Wall/epic.md) |
| Plan 2 | **Cordless tool organizer**: `prototypes/cordless-tool-model/` (README, `generator.js`, `viewer.html`) |
| Decides | Robert, at Gate PE-G1 |

All lengths are inches. `T` = 2x4 thickness 1 1/2", `W` = 2x4 width 3 1/2", `t` = plywood thickness. Coordinates per CLAUDE.md: Y up, X along the wall, Z out into the room.

---

## 0. Verdict for Robert (read this first)

**The contract mostly fits.** Both plans' inputs fit ST-04 with no structural change. All of the organizer's cuts fit ST-03's cut model exactly. Six places need a decision:

| # | What | Proposal | Changes |
|---|---|---|---|
| 1 | **Diagonal back brace** (known misfit 6) | Let a part be turned within its own face plane, given as a slope (rise over run). Angled end cuts reuse the existing `clip` cut. Parts that aren't turned work exactly as today. | **CR-A → ST-03** (+ one field in ST-08) |
| 2 | **Drills made of 3 boxes** (known misfit 5) | `group` works, but checker rule 2.3 rejects 3 different-size boxes sharing one part number. Compare whole groups instead, and count by group ("6 drills"). | **CR-B → ST-03** |
| 3 | Small checker gaps | No part below the floor; steps and hardware cross-checked; define "length" as along the grain; a few clarifications. | **CR-C → ST-03** |
| 4 | Conditional inputs (`visibleWhen`) | Three clarifications: what happens when the input it depends on is itself hidden, which input types it may depend on, and how values compare. | **CR-D → ST-04** ⚠ ST-04 is being built now |
| 5 | Display text for `count` and `sqft` summary values | Spell out the format (`25`, `15.8 sq ft`). | **CR-E → ST-08** |
| 6 | Plywood, wall-hung origin | Handled inside the organizer plan when it gets its own epic. No change now. | none |

**Decisions only Robert can make** are listed in §7. The three that matter most: (a) accept the rise/run form for turned parts (CR-A); (b) show cut angles in degrees, or only as tape-measure marks; (c) "no part ever goes below the floor" (CR-C, rule 2.6).

---

## 1. How to read this

- **Fits** = the contract already describes it exactly. **Misfit** = it doesn't, or only with a workaround (§4).
- Every table cell that is a **proposal** (not in a prototype or decision) is marked *(proposed)*.
- Default numbers are worked out for the default configuration of each plan so they can be checked by hand.

---

## 2. Tote wall mapped onto the contract

### 2.1 Inputs (TW-D12, TW-D13)

| Key | Type | Unit | Min | Max | Step | Default | Optional | `visibleWhen` | Dimension kind | Fits? |
|---|---|---|---|---|---|---|---|---|---|---|
| `bays` | Number | count | 1 | 8 | 1 | 5 | no | – | counted | Fits |
| `rows` | Number | count | 1 | 6 | 1 | 5 | no | – | counted | Fits |
| `gap` | Number | in | 1/2" | 4" | 1/4" | 1 1/2" | no | – | user-set | Fits |
| `tote` | CatalogRef `totes`, `AllowCustom` | – | – | – | – | `greenmade-27` | no | – | fixed by material (catalog) | Fits |
| `ripRails` | Bool | – | – | – | – | true | no | – | build choice (sets rail height: 1 11/16" or 3 1/2") | Fits |
| `treatedBottom` | Bool | – | – | – | – | true | no | – | build choice (sets stock) | Fits |
| `ceilingHeight` | Number | in | 48" | 144" | 1/2" | not set | **yes** | – | user-set (room) | Fits |
| `customRimWidth` | Number | in | 14" | 28" | 1/16" | 20 1/4" | no | `tote = custom` | user-set (measured) | Fits |
| `customDepth` | Number | in | 18" | 36" | 1/16" | 30" | no | `tote = custom` | user-set (measured) | Fits |
| `customHeight` | Number | in | 8" | 24" | 1/16" | 14 1/2" | no | `tote = custom` | user-set (measured) | Fits |
| `customLipHeight` | Number | in | 6" | 22" | 1/16" | 12 7/8" | no | `tote = custom` | user-set (measured) | Fits |

Not inputs: `T`, `W` (fixed by material, from stock `2x4`); kerf `k` = 1/8" (plan constant); bay opening `o = r + 3/4`, rack depth `d`, pitch, rail tops, heights, width (all derived). Every default and max is on its step grid anchored at min (checked against the ST-04 self-check). Repeating groups: not used.

### 2.2 Parts (TW-D1–TW-D11, TW-D15, TW-D20–TW-D22, ST-02 table)

Defaults: 5 bays × 5 rows, Greenmade 27 gal (`r` 20 1/4, `d` 30, `h` 14 1/2, `L` 12 7/8), gap 1 1/2. So `o` 21, pitch 22 1/2, `S` 83, width 114, `H` 84 1/2.

| Part no. | Part (id) | Role | Stock | L × W × Th (how derived) | Orientation X / Y / Z | Face axes (u, v) | Min corner | Cuts | Appearance | Assemble | Group | Step | Qty (default) |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `S-02` (treated) or `S-01` | Bottom stringer `stringer-bottom-{back,front}` | Cut | `2x4-treated` or `2x4` | width × W × T = 114 × 3 1/2 × 1 1/2 | Length / Thickness / Width | (X, Z) | (0, 0, 0) / (0, 0, d − W) | none | LumberTreated (Lumber if untreated) | SlideIn | – | 1 | 2 |
| `S-01` | Top stringer `stringer-top-{back,front}` | Cut | `2x4` | 114 × 3 1/2 × 1 1/2 | Length / Thickness / Width | (X, Z) | (0, S, 0) / (0, S, d − W) | none | Lumber | Drop | – | 1 | 2 |
| `U-01` | Upright `upright-{i}-{back,front}` | Cut | `2x4` | (S − T) × W × T = 81 1/2 × 3 1/2 × 1 1/2 | Thickness / Length / Width | (Y, Z) | (i·pitch, T, 0) / (i·pitch, T, d − W) | none | Lumber | Grow | – | 1 | 12 |
| `R-01` (ripped) or `R-02` (whole) | Rail `rail-b{b}-r{n}-{L,R}` | Cut | `2x4` | d × rw × T = 30 × 1 11/16 × 1 1/2 (rw = 3 1/2 if not ripped) | Thickness / Width / Length | (Y, Z) | L: (T + b·pitch, railTop − rw, 0); R: ((b+1)·pitch − T, railTop − rw, 0) | none | Lumber | Drop | – | 2 | 50 |
| `B-01` | Tote `tote-b{b}-r{n}` | Reference | tote id or `custom` | d × r × h = 30 × 20 1/4 × 14 1/2 | Width / Thickness / Length | (X, Z) | (T + b·pitch + (o − r)/2, railTop − L, 0) | none | Container + hints (lip 12 7/8, rim 1 1/4, inset X 1, Z 1 1/4) | SlideIn | – | 3 | 25 |
| *(proposed)* `X-01` | Back brace `brace-{s}` | Cut | `2x4` *(assumed)* | blank long point to long point × W × T (see §5) | Length / Width / Thickness, **turned in the X–Y plane** | (X, Y) | see §5 | two full-width `clip`s (angled ends) | Lumber | Grow or Drop | – | 1 *(assumed)* | 0 or 1 per section |

Every row except the brace **fits** ST-03 exactly (the rail's "rip" is implied by its width being less than the stock's; see M12). The brace is misfit 6 (§5). Note: the tote wall already uses `B` for totes, so the brace needs another letter (`X` proposed).

### 2.3 Hardware (TW-D18)

| Code | Name | Qty formula | Default qty | Unit | When | Fits? |
|---|---|---|---|---|---|---|
| `screw-3in` | 3 in construction screws | 8 × (B + 1) | 48 | each | always | Fits |
| `screw-2-5in` | 2 1/2 in construction screws | 4 × rails | 200 | each | always | Fits |
| `wall-screw` | 1/4 x 3 1/2 in structural screws | floor(width / 16) + 1 | – (TIP_RISK doesn't fire at 5 × 5) | each | only when TIP_RISK fires | Fits |
| *(proposed)* brace screws | – | 2 per upright crossed, per brace | – | each | only when braced | Fits (TW to define) |

### 2.4 Assembly steps (TW-D16)

| # | Title | Part numbers | Hardware | Fits? |
|---|---|---|---|---|
| 1 | Build the back and front frames | `S-01`, `S-02` (if treated), `U-01` (+ `X-01` if braced, *assumed*) | `screw-3in` | Fits |
| 2 | Rip and install the rails / Install the rails | `R-01` or `R-02` | `screw-2-5in` | Fits |
| 3 | Slide in the totes | `B-01` | – | Fits |
| 4 | Attach the rack to the wall (recommended), only when TIP_RISK fires | none | `wall-screw` | Fits (a step with no parts is allowed; see M7) |

### 2.5 Summary values (TW-D19)

| Key | Label | Kind | Unit | Headline | Default | Fits? |
|---|---|---|---|---|---|---|
| `overallWidth` | Wide | single | in | yes | 114" | Fits |
| `toteCount` | Totes | single | count | yes | 25 | Fits (text format undefined, M4) |
| `overallHeight` | Tall | single | in | no | 84 1/2" | Fits |
| `overallDepth` | Deep | single | in | no | 30" | Fits (the brace may change this, §8) |
| `railHeights` | Rail heights | table: Row, Rail top | count, in | no | 15 7/8", 31 7/8", 47 7/8", 63 7/8", 79 7/8" | Fits (cell types not spelled out, M10) |

### 2.6 Validation rules (TW-D14)

| Code | Shared or plan | Severity | Input key | Threshold | Fits? |
|---|---|---|---|---|---|
| `TOTE_LIP_INVALID` | plan | Error | `customLipHeight` | custom lip ≥ custom height; skip the rest | Fits |
| `STRINGER_TOO_LONG` | plan | Error | `bays` | width > longest length of every stringer stock (192") | Fits |
| `CEILING_EXCEEDED` | shared `CheckCeiling` | Error | `ceilingHeight` | `H` > ceiling | Fits |
| `REACH_HIGH` | shared `CheckReach` | Warning | `rows` | top rail > 72" | Fits |
| `TIP_RISK` | shared `CheckTipOver` | Warning | `rows` | `H / d` > 3, not anchored | Fits |
| *(proposed)* `BRACE_TOO_LONG` | plan | Error | `bays` or `tote` | a section's brace blank > longest stock | Fits (TW to define; §8) |

---

## 3. Cordless tool organizer mapped onto the contract

### 3.1 Inputs

| Key | Type | Unit | Min | Max | Step | Default | Optional | `visibleWhen` | Dimension kind | Fits? |
|---|---|---|---|---|---|---|---|---|---|---|
| `slots` | Number | count | 2 | 12 | 1 | 6 | no | – | counted | Fits |
| `slotPitch` | Number | in | 4" | 8" | 1/4" | 5" | no | – | user-set | Fits |
| `depth` | Number | in | 8" | 14" | 1/4" | 10" | no | – | user-set | Fits |
| `cubbyHeight` | Number | in | 6" | 12" | 1/4" | 9" | no | – | user-set | Fits |
| `chargerGap` | Number | in | 5" | 12" | 1/4" | 7" | no | – | user-set | Fits |
| `ply` (prototype) | Number | in | 1/2" | 3/4" | 1/8" | 3/4" | no | – | fixed by material | Fits as written, but see M2 |
| `ply` *(proposed)* | **Choice** of sheet stock ids: `ply-1-2`, `ply-5-8`, `ply-3-4` | – | – | – | – | `ply-3-4` | no | – | fixed by material | Fits |
| `mountHeight` *(proposed)* | Number | in | *(Robert)* e.g. 24" | e.g. 72" | 1/2" | e.g. 48" | no | – | user-set (wall) | Fits |

Fixed by the plan (constants, README "Fixed by Claude"): slot width 1 3/4", slot length 6", side rise 3", cord hole 1 1/2", corner clip 2 1/4" down and half the depth back. Derived: width `slots × slotPitch + t`, inner width `width − 2t`, inner depth `depth − t`, bay clear `slotPitch − t`, Shelf 2 underside `t + cubbyHeight`, Shelf 1 underside `Shelf 2 underside + t + chargerGap`, height `cubbyHeight + chargerGap + 3t + 3`. Repeating groups: not used (a later per-slot tool width would be a natural first use).

### 3.2 Parts (`generator.js`)

Defaults: 6 slots at 5", depth 10", cubby 9", charger gap 7", `t` = 3/4". So width 30 3/4, inner width 29 1/4, inner depth 9 1/4, bay clear 4 1/4, height 21 1/4.

| Part no. | Part (id) | Role | Stock | L × W × Th (how derived) | Orientation X / Y / Z | Face axes (u, v) | Min corner | Cuts (default values) | Appearance | Assemble | Group | Step | Qty |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `B-01` | Slotted bottom `slotted-bottom` | Cut | plywood | inner width × inner depth × t = 29 1/4 × 9 1/4 × 3/4 | Length / Thickness / Width | (X, Z) | (t, 0, t) | `slots` × Slot { Edge `VMax`, Center `k·pitch + bayClear/2` = 2 1/8, 7 1/8 … 27 1/8, Width 1 3/4, Length 6 } | Sheet | Drop | – | 1 | 1 |
| `V-01` | Divider `divider-{k}` (k = 1 … slots − 1) | Cut | plywood | cubbyHeight × inner depth × t = 9 × 9 1/4 × 3/4 | Thickness / Length / Width | (Y, Z) | (k·pitch, t, t) | none | Sheet | Grow | – | 1 | 5 |
| `H-01` | Shelf 2 `shelf-2` | Cut | plywood | 29 1/4 × 9 1/4 × 3/4 | Length / Thickness / Width | (X, Z) | (t, t + cubbyHeight, t) | none | Sheet | Drop | – | 1 | 1 |
| `H-01` | Shelf 1 `shelf-1` | Cut | plywood | same as Shelf 2 | Length / Thickness / Width | (X, Z) | (t, Shelf 1 underside, t) | none | Sheet | Drop | – | 2 | 1 |
| `S-01` | Side, left `side-left` | Cut | plywood | height × depth × t = 21 1/4 × 10 × 3/4 | Thickness / Length / Width | (Y, Z) | (0, 0, 0) | Clip { `UMaxVMax`, DU 2 1/4, DV depth/2 = 5 }; Hole { U = Shelf 2 underside + t + chargerGap/2 = 14, V = depth/2 = 5, Diameter 1 1/2 } | Sheet | SlideIn | – | 2 | 1 |
| `S-02` | Side, right `side-right` | Cut | plywood | 21 1/4 × 10 × 3/4 | Thickness / Length / Width | (Y, Z) | (width − t, 0, 0) | Clip only (same as above) | Sheet | SlideIn | – | 2 | 1 |
| `K-01` | Backer `backer` | Cut | plywood | height × inner width × t = 21 1/4 × 29 1/4 × 3/4 | Width / Length / Thickness | (X, Y) | (t, 0, 0) | none | Sheet | Grow | – | 3 | 1 |
| `T-01` | Drill head `drill-{k}-head` | Reference | `Cordless drill` | 6 1/2 × 2 1/2 × 2 3/4 | Width / Thickness / Length | (X, Z) | (cx − 1 1/4, t, slot end − 1 1/2) | none | ReferenceBody | Drop | `drill-{k}` | 4 | 6 |
| `T-01` | Drill handle `drill-{k}-handle` | Reference | `Cordless drill` | 1 1/2 × 1 1/4 × 5 3/4 | Width / Thickness / Length | (X, Z) | (cx − 5/8, **−4 1/2**, slot end − 3/4) | none | ReferenceBody | Drop | `drill-{k}` | 4 | 6 |
| `T-01` | Drill battery `drill-{k}-battery` | Reference | `Cordless drill` | 4 1/2 × 3 × 3 | Width / Thickness / Length | (X, Z) | (cx − 1 1/2, **−7 1/2**, slot end − 1 1/2) | none | ReferenceAccent | Drop | `drill-{k}` | 4 | 6 |

`cx` = slot centre in X = `t + k·pitch + bayClear/2` (2 7/8 for the first slot); slot end = Z of the slot's round-end centre = `depth − 6 + 7/8` = 4 7/8.

**Cut model check (known misfit 1):** every cut maps 1:1 onto ST-03 with no loss:

| Prototype field | ST-03 field | Check |
|---|---|---|
| `faceAxis` (thickness axis, stored) | `FaceAxes` (computed from `Orientation`) | Same result for every panel: bottom (X, Z), sides (Y, Z). Prototype's `faceAxis` becomes redundant. |
| `slot { edge: 'v-max', u, width, length }` | `Slot { Edge = VMax, Center, Width, Length }` | `u` is the position along the v-max edge = `Center`. Length is measured from the edge to the far end of the round end in both (viewer: round-end centre at `H − length + width/2`). |
| `clip { corner: 'u-max v-max', du, dv }` | `Clip { Corner = UMaxVMax, DU, DV }` | Identical. On a side, u = Y (height) and v = Z (depth), so DU 2 1/4 runs down from the top and DV 5 runs back from the front. |
| `hole { u, v, diameter }` | `Hole { U, V, Diameter }` | Identical. |
| (u, v) measured from the part's `min` | (u, v) from the blank's minimum corner | Identical. |

Checker rule 2.5 holds at defaults: the slots run 2 1/8 − 7/8 = 1 1/4 to 27 1/8 + 7/8 = 28 along a 29 1/4 edge and reach v 3 1/4 of 9 1/4; the hole (14, 5) radius 3/4 sits inside 21 1/4 × 10; the clip 2 1/4 ≤ 21 1/4 and 5 ≤ 10. Rule 2.3 holds for panels: `S-01` and `S-02` differ only by the hole (exactly ST-03 "Verified when" 2), and the two `H-01` shelves are identical though they belong to different steps.

### 3.3 Hardware

The prototype has **no hardware** (README "Left open": wall mounting). The contract fits whatever the organizer epic chooses, e.g. *(proposed)* `screw-1-1-4in` (assembly, each) and `wall-screw` through the backer into studs (each, `floor(width / 16) + 1` like TW-D4). An empty hardware list is valid.

### 3.4 Assembly steps

| # | Title (proposed wording) | Part numbers | Hardware | Fits? |
|---|---|---|---|---|
| 1 | Build the slotted bottom, dividers and Shelf 2 | `B-01`, `V-01`, `H-01` | *(TBD)* | Fits |
| 2 | Add Shelf 1 and the sides | `H-01`, `S-01`, `S-02` | *(TBD)* | Fits (`H-01` appears in two steps; allowed) |
| 3 | Fit the backer | `K-01` | *(TBD)* | Fits |
| 4 | Hang your tools | `T-01` | – | Fits |

### 3.5 Summary values

| Key | Label | Kind | Unit | Headline | Default | Fits? |
|---|---|---|---|---|---|---|
| `overallWidth` | Wide | single | in | yes | 30 3/4" | Fits |
| `tools` | Tools | single | count | yes | 6 | Fits (text format, M4) |
| `overallHeight` | Tall | single | in | no | 21 1/4" | Fits |
| `overallDepth` | Deep | single | in | no | 10" | Fits |
| `bayClear` | Clear per bay | single | in | no | 4 1/4" | Fits |
| `shelfTops` | Shelf tops | table: Shelf (text), Top (in) | – | no | Slotted bottom 3/4", Shelf 2 10 1/2", Shelf 1 18 1/4" | Fits (needs text cells, M10) |
| `plywoodArea` | Plywood (blanks, before waste) | single | **sqft** | no | 2274 1/2 sq in / 144 = 15.795 → "15.8 sq ft" | Fits (`sqft` exists; text format, M4) |

### 3.6 Validation rules

| Code *(proposed)* | Shared or plan | Severity | Input key | Threshold | Reachable within input ranges? |
|---|---|---|---|---|---|
| `SLOT_TOO_DEEP` | plan | Error | `depth` | slot length 6 > inner depth − 1 | **No**: needs depth < 7 + t, but min depth is 8 |
| `SLOT_TOO_WIDE` | plan | Error | `slotPitch` | slot width 1 3/4 ≥ bay clear | **No**: min bay clear is 4 − 3/4 = 3 1/4 |
| `BAY_NARROW` | plan | Warning | `slotPitch` | bay clear < 3 1/2 | Yes (e.g. pitch 4" with 3/4" ply) |
| `CUBBY_LOW` | plan | Warning | `cubbyHeight` | cubby < head 2 3/4 + 2 = 4 3/4 | **No**: min cubby is 6 |
| `REACH_HIGH` *(proposed, with `mountHeight`)* | shared `CheckReach` | Warning | `mountHeight` | mount height + height > 72 | Yes |
| `CEILING_EXCEEDED` *(proposed, optional ceiling)* | shared `CheckCeiling` | Error | `ceilingHeight` | as tote wall | Yes |
| TIP_RISK | – | – | – | not applicable (wall-hung) | – |

All fit `ValidationMessage` (the prototype lacks `Code` and `Values`; the plan adds them). Three of the four prototype rules can't fire within its input ranges; harmless guards, but the organizer epic should decide whether to keep them (no contract impact).

---

## 4. Misfits and resolutions

Resolution types: **Contract** (change ST-03/ST-04/…), **Plan** (handled inside the plan), **Out of scope** (with reason), **None** (fits as is).

### 4.1 Known misfits (ST-01 Requirement 3)

| # | Misfit | Finding | Resolution | Reason (one line) |
|---|---|---|---|---|
| M1 | Cuts inside a part (PE-D6) | **Confirmed: fits exactly** (§3.2 table). Face axes, (u, v) origin, slot, clip and hole all map 1:1. | None | ST-03's cut model was written from this prototype and loses nothing. |
| M2 | Sheet goods (plywood, thickness as input) | `StockSpec` (`ActualThickness`, `ActualWidth`, `LengthsAvailable`) already describes a 4 × 8 sheet (`ActualWidth` 48, `LengthsAvailable` [96]). What's missing is only data and a board/sheet flag. The prototype's `ply` number input with a 1/8" step really is a pick from three products. | **Plan + Out of scope now:** make `ply` a **Choice** whose option values are sheet stock ids; the plan declares all three in `StockIds` and reads the chosen one's actual thickness from `ReferenceValues`. The organizer's own epic adds the sheet rows and a `Kind` (`Board`, `Sheet`) to `StockSpec`/the stock table by an additive migration (PE-D18). ST-07 Req 10 already defers sheet goods. | Nothing in EP-Plan-Engine or the tote wall uses sheets, and the later change is additive. |
| M3 | Origin below zero (drills hang below the unit) | ST-03 rule 2.6 lets reference parts go below Y = 0, so the checker passes. But with Y = 0 at the unit's bottom, the viewer's floor sits at the unit's bottom, and reach/ceiling rules have no floor to measure from. | **Plan:** keep CLAUDE.md's "Y = 0 is the floor" for every plan; a wall-hung plan adds a `mountHeight` input and lifts everything by it. Then **tighten rule 2.6** to every part (CR-C). | One origin rule for every plan; the viewer, reach and ceiling rules work unchanged; no new contract field. |
| M4 | Summary units: does `sqft` cover plywood area? | **Yes**, `sqft` exists in `SummaryValue`. Gap: ST-08 says numeric summary values carry `text`, but only inches have a defined format (ST-02). `count` and `sqft` have none. | **Contract:** CR-E defines the text for `count` and `sqft`. | Two agents would otherwise invent two formats. |
| M5 | Reference groups (drill = head + handle + battery) | `Group` joins the boxes, but **rule 2.3 fails**: the three boxes share `T-01` with different sizes. ST-03 also never says how a grouped reference is counted. | **Contract:** CR-B: rule 2.3 compares whole groups; count = number of distinct groups. | Without it the organizer can't pass the checker, or must give each box its own part number ("6 × T-01, 6 × T-02, 6 × T-03" instead of "6 drills"). |
| M6 | Diagonal parts (back brace) | Not describable: ST-03 orientation is axis-aligned only. | **Contract:** CR-A (§5). | Smallest change that describes a brace exactly; parts that aren't turned are untouched. |

### 4.2 Misfits found in this paper test

| # | Misfit | Where | Resolution | Reason (one line) |
|---|---|---|---|---|
| M7 | The checker doesn't cross-check steps against parts and hardware: a step can list a part number none of its parts use, or a hardware code that isn't in `Hardware`. | ST-03 rule 2.4 | **Contract:** CR-C adds rule 2.7. | The guide links steps to parts and hardware; a broken link is exactly the kind of bug the checker exists to catch. |
| M8 | "Length" isn't defined. The backer is 21 1/4 long × 29 1/4 wide and a divider can be taller than deep, so Length isn't "the longest side". Rule 2.3 compares L, W, Th as given, so the same panel described as 9 × 9 1/4 or 9 1/4 × 9 would get two part numbers. | ST-03 Req 1 | **Contract:** CR-C defines Length = along the grain (for lumber, the board's length; for sheet goods, the face grain). | Grain matters for plywood cut layouts and keeps part numbering deterministic. |
| M9 | `visibleWhen` gaps: (a) if the input it depends on is itself hidden, there is no normalized value to compare; (b) the self-check "impossible value" can't be checked for a catalog id or a number; (c) how the value is compared (bool `true`? number `5` vs `5.0`?). | ST-04 Req 2, 4.1 | **Contract:** CR-D (clarifications only). | Implementers would each guess differently; ⚠ ST-04 is being built now. |
| M10 | Summary table cells: "numeric cells carry value and unit" implies text cells (the organizer's "Slotted bottom", "Shelf 2"), but text cells aren't specified. | ST-03 Req 1 (`SummaryValue`) | **Contract:** CR-C: a cell is either text or number + unit. | The organizer's `shelfTops` table needs text in the first column. |
| M11 | `ContainerHints` (`BottomInsetX`, `BottomInsetZ`) are in world axes and silently assume the container stands upright (height along Y). | ST-03 Req 1 | **Contract:** CR-C states it (hints apply only when the container's thickness runs along Y; the checker flags otherwise). | One sentence prevents a sideways tote from rendering nonsense. |
| M12 | Ripped rails: the blank (1 11/16 wide) is narrower than its stock (3 1/2). The contract can describe it, but nothing tells the cut list "rip" or the optimizer "two rails per board, minus kerf". | ST-03 / EP-Builds-and-Guide / EP-Cut-Optimizer | **Out of scope:** the cut list infers a rip when blank width < stock width; the optimizer handles it in its own epic. | Derivable from data already in the contract; no field needed. |
| M13 | Mirror-image parts get different part numbers. A brace rising left-to-right and one rising right-to-left are the same board flipped over, but their clip corners differ, so PE-D7 numbers them differently. | PE-D7, ST-03 rule 2.3 | **Plan:** the tote wall makes every brace rise the same way (one part number), or accepts two numbers. | Teaching rule 2.3 about mirror images is more machinery than one plan needs. |
| M14 | Decimal precision for turned parts: the bounding box needs a square root, so `Size` of a turned part isn't an exact decimal. | CR-A | **Contract:** inside CR-A: a shared decimal square root; tests compare turned-part sizes within 1e-20"; plans round cut-list numbers (blank sizes, clip distances) to 1/16" so golden cases stay exact. | Keeps "decimal everywhere" (ST-02 Req 1) and exact golden cases. |
| M15 | Reference data catalogs are tote-only: `ReferenceValues` holds "totes by input key", and `IReferenceDataProvider` lists totes and stock. | ST-05 Req 3 | **None now:** both plans fit (plywood is a Choice of stock ids, M2). Generalize when a plan needs a second catalog. | No current plan needs it. |
| M16 | The organizer's slot round end is assumed to have radius = slot width / 2, and rule 2.5 says "slot round ends inside the face" but not "slot sides inside the face" or "slot length ≥ width / 2". | ST-03 Req 1, rule 2.5 | **Contract:** CR-C spells out the slot checks. | Small wording fix that makes the rule testable. |

---

## 5. Misfit 6 in detail: turned (diagonal) parts

### 5.1 The brace

From [EP-Tote-Wall epic.md "Reopened 2026-12-06"](../EP-Tote-Wall/epic.md): when the rack isn't attached to the wall, a support runs diagonally across the back frame from the top of one end upright to the bottom of the opposite one, braced in sections of up to 4 bays. It lies flat in the back frame's plane (X–Y), turned about Z.

**Assumption for the worked example (Robert/TW to confirm, Q1):** the brace is a 2x4 laid flat against the **back** face of the back frame (Z −1 1/2 … 0). It can't go on the front face, because the totes and rails occupy Z 0 … d right up to the frame. It spans the full frame height (Y 0 … H) and its ends are cut **plumb** (vertical), flush with the outer faces of the section's end uprights.

### 5.2 Options considered

| Option | Verdict | Why |
|---|---|---|
| Full 3D rotation (angles about X, Y, Z) | Rejected | Nothing needs it; the cut list, checker and viewer would all get much harder. |
| Turn about the thickness axis by an **angle in degrees** | Rejected | Positions and sizes would need sine/cosine, which `decimal` doesn't have, so `double` would enter the calculation path (against ST-02 Req 1), and golden cases would stop being exact. |
| Fake it with an axis-aligned box | Rejected | Wrong length, wrong cut list, wrong model. |
| **Turn about the thickness axis, given as a slope (rise over run)** | **Proposed** | Woodworkers already think in rise/run; positions need only a square root, which is easy to do exactly enough in `decimal`; the plan's geometry gives rise and run as exact numbers. |
| New "angled end" cut type | Not needed | A full-width `clip` *is* an angled end cut (§5.4). |

### 5.3 The change (CR-A), field by field

| Item | Today (ST-03) | With CR-A |
|---|---|---|
| `Part.Rotation` | – | New, optional. **null = not turned: everything below behaves exactly as today.** Otherwise `InPlaneRotation { Run, Rise }` (decimal): the blank's own u edge points `Run` along `FaceAxes[0]` and `Rise` along `FaceAxes[1]`. `Run > 0`, `Rise ≠ 0` (else can't construct: programming error). Angle θ: tan θ = Rise / Run, so −90° < θ < 90°. Only the ratio matters. |
| `Orientation` | Which part dimension runs along world X, Y, Z | **Unchanged.** Still says which dimension is the thickness (the turning axis) and how the other two lie *before* turning. |
| `FaceAxes` | The two world axes other than the thickness axis, X → Y → Z order; these are u and v | **Same two axes, now naming the plane.** For a turned part, the blank's own u and v edges are turned by θ within that plane (from `FaceAxes[0]` toward `FaceAxes[1]`). |
| Cuts (u, v) | From the blank's minimum corner, along the face axes | **Unchanged in the blank's own frame:** measured from the corner that would be the minimum corner if the part weren't turned, along the blank's own edges. Cuts turn with the part. |
| `Size` (computed) | World extent of the blank | Not turned: unchanged. Turned: the **bounding box** of the turned blank. With `a`, `b` = the dimensions `Orientation` puts on `FaceAxes[0]`, `FaceAxes[1]`, `h = √(Run² + Rise²)`, `c = Run / h`, `s = |Rise| / h`: size along `FaceAxes[0]` = `a·c + b·s`; along `FaceAxes[1]` = `a·s + b·c`; along the thickness axis = thickness. |
| `Min` | Minimum corner of the blank in world coordinates | Not turned: unchanged. Turned: the **minimum corner of the bounding box**; the blank's centre is `Min + Size / 2`. (So anything that treats a part as a box, like camera framing, still works.) |
| Square root | – | New shared `decimal` square root (Newton's method, full decimal precision, deterministic) next to the ST-02 units code. |
| Rule 2.2 (dimensions > 0) | | Unchanged. |
| Rule 2.3 (identity) | Stock, dimensions, role, cuts | Unchanged: **rotation is placement, like `Min`**, not identity. (Mirror images: M13.) |
| Rule 2.5 (cuts inside the face) | | Unchanged: checked in the blank's own (u, v) frame, before turning. Full-width clips (DV = face size) are already allowed ("no larger than the face"). |
| Rule 2.6 (nothing below the floor) | `Min.Y ≥ 0` for cut parts | Turned parts: use the **lowest corner of the finished outline**: the blank's four corners, with each clipped corner replaced by its clip's two end points, turned and placed. (The bounding box would wrongly fail a brace whose cut-off waste dips below the floor, e.g. one with level-cut ends.) |
| New rule 2.8 | – | `Rotation` present only with valid Run/Rise (if not already enforced by construction). |
| API (ST-08) | `size`, `faceAxes` | Add `rotation: { run, rise } \| null`. `size` is the bounding box for turned parts. |

**Acceptance criteria the CR should add to ST-03** (exact numbers, a 3-4-5 slope so everything is a terminating decimal):

1. A part 10 × 2 × 1 1/2 with orientation {X: Length, Y: Width, Z: Thickness} and `Rotation { Run 4, Rise 3 }` has face axes (X, Y) and `Size` (9.2, 7.6, 1.5). With `Rise −3` the size is the same.
2. With `Rotation` null, all of ST-03.AC1 (six orientation permutations) still passes unchanged.
3. `Run 0` or `Rise 0` cannot be constructed.
4. Rule 2.6: that part with `Min.Y = −0.5` fails (its lowest corner, the blank's (u 0, v 0) corner, sits at Y −0.5). Adding `Clip { UMinVMin, DU 1.5, DV 2 }` makes it pass: the lowest remaining points are (u 1.5, v 0) at Y −0.5 + 0.9 = 0.4 and (u 0, v 2) at Y −0.5 + 1.6 = 1.1.

### 5.4 Angled end cuts and the cut list

A full-width clip at an end corner turns the square end into an angled one: `Clip { Corner, DU, DV = W }` cuts a straight line from one long edge to the other. For a plumb end on a board turned by θ, **DU = W × Rise / Run** (exact decimal, no trigonometry).

| Cut-list field | Where it comes from |
|---|---|
| Length to cut | The **blank length**, long point to long point (what you measure on the board before the angled cuts). Unchanged rule: the cut list and optimizer use the blank. |
| End cut | Each full-width clip at an end: "mark DU back from the long point along the edge, cut to the far corner". A tape-measure number, formatted like every other length. |
| Angle (optional) | Angle off square = atan(DU / W). **Display only**: if shown, computed in the guide's formatting step (needs `double`), rounded to 0.1°, and never fed back into any size or position. **Robert decides** whether to show it (D2). |

### 5.5 Worked example: one 4-bay brace section

4 bays × 5 rows, Greenmade, gap 1 1/2: section width `A` = 4 × 22 1/2 + 1 1/2 = 91 1/2, frame height `H` = 84 1/2, brace 2x4 flat (W 3 1/2, T 1 1/2).

| Quantity | Formula | Value |
|---|---|---|
| Blank length (long point to long point) | `L = √(A² + H² − W²)` | √15500.25 = **124 1/2"** (exact here; in general round to 1/16) |
| Slope | `Rise = H·L − A·W`, `Run = A·L + H·W` | Rise 10200, Run 11687.5 (θ ≈ 41.1°) |
| Part | `X-01` Back brace, `2x4`, 124 1/2 × 3 1/2 × 1 1/2, orientation {X: Length, Y: Width, Z: Thickness}, face axes (X, Y), `Rotation { Run 11687.5, Rise 10200 }` | |
| End cuts | `Clip { UMinVMax, DU, DV 3 1/2 }` and `Clip { UMaxVMin, DU, DV 3 1/2 }`, DU = 3.5 × 10200 / 11687.5 = 3.0545 | DU rounded to **3 1/16"** (≈ 41.1° off square) |
| `Size` (bounding box) | `L·c + W·s`, `L·s + W·c`, `T` | ≈ 96.10 × 84.50 × 1 1/2 (the waste triangles stick out ≈ 2.30" past each end; the finished brace spans X 0 … 91 1/2, to within the 1/16" rounding of DU) |
| `Min` | centre (A/2, H/2, −3/4) − Size/2 | ≈ (−2.30, 0, −1 1/2) |
| Rule 2.6 | lowest finished corner | Y = 0: passes |
| Cut-list line | | `X-01` Back brace · 2x4 · 1 · 124 1/2" · both ends cut plumb: mark 3 1/16" from the long point |

Scale check against the epic's numbers: a single brace across 5 bays (114 × 84 1/2) is 141 7/8" long; across 8 bays (181 1/2) it's 200 3/16", over the longest stock (192"), which is why sections exist. A 4-bay section is 124 1/2" at defaults, but **213 9/16" with the largest custom tote** (rim 28, 6 rows, height 24, gap 4: section 122 1/2 × 175), so TW needs a length check (§8).

### 5.6 What the viewer needs (EP-Configurator)

1. Build the blank as today (a box, or the face outline with cuts, extruded through the thickness) **centred on its own origin** in its own (u, v, thickness) frame.
2. Turn it by θ = atan2(Rise, Run) about the thickness axis, from `FaceAxes[0]` toward `FaceAxes[1]`. In three.js (right-handed): thickness Z → `rotation.z = +θ`; thickness X → `rotation.x = +θ`; **thickness Y → `rotation.y = −θ`** (turning X toward Z is a negative turn about Y). This sign trap belongs in the viewer story.
3. Place its centre at `Min + Size / 2`.
4. Animations that scale along a world axis (`grow`, and the prototype's resize "morph") would skew a turned part: scale in the part's own frame, or use `drop`/`slide-in` for turned parts.
5. Dimension labels for a selected turned part show L × W × T from the part's fields, not world `Size`.

Overlap checks (e.g. EP-Tote-Wall ST-02.AC5 "no two cut parts overlap"): a bounding box is conservative for a turned part; behind the frame it causes no false overlap, but a test that needs exactness should use the turned outline. Not a checker rule today, so no contract change.

---

## 6. Recommendation: change requests before ST-03/ST-04

Suggested CR numbers continue the epic's sequence (ST-01 … ST-08); the lead assigns the real ones.

### CR-A (→ ST-03; also one DTO field in ST-08): "Turned parts: in-plane rotation and angled end cuts"
- **Add** `InPlaneRotation` record: `Run` (decimal, > 0), `Rise` (decimal, ≠ 0); invalid values can't be constructed.
- **Add** `Part.Rotation` (`InPlaneRotation?`, default null). Null keeps today's behaviour exactly.
- **Change** `Part.Size` and `Part.Min` definitions for turned parts to the bounding box (§5.3 formulas); blank centre = `Min + Size / 2`.
- **Clarify** `FaceAxes` names the plane; cut (u, v) is in the blank's own frame and turns with it.
- **Add** a shared decimal square root (Newton, deterministic) in the units namespace.
- **Change** checker rule 2.6 for turned parts to the lowest corner of the finished outline (clips applied). Rules 2.2, 2.3, 2.5 unchanged; rotation is not part of identity.
- **State** angled end cuts are full-width `Clip`s (DV = face size); the cut list uses the blank length (long point to long point) plus DU marks; any angle in degrees is display-only.
- **Add ACs** 1–4 from §5.3. **ST-08:** add `rotation` (nullable `{ run, rise }`) to the part DTO.
- **Not ST-04.**

### CR-B (→ ST-03): "Reference groups: identity and counting"
- **Add** rule: `Group` only on `Reference` parts; all parts in one group share `PartNumber`, `Stock` and `Step`.
- **Change** rule 2.3 for grouped reference parts: groups sharing a part number must have the same number of boxes with pairwise-equal dimensions (in output order). Ungrouped parts keep today's rule.
- **Add** definition: the quantity of a reference part number = the number of distinct `Group` ids (each ungrouped part counts one).
- **Add AC:** six three-box drill groups sharing `T-01` pass the checker and count as 6; one group with a missing battery fails rule 2.3.
- **Not ST-04.**

### CR-C (→ ST-03): "Checker and model clarifications"
- **Change** rule 2.6 to **every** part, `Cut` and `Reference`: nothing below the floor (Y = 0). Wall-hung plans lift themselves with a mounting height (M3). *(Robert: D3.)*
- **Add** rule 2.7: each part's `PartNumber` is listed by its own step; each part number a step lists has at least one part in that step; each step's `HardwareCodes` exist in `Hardware`.
- **Define** `Length` = along the grain (board length for lumber, face grain for sheets); not necessarily the longest side.
- **Define** summary table cells as either text, or number + unit.
- **State** `ContainerHints` apply only to a container whose thickness (height) runs along Y; the checker flags other orientations.
- **Spell out** slot checks in rule 2.5: `Center ± Width/2` within the edge; `Width/2 ≤ Length ≤` the face size across that edge; round end radius = `Width / 2`.
- **Add ACs** for 2.7 and the tightened 2.6 (a reference part at `Min.Y = −1` now fails).
- **Not ST-04.**

### CR-D (→ ST-04) ⚠ **affects ST-04, being built now**: "`visibleWhen` clarifications"
- **Add** to normalization step 4.1: an input whose `visibleWhen` input is itself hidden is hidden (evaluated in schema order, one pass).
- **Restrict** `visibleWhen` to depend on Choice, Bool or CatalogRef inputs (not numbers or groups); the self-check reports a dependency on any other type.
- **Define** the self-check's "impossible value": Bool → not `true`/`false`; Choice → not an option value; CatalogRef → only `custom` can be checked (an error if `AllowCustom` is false); other catalog ids can't be checked at schema time and are accepted.
- **Define** comparison: the dependency's canonical string (ST-04 Req 6) equals the required value, ordinal.
- **Add AC:** a chain A → B → C where A hides B also hides C, with no notices.
- All three are clarifications with no new types; if ST-04's implementation already behaves this way, the CR only adds tests.

### CR-E (→ ST-08; may instead be folded into ST-03 or ST-02): "Display text for count and square-foot values"
- **Define** `text` for `count` values: the integer, invariant culture (`25`).
- **Define** `text` for `sqft` values: one decimal place, midpoint away from zero, suffix ` sq ft` (`15.8 sq ft`).
- **Add AC:** summary values 25 (count) and 15.795 (sqft) carry `text` `25` and `15.8 sq ft`.
- **Not ST-04.**

### Deferred (no CR now)
| Item | Where it goes | Why later is fine |
|---|---|---|
| Sheet stock rows and `StockSpec.Kind` (M2) | Organizer epic, additive migration | No current plan uses sheets. |
| `mountHeight` for wall-hung plans (M3) | Organizer epic (plan input) | Plan-level; no contract field. |
| Generic catalogs beyond totes (M15) | First plan that needs one | No current plan needs it. |
| Rip detection, sheet layouts (M12) | EP-Builds-and-Guide, EP-Cut-Optimizer | Derivable from existing fields. |

---

## 7. Decisions for Robert (Gate PE-G1)

| ID | Decision | Claude's recommendation |
|---|---|---|
| D1 | Turned parts as a rise/run slope (CR-A) vs an angle in degrees | Slope: keeps every calculation in `decimal` and golden cases exact. |
| D2 | Show cut angles in degrees in the cut list/guide (display-only, needs `double` in formatting), or only tape-measure marks | Show both: the mark for laying out, the angle for the miter saw. Allow `double` for that one display step. |
| D3 | Rule 2.6 for every part: nothing ever below the floor (CR-C) | Yes; wall-hung plans use a mounting height. |
| D4 | Grouped reference parts counted by group (CR-B) | Yes ("6 drills"). |
| D5 | Accept CR-D now, while ST-04 is in progress | Yes; it's clarifications only, and cheaper before ST-04 merges. |
| D6 | CR-E text formats (`25`, `15.8 sq ft`) | Yes. |
| D7 | Sheet goods and `mountHeight` deferred to the organizer's epic | Yes. |

---

## 8. Handed to EP-Tote-Wall (brace write-up, not contract work)

These came up while mapping the brace. They belong to the tote wall's own decisions and golden cases, written by requirements Claude, not to this epic:

| # | Point | Note |
|---|---|---|
| 1 | Where the brace sits | Behind the back frame is the only face free of totes and rails (Q1). Then either the brace sits at Z −1 1/2 … 0 (parts with negative Z; nothing in the contract forbids it) or the whole rack shifts +1 1/2 in Z when braced. Either way: does `overallDepth` become d + 1 1/2? |
| 2 | Brace stock and size | 2x4 flat assumed; a 1x4 would need new stock data. |
| 3 | Part number | `B` is taken by totes; `X-01` proposed. Make all braces rise the same way so they share one number (M13). |
| 4 | Ends | Plumb ends flush with the end uprights (assumed here) or level ends at floor and top. Both work with CR-A; plumb keeps the waste above the floor. |
| 5 | Sections | General rule for bay counts other than 8 (≤ 4 bays per brace: 5 → 3 + 2, or one 5-bay brace?). Neighbouring sections share an end upright. |
| 6 | Length check | New error (e.g. `BRACE_TOO_LONG`): a 4-bay section reaches 213 9/16" with the largest custom tote, over 192". |
| 7 | Step, hardware, ids, assemble hint | Which step installs it, screws per crossing, a stable id (`brace-{s}`), and `drop` rather than `grow` (§5.6 item 4). |
| 8 | Tip-over | Bracing fixes racking, not tipping: the TIP_RISK wording for braced vs attached racks (already listed in the epic). |

---

## 9. Questions raised (also in ST-01 `## Questions`)

None of these block this analysis; each has a marked best proposal above.

| # | Question | Proposal used |
|---|---|---|
| Q1 | Does the diagonal brace go on the back face of the back frame (the wall side)? | Yes, Z −1 1/2 … 0 (§5.1). |
| Q2 | Organizer: build to plywood's nominal thickness (3/4") or actual (23/32")? | Actual, from the stock spec, once sheet stock exists (organizer epic). |
| Q3 | Organizer: range and default for `mountHeight`? | 24"–72", step 1/2", default 48" (placeholder for the organizer epic). |

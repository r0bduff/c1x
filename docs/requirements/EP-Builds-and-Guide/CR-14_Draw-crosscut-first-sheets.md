# CR-14: The cutting diagram draws sheets cut across first → ST-11

| Field | Value |
|---|---|
| Epic | EP-Builds-and-Guide |
| Type | Change request |
| Agent | Front end |
| Status | Tracked on the board |
| Release | 0.6.0 |
| Depends on | EP-Cut-Optimizer CR-03 |
| Design refs | EP-Power-Wall decisions PW-D45; `web/src/app/drawing/cut-diagrams.ts` |

> **Replaced by EP-Cut-Optimizer/CR-04 (0.7.2):** `cutFirst` is gone; the diagram draws the strips as the layout gives them.

## Intent
To draw a sheet the way it is cut, so the power tool wall's diagram matches its build steps.

## Requirements
1. When a `sheetLayout` stock has `cutFirst` `across`, each strip runs across the sheet's 48" width, strips are placed one after another along the 96" length, and parts sit along the strip. Labels, offcuts, kerf gaps and "x N" work as they do today.
2. `cutFirst` `along` draws as today.

## Acceptance criteria
1. **CR-14.AC1** Given a response whose stock is cut `across`, then the first cuts drawn run across the 48" width and every part's letter and length are shown.
2. **CR-14.AC2** Given a response cut `along`, then the drawing is unchanged.

## Implementation notes
**Built (front end):** `web/src/app/drawing/cut-diagrams.ts` places strips and parts the other way round when the stock's `cutFirst` is `across`: strips follow one another along the 96" length and parts run down each strip across the 48" width. The sheet stays drawn 8 ft wide. `along`, or no `cutFirst`, draws as before.

**Choices the story left open:**
- A part or offcut that is taller than it is wide in an `across` sheet has its label written up the drawing, along its strip.
- A part's label still reads "letter · length × width", length being the side along its strip.
- Offcuts too small to write in are named on the dimension line as before; when that line is too wide for the drawing they wrap onto lines under it. This applies to boards and sheets alike, and only to lines that ran off the drawing.

**Proof:** AC1 `cut-diagrams.spec.ts` CR14_AC1 (PW-GC-01's layout) and `build.spec.ts` CR14_AC1 at phone and desktop; AC2 CR14_AC2 (PW-GC-06's layout) and the ST-11 tests, unchanged.

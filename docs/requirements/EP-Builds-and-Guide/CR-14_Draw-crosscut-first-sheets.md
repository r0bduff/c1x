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

## Intent
To draw a sheet the way it is cut, so the power tool wall's diagram matches its build steps.

## Requirements
1. When a `sheetLayout` stock has `cutFirst` `across`, each strip runs across the sheet's 48" width, strips are placed one after another along the 96" length, and parts sit along the strip. Labels, offcuts, kerf gaps and "x N" work as they do today.
2. `cutFirst` `along` draws as today.

## Acceptance criteria
1. **CR-14.AC1** Given a response whose stock is cut `across`, then the first cuts drawn run across the 48" width and every part's letter and length are shown.
2. **CR-14.AC2** Given a response cut `along`, then the drawing is unchanged.

## Implementation notes
(filled in by the build agent)

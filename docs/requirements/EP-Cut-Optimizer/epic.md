# EP-Cut-Optimizer

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Planned: simple layout (ST-01, ST-02) for 0.5.0; full optimizer after 1.0 |
| Branch | none: stories use their release branch (RP-D22) |
| Agents | Back end |
| Key | `CO` |
| Design | platform design doc §5.9 |

## Why
Telling someone exactly which boards to buy and how to cut each one is the difference between a plan and a good plan. Static PDFs can't do it for your size.

## Already decided (from discussion)
- 1D cutting of dimensional lumber with blade kerf (⅛" default). In 0.5.0 every board of a stock is the shortest length that fits its longest part ([ST-01](ST-01_Boards-to-buy-and-how-to-cut-them.md) Req 1), so the layout always matches the "Boards" summary.
- Plan-agnostic: input is the list of cuts plus available stock; output is a per-board layout.
- Rips (e.g. tote wall rails from a 2x4) must be handled: two rails per board length.
- Plywood and other sheets get a rip-then-crosscut strip layout in 0.6.0 ([ST-02](ST-02_Sheets-to-buy.md)), which sets the sheet count. Sheets moved up from "later" because the file cabinet workbench (0.6) is cut from plywood.

## Releases in parts (combined requirements review, 2026-12-15)
One epic, released story by story as EP-Plan-Engine's change requests are, because Robert's release plan puts a simple layout in 0.5 (item 14), a sheet drawing in 0.8 (item 53) and the full optimizer after 1.0 (item 89). Each later part **builds on ST-01 and ST-02's layouts rather than replacing them**, so the cut list, shopping list and golden cases already built stay right.
- **0.5.0, simple board layout (ST-01):** first-fit packing on the shortest length that fits. **0.6.0, sheets (ST-02):** a sheet count from rip-then-crosscut strips, with the cutting diagram (EP-Builds-and-Guide ST-11). Computed on every configure, not cached.
- **0.7.2, less waste (CR-04, CR-05):** a tighter plywood layout that buys a 4x4 when it does the job, and boards in mixed lengths, 8 and 10 ft first. This brings the mixed lengths below forward from after 1.0.
- **0.8.0, sheet drawing (stories not written):** draws ST-02's `sheetLayout` for the cabinet plans, reusing the 0.6 cutting diagram's drawing (EP-Builds-and-Guide ST-11). Any change to how sheets are packed is a change request to ST-02 that updates the sheet counts in every golden case it touches; the drawing alone changes no count.
- **After 1.0, full optimizer (stories not written):** stock lengths the builder chooses (8, 10, 12, 16 ft) and mixed lengths to waste less, results cached by cut-list hash and reused across plans and builds. A change request to ST-01: the default stays the shortest-length-that-fits layout, so the "Boards" summary and existing golden cases don't change unless the builder picks other lengths.

## Not in this epic yet
The front-end pieces that read the layout: the cut list with letters (EP-Builds-and-Guide ST-01, 0.5), the shopping list (EP-Plan-Page CR-12, 0.5) and the cutting diagram (EP-Builds-and-Guide ST-11, 0.6).

## Stories

| ID | Title | Agent | Status |
|---|---|---|---|
| [ST-01](ST-01_Boards-to-buy-and-how-to-cut-them.md) | Boards to buy and how to cut each one, for release 0.5.0 | Back end | Backlog |
| [ST-02](ST-02_Sheets-to-buy.md) | Sheets to buy, from a simple strip layout, for release 0.6.0 | Back end | Backlog (needs ST-01, EP-Plan-Engine/CR-23) |
| [CR-03](CR-03_Crosscut-first-sheet-layout.md) | A plan can have its sheets cut across first, for release 0.6.0 (→ ST-02) | Back end | Backlog |
| [CR-04](CR-04_Smallest-sheet-that-does-the-job.md) | Buy the smallest plywood that does the job, for release 0.7.2 (→ ST-02, CR-03) | Back end | In review |
| [CR-05](CR-05_Boards-people-can-move.md) | Buy boards people can move, for release 0.7.2 (→ ST-01) | Back end | In review |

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
- Plywood and other sheets get a rip-then-crosscut strip layout in 0.5.0 ([ST-02](ST-02_Sheets-to-buy.md)), which sets the sheet count. Sheets moved up from "later" because the file cabinet workbench (0.5) is cut from plywood.

## Releases in parts (combined requirements review, 2026-12-15)
One epic, released story by story as EP-Plan-Engine's change requests are, because Robert's release plan puts a simple layout in 0.5 (item 14), a sheet drawing in 0.8 (item 53) and the full optimizer after 1.0 (item 89). Each later part **builds on ST-01 and ST-02's layouts rather than replacing them**, so the cut list, shopping list and golden cases already built stay right.
- **0.5.0, simple layout (ST-01, ST-02):** first-fit packing on the shortest length that fits, and a sheet count from rip-then-crosscut strips. Computed on every configure, not cached.
- **0.8.0, sheet drawing (stories not written):** draws ST-02's `sheetLayout` for the cabinet plans, reusing the 0.5 board cutting diagram's drawing. Any change to how sheets are packed is a change request to ST-02 that updates the sheet counts in every golden case it touches; the drawing alone changes no count.
- **After 1.0, full optimizer (stories not written):** stock lengths the builder chooses (8, 10, 12, 16 ft) and mixed lengths to waste less, results cached by cut-list hash and reused across plans and builds. A change request to ST-01: the default stays the shortest-length-that-fits layout, so the "Boards" summary and existing golden cases don't change unless the builder picks other lengths.

## Not in this epic yet
The front-end pieces of 0.5 that read the layout have no stories: the cut list with letters (item 15), the shopping list (item 16) and the cutting diagram (item 23). They go in the epics that own those pages once Robert approves them.

## Stories

| ID | Title | Agent | Status |
|---|---|---|---|
| [ST-01](ST-01_Boards-to-buy-and-how-to-cut-them.md) | Boards to buy and how to cut each one, for release 0.5.0 | Back end | Backlog |
| [ST-02](ST-02_Sheets-to-buy.md) | Sheets to buy, from a simple strip layout, for release 0.5.0 | Back end | Backlog (needs ST-01, EP-Plan-Engine/CR-23) |

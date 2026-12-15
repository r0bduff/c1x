# EP-Cut-Optimizer

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Planned: first stories written for 0.5.0 |
| Branch | none: stories use their release branch (RP-D22) |
| Agents | Back end (+ a front-end story for the board layout view) |
| Key | `CO` |
| Design | platform design doc §5.9 |

## Why
Telling someone exactly which boards to buy and how to cut each one is the difference between a plan and a good plan. Static PDFs can't do it for your size.

## Already decided (from discussion)
- 1D cutting of dimensional lumber with blade kerf (⅛" default). In 0.5.0 every board of a stock is the shortest length that fits its longest part ([ST-01](ST-01_Boards-to-buy-and-how-to-cut-them.md) Req 1), so the layout always matches the "Boards" summary.
- Plan-agnostic: input is the list of cuts plus available stock; output is a per-board layout.
- Rips (e.g. tote wall rails from a 2x4) must be handled: two rails per board length.
- Plywood and other sheets get a rip-then-crosscut strip layout in 0.5.0 ([ST-02](ST-02_Sheets-to-buy.md)), which sets the sheet count.

## Later work (release plan to 1.0, review of 2026-12-15)
Planned, not written. Each one **builds on ST-01 and ST-02's layouts rather than replacing them**, so the cut list, shopping list and golden cases already built stay right.
- **0.8.0, sheet drawing** (release plan item 53): draws ST-02's `sheetLayout` for the cabinet plans, reusing the 0.5 board cutting diagram's drawing. Any change to how sheets are packed is a change request to ST-02 that updates the sheet counts in every golden case it touches; the drawing alone changes no count.
- **After 1.0, full optimizer** (release plan item 89): user-chosen stock lengths (8/10/12/16 ft), mixing lengths to waste less, and results cached by cut-list hash and reused across plans and builds (computed on demand). A change request to ST-01: the default stays the shortest-length-that-fits layout, so the "Boards" summary and existing golden cases don't change unless the builder picks other lengths.

## Stories

| ID | Title | Agent | Status |
|---|---|---|---|
| [ST-01](ST-01_Boards-to-buy-and-how-to-cut-them.md) | Boards to buy and how to cut each one, for release 0.5.0 | Back end | Backlog |
| [ST-02](ST-02_Sheets-to-buy.md) | Sheets to buy, from a simple strip layout, for release 0.5.0 | Back end | Backlog (needs ST-01, EP-Plan-Engine/CR-23) |

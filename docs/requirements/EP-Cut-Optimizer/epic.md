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
- 1D cutting of dimensional lumber, with blade kerf (⅛" default).
- Plan-agnostic: input is the list of cut parts plus the stock catalog; output is a per-board layout.
- Rips (e.g. tote wall rails from a 2x4) must be handled: two rails per piece.

## In two parts (0.5.0 card review, 2026-12-15)
This epic now ships in two parts, because Robert's release plan puts a simple layout in 0.5 (item 14) and the full optimizer after 1.0 (item 89):
- **0.5.0, simple layout (ST-01, ST-02):** every board of a stock at the shortest length the longest part fits (matching the "Boards" summary), first-fit packing, and a sheet count from rip-then-crosscut strips. Computed on every configure, not cached. Sheets moved up from "later" because the file cabinet workbench (0.5) is cut from plywood.
- **After 1.0, full optimizer (stories not written):** stock lengths the builder chooses (8, 10, 12, 16 ft) and mixed lengths, results cached by cut-list hash and reused across plans and builds, and the plywood cutting diagram's better layout (release plan item 53 draws sheets in 0.8).

So the epic can't wait to release as one unit: ST-01 and ST-02 release with 0.5.0, and the later stories release with whichever release takes them, as EP-Plan-Engine's CRs do.

## Not in this epic yet
The front-end pieces of 0.5 that read the layout have no stories: the cut list with letters (item 15), the shopping list (item 16) and the cutting diagram (item 23). They go in the epics that own those pages once Robert approves them.

## Stories

| ID | Title | Agent | Status |
|---|---|---|---|
| [ST-01](ST-01_Boards-to-buy-and-how-to-cut-them.md) | Boards to buy and how to cut each one, for release 0.5.0 | Back end | Backlog |
| [ST-02](ST-02_Sheets-to-buy.md) | Sheets to buy, from a simple strip layout, for release 0.5.0 | Back end | Backlog (needs ST-01, EP-Plan-Engine/CR-23) |

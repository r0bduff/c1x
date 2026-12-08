# EP-Cut-Optimizer

| Field | Value |
|---|---|
| Type | Platform epic |
| Status | Planned: stories not yet written |
| Branch | none: stories use their release branch (RP-D22) |
| Agents | Back end (+ a front-end story for the board layout view) |
| Key | `CO` |
| Design | platform design doc §5.9 |

## Why
Telling someone exactly which boards to buy and how to cut each one is the difference between a plan and a good plan. Static PDFs can't do it for your size.

## Already decided (from discussion)
- 1D cutting of dimensional lumber onto user-chosen stock lengths (8/10/12/16 ft), with blade kerf (⅛" default).
- Plan-agnostic: input is the list of cuts plus available stock; output is a per-board layout.
- Results cached by cut-list hash and reused across plans and builds (computed on demand, not precomputed).
- Rips (e.g. tote wall rails from a 2x4) must be handled: two rails per board length.
- Plywood sheet layouts are a later extension.

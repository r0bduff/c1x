# DF-009: A box outlines the saw and vac, and the saw shelf top clips through its laminate

| Field | Value |
|---|---|
| Status | Open |
| Severity | Major |
| Found in | EP-Model-Viewer/CR-19 (tool outline); EP-File-Cabinet-Workbench/CR-03 (saw station) |
| Found in build | 0.6.0-rc.63, UAT |
| Fixed in build | pending UAT |
| Found by | Robert |
| Golden case that should have caught it | none: drawing only, covered by viewer tests |
| Card fields | Front end · Sonnet · Size S · Release 0.6.0 · Depends on: none |

## Steps to reproduce
1. On UAT open the file cabinet workbench with the miter saw station (two boxes).
2. Look at the model around the saw and the shop vac, and at the saw shelf under the saw.

## Expected
1. No box is drawn around the saw or the vac, only the tools themselves.
2. The saw shelf shows a clean dark laminate top. The MDF under it never shows through, at any turn or zoom.

## Actual
1. A thin box (the tool's footprint, twelve edges) is drawn around each.
2. Brown streaks of the wood under it show through the laminate on the saw shelf.

## Fix notes
- The box is what CR-19 Requirement 3 asked for. Robert now wants it gone, and CR-19 is updated with this defect. While a tool's file has not arrived, the footprint box still stands in for it.
- The clipping cause is not confirmed. A likely one is that the laminate is so thin that it and the MDF fight for the same pixels. Check the counter tops too, which are built the same way.
- Done when both Expected lines hold at phone and desktop size, with screenshots, and a test named after DF-009 fails without the fix.
- **Box:** `tool-shapes.ts` no longer draws the twelve edges. The plain footprint box still shows until the file arrives.
- **Clipping, cause confirmed:** not the thin laminate. The workbench is a locked preview, which rounds sizes and positions to 1/2" (`LockedPreview.cs`), so the saw shelf's MDF and the laminate on it end at exactly the same height.
- **Clipping, fix:** the viewer's MDF material is pushed back a hair (`polygonOffset`), so the laminate wins the tie. It covers the counter tops too. The preview's numbers are unchanged.
- **Tests:** `DF009` in `viewer/cr19-tools.spec.ts` and `e2e/cr19-tools.spec.ts` (saw shelf seen from above and at 3D, no MDF-brown pixels, phone and desktop). The browser test failed on desktop before the fix.
- **Came back in 0.7.0-rc.34** (Robert, 2026-12-27): the redesigned plan page draws with `web/src/app/ink/ink-style.ts`, which pushed every material back equally, so the tie returned. MDF now steps back further there too. Test: `DF009` in `e2e/drawn-plan.spec.ts`, which fails without the fix.

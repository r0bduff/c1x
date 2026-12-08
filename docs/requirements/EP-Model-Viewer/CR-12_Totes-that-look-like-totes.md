# CR-12: Totes that look like real totes

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-02) |
| Agent | Front end |
| Status | Tracked on the board |
| Depends on | ST-02 (built the container shape this replaces) |
| Design refs | [decisions.md](decisions.md) MV-D9, MV-D17; `docs/design/SPEC.md` "3D viewer" ("charcoal tote bodies with orange lids"); brand tokens `--blade`, `--orange`; reference model [`reference/tote-models.html`](reference/tote-models.html) (Robert approved its look, 2026-12-08); EP-Plan-Engine PE-D6 (container hints) |

## Intent
To draw every container part as an artistic plastic tote, with a tapered charcoal body, raised side panels, a lip and a ribbed orange lid, so the user recognises the totes in their rack at a glance, because today they are plain boxes that make the model look unfinished.

## What changes
- **ST-02 said** (Requirement 4 and its implementation notes): a container is a charcoal body narrowing toward the bottom, from the floor to the lip, plus a plain full-size box for the lid from the lip up.
- **It now says:** a container is drawn with the shape in the reference model [`reference/tote-models.html`](reference/tote-models.html) ("panels" side style, the one used for Greenmade and custom totes): a tapered body with raised side panels and stacking skids, a lip flange, and a lid with a skirt, a recessed deck, a raised X-rib pattern and tie-down slots. Body colour `--blade`, lid `--orange`, for every container.
- Everything else ST-02 built for containers stays: the shape still comes only from the part's size and container hints, and a container whose hints don't fit is still drawn as a plain block.

## Definition of done
This story is complete when every tote in the 3D model on the home page and `/tote-wall` looks like the approved reference model, at every tote size, on a phone and on a desktop.

## Verified when
1. On `/tote-wall` in UAT, the default build's totes have charcoal bodies with raised side panels and orange lids with the X-rib pattern, like the reference model.
2. Turning the model close to a tote, every side panel lies flat on the wall; nothing floats or pokes out past the lid.
3. On a phone, the page still draws the model within 3 seconds, and tapping a tote still slides the whole tote (lid included) out.

## Requirements
1. **Shape** (reference model, "panels" style), all from the part's size and container hints (lip height, rim, bottom inset X and Z), nothing plan-specific:
   - **Body:** the footprint less the rim on each side, from the floor to the lip, narrowing by the bottom insets toward the floor, with rounded corners.
   - **Side panels:** two raised panels on each long side and two on each end, wider at the top than the bottom, from just under the lip to about 3 in above the floor. Each lies on the tapered wall at every height (the wall leans out as it rises; the panel leans with it).
   - **Stacking skids:** two low strips across the base.
   - **Lip flange:** a thin band at the lip, the full footprint.
   - **Lid:** from the lip to the top: a skirt over the lip, a recessed deck, then raised ribs (a perimeter frame, a centre rib, and an X in each half) and four tie-down slots.
2. **Inside the part's box.** Nothing drawn for a container goes outside its `min` and `size`: panels stand off the body but stay within the footprint (shrink the body to make room), and the lid is no bigger than the footprint. ST-02.AC1 keeps holding.
3. **Colours from the brand tokens:** body `--blade` (#232325), lid `--orange` (#F47A3C), the same for every container. Tie-down slots a dark shade so they read as holes.
4. **One object per tote.** A tote's pieces move together: load animation (`slide-in`), smooth updates (ST-07), and tap-to-slide-out with its pop-up (ST-10, if built) treat the whole tote as one part.
5. **Performance:** identical containers (same size and hints) share their geometry, so a 6-row, 8-bay rack draws within the existing 3-second phone budget (README "Phones first").
6. **Still generic:** no plan names, part ids, brand names or the word "tote" in the viewer code (ST-02.AC5 keeps holding).
7. Not in this change: other side styles (the ribbed and slotted-panel looks in the reference model) and a hint to choose between them; those come with the HDX, Commander and Member's Mark presets in a later change, once those totes are measured (EP-Tote-Wall TW-D17).

## Assumptions
- ST-02 is built: containers are drawn from container hints in `viewer/part-shapes.ts`.
- The engine sends container hints for every tote (EP-Plan-Engine ST-03; EP-Tote-Wall ST-02/ST-03), and the default build's fixture (`tote-wall-default.json`) is committed.
- The reference model's look is approved (Robert, 2026-12-08). Its exact numbers (panel depth, rib sizes) are a guide, not a spec; match the look.

## Acceptance criteria
1. **CR-12.AC1** Given the default tote wall fixture (TW-GC-01), when a container is drawn, then its pieces include a body, side panels (2 per long side, 2 per end), a lip flange and a lid with ribs, and the body and panels use the `--blade` colour and the lid the `--orange` colour.
2. **CR-12.AC2** Given containers at the smallest and largest custom tote sizes (EP-Tote-Wall TW-D13 ranges) and the Greenmade size, when drawn, then every side panel touches its wall: at the panel's top and bottom edge, the gap between the panel's inner face and the wall is under 0.02 in.
3. **CR-12.AC3** Given any container in the fixture and the custom sizes in AC2, when drawn, then the box around all its pieces equals the part's `min` and `size` (within 0.001 in), as ST-02.AC1.
4. **CR-12.AC4** Given the default build, when the totes are drawn, then all twenty share one set of geometries (one per piece), not twenty.
5. **CR-12.AC5** Given a container whose hints leave no room for a body and lid, when drawn, then it is still a plain block (ST-02.AC4 behaviour unchanged).
6. **CR-12.AC6** The viewer code still has no plan names, part ids, stock ids, brand names or the word "tote" (ST-02.AC5 test passes).
7. **CR-12.AC7** Browser tests, phone (375 × 812, touch) and desktop (1280 × 800): `/tote-wall` and the home page draw the default build with no console errors; on the phone the model is ready within 3 s.
8. **CR-12.AC8** Manual check, screenshots in the PR at both sizes: the default build on `/tote-wall` and a close-up of one tote beside the same angle in the reference model.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
(filled in by the build agent)

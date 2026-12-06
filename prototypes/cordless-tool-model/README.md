# Cordless tool organizer: 3D model prototype

Short design, approved by Robert on 2026-12-06. **Model only:** nothing here goes into `web/` or the site yet
(same rule as the tote wall). `generator.js` stands in for a future C# generator in `Plans.Core`.

## Intent

A wall-hung plywood organizer for cordless drills and drivers, plus their chargers and batteries. It fits C1X
because it resizes: the number of slots and the spacing between them follow your tools and your wall. Robert's
concept image is a common style of organizer sold as a plan on Etsy. **All the numbers here are our own**, not
that plan's.

## The build (bottom to top)

- **Slotted bottom:** one U-shaped slot per tool, open at the front, with a round end. The drill handle drops
  through the slot. The head sits on the panel and the battery hangs below the unit.
- **Dividers:** between neighbouring slots. They form the cubbies and hold up Shelf 2.
- **Shelf 2:** sits on the dividers and holds the chargers and batteries.
- **Shelf 1:** the top shelf.
- **Sides:** full height and depth. The top front corner is cut at an angle. The left side has a hole for a
  power-strip cord in the charger zone.
- **Backer:** full height between the sides. Screwed to the wall studs (instructions are later work).

## Inputs (defaults in brackets)

| Input | Default | Range | Note |
|---|---|---|---|
| `slots` | 6 | 2–12 | one tool each |
| `slotPitch` | 5″ | 4–8″ | centre to centre; match your widest tool |
| `depth` | 10″ | 8–14″ | overall, backer included |
| `cubbyHeight` | 9″ | 6–12″ | top of slotted bottom to underside of Shelf 2 |
| `chargerGap` | 7″ | 5–12″ | top of Shelf 2 to underside of Shelf 1 |
| `ply` | 0.75″ | 0.5–0.75″ | plywood thickness |

Fixed by Claude for now: slot width 1.75″ with a round end of the same size, slot length 6″ from the front edge,
side rise 3″ above Shelf 1, a 1.5″ cord hole, and the angled corner cut 2.25″ down and half the depth back.

Derived: overall width = `slots × slotPitch + ply`, so each bay's clear width is `slotPitch − ply`.
Overall height = `cubbyHeight + chargerGap + 3 × ply + 3″`.

## Parts and how they're described

Same part format as `../tote-wall-model/tote-wall-generator.js`: id, part number, role (`cut` or `reference`),
stock, length × width × thickness, world `min` and `size`, appearance, assembly style and step.

**One addition, flagged for the plan-engine spec (§5.3 says rectangular boxes only):** a part can carry
`features`, which are cuts made in the blank:

- `hole`: a round hole at (u, v) with a diameter.
- `slot`: a U-slot that opens from one edge, with a round end.
- `clip`: a triangular corner cut.

Each panel names its thickness axis (`faceAxis`). The other two world axes, in x → y → z order, are its (u, v)
face axes, measured from the part's `min`. The **cut list stays the rectangular blank**, and the viewer draws the
real shape. Whether this goes into the spec is still Robert's call.

The drills are `reference` parts (shown, never cut), each made of three boxes: head, handle and battery.

## Validation (data, not exceptions)

- Error: a slot reaches within 1″ of the backer.
- Error: slot width ≥ bay clear width (the slot would cut into a divider).
- Warning: bay clear width under 3.5″ (most drill heads won't fit).
- Warning: cubby height under the tool head plus 2″ of hand room.

## Files

- `generator.js`: `generateCordlessOrganizer(inputs)` returns `{ plan, inputs, parts, summary, messages }`.
- `viewer.html`: a standalone page that draws the model and has a slider for each input. It needs a local static
  server, because browsers block ES module imports from `file://`.

## Left open

Wall mounting (French cleat or screws through the backer), charger and battery reference models, a power strip,
sheet layout and a cut optimiser for plywood, and whether `features` becomes part of the plan-engine contract.

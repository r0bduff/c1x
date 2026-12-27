# File cabinet workbench: the approved 3D draft

`file-cabinet-workbench.draft.js` is the model file behind Robert's approved draft page, "File cabinet workbench: 0.6.0 plan draft" (Claude artifact `PVxGKKkNC4Zo9qrQ9QyXZ3`, version of 2026-12-18; his PC copy is named "... (approved)"). It is copied here unchanged so build agents can read it. It is reference material, not app code: nothing imports it.

CR-03 ports its cabinets' colours and hanging files into the generator; its miter saw and shop vac became the first library tool files (PE-D36), removed with version 1 (FC-D63). How to read it:

- Units are decimal inches; coordinates are the engine's (Y up, origin on the floor at the back left, X to the right, Z toward the builder).
- `part({ min, size, ... })` is one blank: `min` is its low corner, `size` its X, Y and Z extent.
- `shape`: `box`, `cylinder` (round along `axis`, diameter the other two sizes), `rounded` (a box with its edges rounded by `radius`) or `profile` (a flat outline in `profile.plane`, extruded across the box on the third axis; `plane: 'zy'` lists points as `[z, y]`; `holes` are outlines cut through it).
- `color` is the draft's own colour. The tool files keep them; CR-03 maps the cabinets' to engine looks.
- `g` is `geom()` near the top of the file. Its names match decisions.md's symbols: `D` box depth, `W` box width, `G` station width, `sd` saw drop, `H` counter height, `xa` and `xb` the station's left and right box faces, `ss` the saw shelf surface, `depth` the overall depth `D + bt`, `bt` the trim thickness. `P` is 23/32.
- `kind: 'gear'` is a reference part. `dropFrom` and `qa` are draft-page only; ignore them.

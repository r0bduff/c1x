# Power tool and battery wall: draft model

`power-wall.js` draws the settled plan (ST-01, ST-02, golden cases at 23/32) as a three.js model with the
21 build steps, letters A to L, the cut list and the hardware list. It is a review draft for Robert, not app code:
the generator in `Plans.Core` is built from the stories, and this file only has to agree with them.

- `plan(input)` returns the plan's numbers (sizes on the 1/16 grid, studs, validation, hardware, screws per step);
  a script checks it against every case in `docs/requirements/EP-Power-Wall/golden-cases.json` (no differences).
- `generate(input)` returns the parts (ST-01 Req 6 to 9) and the 21 steps with captions, checks, cautions,
  fasteners and views (ST-02).
- It runs in the C1X concept-model tooling (`c1x-research/concept-models`), which supplies `part()` and the viewer.

When the plan changes, change the story first, then this file, and rerun the check.

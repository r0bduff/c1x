# Power tool and battery wall: draft 2 model

`power-wall.js` draws draft 2 of the plan (Robert's review of 2026-12-17: a charger shelf that tilts toward you, no lower shelf, tools hanging through slots) as a three.js model with its 17 build steps, letters A to J, the cut list and the hardware list. It is a review draft, not app code: the generator in `Plans.Core` is built from the stories (ST-01, ST-02), and this file has to agree with them.

- `plan(input)` returns the plan's numbers (PW-D38 to PW-D41): sizes on the 1/16 grid, studs, validation, hardware and screws per step.
- `generate(input)` returns the parts (ST-01 Req 6 to 9) and the 17 steps with captions, checks, cautions, fasteners and views (ST-02).
- It runs in the C1X concept-model tooling (`c1x-research/power-wall-draft/` in the project files), which supplies `part()`, the viewer and the checks. `qa/golden-power-wall.mjs` there writes `docs/requirements/EP-Power-Wall/golden-cases.json` from this file (PW-D48), and `qa/qa.mjs` checks every size for collisions and floating parts.
- Steps 3 and 4 draw a crosscut-first sheet layout that holds only while the rack is at most 48" wide; which layout the plan uses waits on PW-D45.

When the plan changes, change the story first, then this file, then rerun both scripts.

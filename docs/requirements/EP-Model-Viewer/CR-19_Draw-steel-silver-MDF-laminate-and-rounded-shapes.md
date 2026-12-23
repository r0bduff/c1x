# CR-19: Draw library tools, steel, silver, MDF and laminate

| Field | Value |
|---|---|
| Epic | EP-Model-Viewer |
| Type | Change request (→ ST-02, CR-18) |
| Agent | Front end |
| Size | M |
| Release | 0.6.0 |
| Depends on | EP-Plan-Engine/CR-38 (tool parts, `GET /api/v1/tools/{id}`, the new looks, and its recorded test response) |
| Design refs | PE-D36 (the tool library), MV-D9 (look by appearance), PE-D8; Robert's approved workbench draft (EP-File-Cabinet-Workbench `reference/`) and its scene `c1x-scene.js` (rounded boxes, profiles, MDF); design system §9.3 Model viewer |

## Intent
To draw library tools from their stored models, loaded once and reused, and the new looks for parts plans still build, so the workbench's saw and vac look like the approved draft, its cabinets read as grey steel with silver pulls and its counter as dark laminate on MDF, because Robert's UAT review found the workbench drawn with outdated stand-ins in the wrong colours.

## What changes
- **ST-02 / CR-18** drew every part as a box or cylinder in a CR-18 colour, and drew `metal` only on hardware. The viewer now draws a **tool part** from its tool file, with the file's own colours and shapes, and draws `mdf`, `laminate`, `bright-metal`, and `metal` on reference parts.

## Already built, kept as is
`part-shapes.ts` (boxes, slots, holes, clips, bevels, cylinders, outlines), `container-shape.ts`, the colour table, framing, Watch it build, the exploded view and moving parts. Parts with none of the new values draw exactly as today.

## Definition of done
This change is complete when the recorded test plan's saw and vac draw from their tool files, turned the way they face, and its new looks draw in their colours, at phone and desktop size, and every other plan draws as before.

## Verified when
1. The recorded test plan shows the silver and orange sliding miter saw and the orange shop vac, the vac turned to face right.
2. Its `metal` box is mid grey, its `bright-metal` box bright silver, its `mdf` sheet brown and its `laminate` sheet near black.
3. The tote wall draws as before.

## Requirements
1. **Load once.** A small tool store fetches `GET /api/v1/tools/{id}` the first time a part names that tool and keeps the parsed file for the rest of the visit, shared by every viewer on every page; requests for the same id while one is in flight share it. Built geometry is cached per tool and version and reused for every placement (a clone of one group), so two saws cost one download and one build.
2. **While loading or if it fails.** Until the file arrives the part draws as its footprint box in the `reference-body` look, so framing and taps work from the start; the model replaces it in place when it arrives. If the request fails, the box stays and nothing else breaks (no error shown).
3. **Drawing a tool.** Each piece of the file draws in the tool's own space, then the whole group is turned to its `facing` (`+z` as stored; `-z` turned 180 degrees; `+x` a quarter turn so its front points along +X; `-x` the other way) and placed so the turned footprint fills the part's blank. Pieces:
   - `box`; `cylinder` along its `axis`, diameter the other two sizes, 24 segments; `rounded`: three.js `RoundedBoxGeometry` from `three/addons`, 3 segments, the piece's radius;
   - `profile`: a three.js `Shape` from its points in its `plane`, with its holes, extruded across the piece's box on the third axis, no bevel;
   - each in a standard material of the piece's `color`, `metalness` (default 0), `roughness` (default 0.6) and `opacity` (default 1, see-through below 1). Materials are shared per colour and finish.
   - Once the model is in, no outline is drawn around a tool (DF-009; it replaces the footprint outline first asked for here). The footprint box shows only until the file arrives.
4. **A tool is one part.** Tap and hover highlight the whole tool; "new this step" in Watch it build and the step player draws the whole tool in the orange it uses for new parts, and later steps in its own colours; the exploded view moves it as one; when the size changes it slides to its new place (tools never resize).
5. **Looks for built parts.** New rows in the colour table in `part-shapes.ts`, each with its source in a comment, as the existing rows have:
   | Look | Colour | Finish |
   |---|---|---|
   | `mdf` | #B39672 | flat, like the other wood looks |
   | `laminate` | #2B2D31 | roughness 0.35 |
   | `metal` on a reference part | the existing metal row (#8A8C90) | as hardware |
   | `bright-metal` | #C3C6CA | metalness 0.55, roughness 0.4 |
   A reference part with `metal` draws in metal; the fallback to wood stays only for cut and context parts.
6. **2D drawings.** `drawing-layout.ts` draws a cut part with `mdf` or `laminate` with the `sheet` paint (both are sheet goods), and a tool part as its footprint box with the `reference` paint.
7. **Performance.** The default workbench (EP-File-Cabinet-Workbench CR-03) still draws within 3 s on a mid-range phone (README, Phones first), counting the two tool downloads.
8. **Generic.** Nothing names a plan, a part id or a tool id.
9. **Tests.** Unit tests: two parts with one tool make one request and one geometry build; a failed request leaves the footprint box; each facing puts the turned model inside the part's blank (within 0.01 in); a profile piece's hole is open; each new look's colour; an `mdf` cut part in the drawing gets the sheet paint. A browser test draws the recorded test plan at 375 × 812 with touch and 1280 × 800, with the tool requests served from the recorded files; a unit test checks every part's drawn size and place (no picture comparisons: MV-D21).
10. Not in this change: the workbench's own parts (EP-File-Cabinet-Workbench CR-03); labels on tools; textures; tools that resize.

## Assumptions
- EP-Plan-Engine CR-38 is merged with its recorded test response, the two tool files and the regenerated client.

## Acceptance criteria
1. **CR-19.AC1** Given the recorded test plan, then exactly one request goes to each tool's address, however many viewers on the page show it.
2. **CR-19.AC2** Given the vac facing `+x`, then the drawn group's bounding box equals the part's blank within 0.01 in, and its hose (the pieces at the tool's front) is at the high-X side.
3. **CR-19.AC3** Given the saw, then its `handle` piece shows one hole: a ray through the hole's centre across the extrusion hits no part of the handle.
4. **CR-19.AC4** Given a tool part in the step that is playing, then every mesh of the tool draws in the "new this step" orange; at the next step, in the tool's own colours.
5. **CR-19.AC5** Given a tool request that fails, then the part draws as its footprint box in the `reference-body` look and the rest of the model draws.
6. **CR-19.AC6** Given the recorded test plan's `mdf` and `laminate` sheets and its `bright-metal` and `metal` reference boxes, then their materials use Req 5's colours.
7. **CR-19.AC7** Given 375 × 812 with touch and 1280 × 800, then the recorded test plan's draw finishes within the existing time limit.
8. **CR-19.AC8** Given the tote wall's recorded response, then every part is drawn at the size and place the response gives, within 0.01 in (MV-D21).

## Questions
(none)

## Implementation notes
**What was built** (all in `web/`)
- `viewer/tool-store.ts` (new): fetches a tool file once per visit (in-flight requests shared). A failed request isn't kept, so a later build asks again.
- `viewer/tool-shapes.ts` (new): draws a tool from its file (box, cylinder, rounded, profile), turned to its facing. The holder always holds the footprint outline; inside it is the model, or the footprint box until the file arrives.
- `viewer/model-stage.ts` swaps the box for the model when the file arrives, keeping a step or hover highlight. `viewer/part-shapes.ts` has the new looks and lets a reference part wear `metal`.
- `drawing/drawing-layout.ts`: `mdf` and `laminate` get the `sheet` paint. A tool was already drawn as its footprint box in the `reference` paint.

**Decisions the story left open**
- **Tap on a tool** (requirement 4): the whole tool glows until the next press. Nothing slides and no pop-up shows (labels on tools are out of scope). Before this, only containers answered a tap.
- **Still drawings** (build guide): a still is drawn once, so it waits for its tool files. If a request fails, the still shows the footprint box.
- **Geometry** is built once per tool and version in each 3D view (the guide's stills are separate views); the downloaded file is shared by all of them.
- **Screenshots:** the tools stand on the recorded plan's sheets and boxes and hide most of them, so a second top view shows the four new looks alone.

**Not done**
- Requirement 7 isn't proven on a real phone. The committed 3 s check uses the recorded test plan. The review timed the default workbench by hand, on a desktop PC with instant downloads: about 0.8 s, and 3.3 to 3.7 s with the processor slowed 4 times (one cold run took 5.9 s). The tote wall takes 3.0 to 3.3 s slowed the same way.

**Tests that prove each AC** (`viewer/cr19-tools.spec.ts` unless said)
- AC1: `CR19_AC1 …` there (one request, one geometry build) and in `web/e2e/cr19-tools.spec.ts` (a guide page with several viewers).
- AC2: `CR19_AC2 …` ×2 (the vac facing `+x`; every facing inside its blank).
- AC3: `CR19_AC3 …`. AC4: `CR19_AC4 …` ×2 (step player; Watch it build). AC5: `CR19_AC5 …`. AC6: `CR19_AC6 …` ×2 (3D colours; flat drawing).
- AC7: `CR19_AC7 …` in `web/e2e/cr19-tools.spec.ts`, phone and desktop.
- AC8: `CR19_AC8 …` in `viewer/recorded-builds.spec.ts`. It replaced the picture comparisons on 2026-12-22 (MV-D21).

**Sent back from review (CI):** the phone snapshot showed the default view because the viewer had stopped drawing. Its on-screen check read only the first of several reports delivered at once, so a stale "off screen" could stick. Fixed in `parts-scene.ts` and `parts-viewer.ts`; `CR19 the model keeps drawing …` in `web/e2e/cr19-tools.spec.ts` fails without the fix.

**Sent back a second time (CI):** the first shard of each size ran 1.4 (desktop) to 1.6 (phone) times slower than the same tests in another run that day. Phone passed the 10-minute limit, and `ST02_AC1` on desktop waited more than 5 s for the build page's step cards. Four of the slower spec files, run on one PC, took no longer with this change than without it. CI now splits each size into three shards (the limit is unchanged, ST-10.AC3), and `build-steps.spec.ts` waits up to 30 s for the cards. `CR21_AC3` also failed on the phone shard; the job was cut off before it said why, and it passed 26 of 26 reruns on the PC.

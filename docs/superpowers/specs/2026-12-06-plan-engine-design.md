# Plan engine platform: design

**Date:** 2026-12-06 · **Status:** Basis for requirements (`docs/requirements/`) · **Feeds:** EP-Plan-Engine, EP-Tote-Wall, EP-Configurator, EP-Builds-and-Guide, EP-Cut-Optimizer

Calls marked **(Claude's call)** were proposed by Claude and not explicitly discussed; Robert can overturn any of them.

---

## 1. Intent

C1X sells *fit*: woodworking plans you resize to your space and see in 3D before you cut. Static plan sellers (Woodsmith, ~$10–17 per PDF) can't resize; the one tote-rack calculator in the market (SnapFind) proves the idea works but offers one plan and two inputs. C1X wins on configurability and on having many plans.

This document designs the **platform** every plan runs on: how a plan is defined, how a user adjusts it, how the result is saved, and how it becomes an interactive build guide. The tote wall is the first plan, but nothing here is tote-wall specific, because more plans are coming soon and the platform must not need rework when they do.

Business shape (context, not built now): one plan (the tote wall) is free forever; the interactive guide is the product experience; later plans are sold.

## 2. Goals, non-goals, anti-goals

**Goals**
- A new plan is **one C# class plus reference data**. No front-end changes, no pipeline changes.
- Adjusting a plan feels immediate: stepped/typed inputs, model updates within a fraction of a second.
- "Generate plans for my model" produces an interactive guide on phone and tablet: bill of materials, cut list with part numbers, step-by-step assembly linked to highlighted parts in 3D, and progress tracking.
- Any saved build regenerates **identically** forever.
- Numbers never disagree between screens (one engine, one source of truth).

**Non-goals (for now)**
- Fixed-size precision projects (jigs, router lifts). C1X only does plans worth resizing to a space.
- Continuous sliders; metric units; non-rectangular blanks (angled or curved stock). Cuts inside a rectangular blank are supported.
- Accounts, payments, printable PDF, server-rendered 2D images. Designed for, not built.
- Working backward from a space ("fit within 8 ft") is a later epic; the contract leaves room for it.

**Anti-goals (would be failure even if it works)**
- Plan-specific code anywhere outside that plan's generator class (viewer, form, guide, cut list, optimizer must stay generic).
- Plan rules, formulas or the optimizer shipped to the browser. The browser gets results only; the rules stay server-side.
- Silently rejecting or altering a user's input without telling them.
- Fake data presented as real: unverified tote dimensions shown as fact, seeded reviews.

## 3. Constraints (from CLAUDE.md, unchanged)

- C# / current .NET, controller-based Web API, EF Core + PostgreSQL, xUnit; Angular + three.js.
- `Plans.Core` has no web or EF dependencies. Dependency direction: `Api → Core`, `Api → Data`, `Data → Core`.
- Internal units: `decimal` inches. Display rounds to nearest 1/16" in one tested formatter.
- Coordinates: Y up, origin = floor at back-left, X right along the wall, Z out into the room.
- Reference data (totes, lumber, later prices) in the DB; construction rules in C#.
- Validation returns data (errors block, warnings advise), never exceptions.
- Every push to `main` deploys; work merges via `epic/EP-<Name>` branches.

## 4. Approaches considered

**Where the engine runs**
- **A. Server computes everything (chosen).** Each input change calls the server; generated builds are saved and the guide is computed and cached server-side. One engine, one place; fits all existing decisions; steppers make the round trip a non-issue; keeps the rules private.
- B. Same C# engine also compiled to WebAssembly in the browser. Instant and offline, but a multi-MB runtime download on phones, two runtimes to keep in step, and the rules become downloadable. Its benefits only matter for sliders, which are out.
- Dropped: engine in TypeScript. Moves the core out of C# and breaks the Core-is-the-engine layout.

**How a plan is defined**
- **A. A C# class per plan, built from a shared kit (chosen).** Full flexibility, tested with golden cases; agents make code cheap to write.
- B. Plans as data (JSON/DB) run by a generic interpreter. No deploy for new plans, but the formula format grows into a home-made programming language that is hard to test and debug.

Robert's direction on A: **standardize as much as possible between plans**; plans differ only in how they calculate parts, and everything downstream is shared.

## 5. Design

### 5.1 The plan contract

Every plan implements one interface (name suggestion: `IPlanGenerator`) in `Plans.Core`:

| Member | Purpose |
|---|---|
| **Identity** | `Id` (`tote-wall`), `Version` (int), display name, `Status` (`live` / `coming`), `Access` (`free` / `paid`, unenforced until accounts exist), category. Later: skill level, time estimate, tools, images. |
| **Input schema** | The inputs this plan accepts (5.2). The front end builds the whole form from it. |
| **Validate(inputs)** | Returns errors (block) and warnings (advise) as data. |
| **Generate(inputs)** | Returns the standard result (5.3). The only place a plan calculates in its own way. |
| **Suggest(limits)** *(optional, later epic)* | Given space limits (e.g. max width 96"), returns recommended inputs. Plans that don't implement it don't show the option. |

Plans are registered in DI and listed by a catalog. `tote-wall@1` means plan `tote-wall`, version 1.

### 5.2 Input schema

Each input declares: key, label, group (e.g. "Size", "Spacing", "Tote"), type, unit, default, and for numbers min, max and **step**.

- **Types:** number, choice (fixed options), yes/no, **catalog reference** (e.g. a tote model chosen from the DB), and **repeating group** (a list of sub-inputs, e.g. drawers).
  - **Repeating groups (removed 2026-12-25, PE-D39):** defined in the contract now so plan #2 doesn't force a contract change; the generic front-end editor for them is built by a change request to EP-Configurator when the first plan needs it.
- **Optional inputs:** a number input may be optional (no default; empty means "not set"), e.g. ceiling height.
- **Conditional inputs (Claude's call):** any input may declare `visibleWhen` (another input's key and value). Hidden inputs are not validated, not put in the URL and not hashed. First use: tote model = "Custom" reveals the custom tote's dimension inputs.
- **Steps:** ¼" default; ½" for large dimensions. The plan chooses per input. Counts step by 1. Imperial only.
- **Snapping:** a typed value is snapped to the nearest step and the response says so ("30.3 → 30¼"). Out-of-range values are clamped the same way with a message. Never silently changed. **(Claude's call:** snapping happens on the server too, so the server is authoritative.)
- **Dimension kinds:** every dimension in a plan's requirements is classified as *user-set*, *derived*, *fixed by material* (board thickness, caster size, tote size) or *counted* (bays, bins). This is a requirements-writing discipline that tells the agent what may vary, not necessarily a code type.

### 5.3 The standard result

`Generate` returns the same shape for every plan:

- **Parts**: each is a rectangular, axis-aligned blank that may carry cuts (holes, U-slots, clipped corners; Robert, 2026-12-06). The cut list and optimizer use the blank; the viewer and guide draw the cuts. Fields: instance id (unique within the build, stable across resizes), **part number** (shared by identical parts, e.g. `R-01`, used in cut list, guide and 3D labels), name, role (`cut` = lumber to cut, `reference` = shown but not built, like the totes), stock reference (e.g. `2x4`, `2x4 ripped`, a tote model), length/width/thickness, position (minimum corner), orientation, and the assembly step that installs it.
  - **Orientation (Claude's call):** axis-aligned only, expressed as which part dimension (length, width, thickness) runs along which world axis. No arbitrary rotation.
  - **Cuts:** each has a type (`hole`, `slot`, `clip`) and is placed on the part's face in (u, v) coordinates from the part's minimum corner, along the two world axes other than the thickness axis.
  - **Part-number scheme (Claude's call, Robert to confirm):** a letter per part type assigned by the plan (U = upright, R = rail…) plus a two-digit number per distinct size; identical parts share a number.
- **Display hints (Claude's call, so the approved look survives a generic viewer):** each part carries an `appearance` from a fixed, plan-agnostic list (`lumber`, `lumber-treated`, `sheet`, `container`, `reference-body`, `reference-accent`, later `hardware`) and an optional `group` id joining the boxes of one reference object and an `assemble` style (`grow`, `drop`, `slide-in`). A `container` part may carry visual-only shape hints (lip height, rim, bottom taper) since reference parts are not cut. No plan names appear in the viewer.
- **Hardware**: purchased items with quantities (screws, lag bolts, casters).
- **Assembly steps**: ordered; each lists the part numbers it uses and has a text-template key. Step text and tips are drafted by an agent and edited by Robert; that authoring workflow is parked, and v1 may ship with plain generated step text.
- **Summary values**: shape is shared, content is per plan. Each is either a single labelled value (overall width, tote count; may be marked as headline) or a small labelled table (rail heights: Row / Rail top). This lets the generic configurator render the approved mockup.
- **Validation messages**: severity, code, input key (if any), message, and the values involved.

### 5.4 Shared kit and rules library

`Plans.Core` holds reusable building blocks and woodworking rules that any plan can call:

- **Kit pieces:** grown as plans need them, starting with what the tote wall needs. Later: carcass, shelf bay, drawer box, caster base.
- **Rules:** height vs ceiling, top-row reach height, height vs base (tip-over). Later: shelf span vs sag. Each returns validation messages, so plans get consistent warnings for free.
- **Units:** the 1/16" display formatter and input snapping, in one tested utility.

**Contract freeze gate:** before the contract is declared stable, a **paper test** maps a second plan (Robert's second prototype, or a scaled-down roll-around lumber cart) onto it, with no code. Anything that doesn't fit changes the contract then, while it's cheap. This is the first story of EP-Plan-Engine.

### 5.5 Reference data (DB, `Plans.Data`)

- **Tote models:** brand, model, store, nominal gallons, rim width, depth, height with lid, **bottom to underside of lip**, rim thickness, verification (who measured, when, verified or unverified), active/retired. Launch presets: **Greenmade 27 gal (Costco), verified from Robert's build, plus a custom tote** entered by the user. HDX (Home Depot), Commander (Lowe's) and Members Mark (Sam's) are added as each is measured **(Claude's recommendation; Robert has not confirmed)**. Brand and store names are shown; brand logos are not (trademark). The UI tells users to measure their own tote, since tote dimensions change between production runs.
- **Lumber stock:** nominal name, actual dimensions (2x4 = 1.5 × 3.5), treated or not, available lengths (8, 10, 12 ft). Later: prices.
- Engine code in Core receives reference data as plain values passed in, never via EF.
- **Reference rows are immutable (Claude's call).** A correction or re-measurement creates a new row and retires the old one; rows are never edited or deleted once a build may use them. Builds also **snapshot** the reference values they used (tote dimensions, lumber actuals) and the hash includes them, so a saved build regenerates identically even if the catalog changes. Custom tote dimensions are ordinary inputs.

### 5.6 API and pipeline

> **Proposed change, 2026-12-15 (waits on Robert's yes):** the `/builds` endpoints, the guide endpoint and its cache move after 1.0, with accounts (release plan item 85). Until then the address holds the build and the guide draws the configure response. See [EP-Builds-and-Guide](../../requirements/EP-Builds-and-Guide/epic.md).

All under `/api/v1`, documented in OpenAPI with a generated TypeScript client.

| Endpoint | Does | Stores |
|---|---|---|
| `GET /plans` | Catalog: identity of each plan | – |
| `GET /plans/{id}` | Latest version's identity + input schema (+ catalog options like tote models) | – |
| `POST /plans/{id}/configure` | Inputs → normalized inputs, input notices, parts, hardware, steps, summary, validation. Called on every input change (debounced). | nothing |
| `POST /builds` | "Generate plans for my model": saves plan id, version, inputs → returns short build id. Rejects inputs with blocking errors. | build record |
| `GET /builds/{id}` | The build record + configure result | – |
| `GET /builds/{id}/guide` | Bill of materials, cut list by part number, steps with part links, summary, hardware | cached |

- **Build record:** short id, plan id, plan version, inputs JSON, reference-data snapshot, hash, created time, **owner (nullable, empty until accounts exist)**. Identical inputs may reuse the same record **(Claude's call)**.
- **Caching:** guide results cached by build hash + guide pipeline version (5.7).
- **Rate limiting** on `configure` per visitor, so the engine can't be scraped by brute force.
- **Access check:** `Access = paid` is checked before generating a paid plan's guide once accounts exist; nothing enforces it before then.

### 5.7 Versioning

- A released plan version is **immutable**. Any change that alters outputs for some inputs ships as a new version (`tote-wall@2`); old versions stay in code so saved builds regenerate on the version they were made with.
- Golden cases are per version.
- **What is frozen per plan version (Claude's call):** parts, hardware, summary values and validation messages. Golden cases for every live version run in CI, so a change to the shared kit or rules that alters an old version's output fails the build. Shared code that would change an old version's output must instead be copied or branched for the new version.
- **What may improve over time:** guide presentation, i.e. 1/16" formatting, cut-list grouping, the optimizer's layouts and step text. The guide cache key therefore includes a **guide pipeline version** alongside the build hash, bumped whenever any of these change. Editing step text does not need a new plan version.
- New builds use the latest version; the guide shows which version a build uses.

### 5.8 Front end (summary; details in SPEC.md and front-end stories)

- **Configurator:** form generated from the schema; inputs live in the URL query while adjusting (shareable, no DB writes per click); 3D viewer fed from the parts list through one generic adapter using the display hints. `demo-tote-wall.ts` is deleted.
- **Generate:** "Generate plans for my model" calls `POST /builds` and routes to the guide at a short URL (e.g. `/b/{id}`).
- **Guide (phone-first, tablet-friendly):** overview (model, size, inputs, share link) · bill of materials · cut list (tap a part: count, size, details, highlighted in 3D) · assembly, one step per screen with that step's parts highlighted and earlier parts dimmed · large tap targets, screen kept awake, works with spotty Wi-Fi once loaded.
- **Progress:** cuts ticked and steps done, stored in `localStorage` keyed by build id. When accounts arrive, signing in copies device progress to the account.

### 5.9 Cut list and optimizer

- **v1 (EP-Builds-and-Guide):** plain cut list grouped by part number with quantity and 1/16" lengths, plus a simple stock count.
- **EP-Cut-Optimizer:** fits cuts onto chosen stock lengths (8/10/12 ft), accounting for blade kerf (⅛" default), and shows a per-board layout. The optimizer sees only the list of cuts and available stock, never the plan, so results are cached by the cut-list hash and reused across plans and builds. Plywood sheet layouts are a later extension of the same approach.

## 6. Epics and order

1. **EP-Plan-Engine (back end):** paper test → contract, part model, units/snapping/formatter, rules library, catalog/schema/configure endpoints, tote and lumber reference tables.
2. **EP-Tote-Wall (plan):** physical design sign-off by Robert, golden cases from Robert's real build, `tote-wall@1` generator. Model work comes before any website work for it.
3. **EP-Configurator (front end):** schema-driven form, viewer adapter, validation display, URL state.
4. **EP-Builds-and-Guide (both):** build records, guide endpoint, interactive guide, localStorage progress.
5. **EP-Cut-Optimizer (back end).**
6. **Later:** fit-within suggestions, print pack (PDF + server-rendered 2D views in the 3D style, a candidate paid add-on), accounts and paid plans, plan #2.

## 7. Changes to existing decisions

- **ADR 6 (config in URL):** still true while adjusting; generated plans add saved build records with short ids.
- **ADR 10 (PDF as paywall seam):** the interactive guide is now the product; the PDF becomes a stretch print pack, possibly paid.
- **ADR 1 (Part model):** extended with part numbers, role, axis-aligned orientation, display hints and step links.

## 8. Left to the builder

Class and file names; hashing algorithm and canonical JSON form; short-id format; cache store (in-memory vs DB table); debounce timing; rate-limit numbers; how the viewer adapter maps display hints to materials and animations, provided it contains no plan-specific code.

## 9. Still open (Robert)

- Tote wall physical design: proposed in `docs/requirements/EP-Tote-Wall/decisions.md`, awaiting sign-off.
- Which tote presets launch (recommendation: Greenmade + custom).
- Step text authoring workflow (agent drafts, Robert edits): parked.

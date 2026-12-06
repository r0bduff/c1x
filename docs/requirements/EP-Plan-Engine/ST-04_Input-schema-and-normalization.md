# ST-04: Input schema and normalization

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Story |
| Agent | Back end |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-02, Gate PE-G1 |
| Design refs | design doc §5.2; [decisions.md](decisions.md) PE-D3, PE-D4, PE-D10, PE-D11 |

## Intent
To let each plan declare its inputs once and have the platform clean up whatever the browser or a pasted link sends, so the user can adjust any plan from one generated form and always be told when a value was changed, because plans should only ever see clean, valid inputs and users should never be surprised.

## Definition of done
This story is complete when the system can take any plan's input declaration plus raw text values and return clean typed values with a notice for every value it changed, ignored or replaced.

## Verified when
1. Sending nothing gives every input its default with no notices.
2. Sending `gap=0.8` on a ¼" input gives `0.75` and a notice saying it was snapped.
3. Choosing "Custom" tote reveals the custom-size inputs; choosing a preset hides and ignores them.

## Requirements
1. **Input definition** (immutable): `Key` (camelCase, unique), `Label`, `Group`, `Order`, optional `Help`, `Type`, optional `VisibleWhen` (other key + required value), and by type:
   - **Number:** `Unit` (`in`, `count`), `Min`, `Max`, `Step`, `Default` (null only if `Optional`), `Optional`.
   - **Choice:** `Options` (value + label), `Default`.
   - **Bool:** `Default`.
   - **CatalogRef:** `Catalog` (e.g. `totes`), `AllowCustom` (adds reserved value `custom`), `Default`. Valid ids are supplied at normalization time.
   - **RepeatingGroup:** `Items` (nested definitions, no nested groups), `MinItems`, `MaxItems`, `DefaultItems`.
2. **Schema self-check** reports: duplicate keys; `VisibleWhen` naming a missing key, an impossible value, or an input that does not come **earlier** in `Order` (so visibility resolves in one pass and can't loop); number `Default`/`Max` off the step grid anchored at `Min`; `Min > Max`; default out of range; choice default not an option; `MinItems > MaxItems`.
3. **Raw inputs** are a string-keyed map of strings (URL query or JSON body); repeating-group items are a list of such maps.
4. **Normalizer** `Normalize(schema, raw, catalogOptions)` returns `NormalizedInputs` plus `InputNotice`s (`InputKey`, `Kind`, `Message`, `RawValue`, `UsedValue`), in schema order:
   1. **Hidden** (`VisibleWhen` false on the referenced input's normalized value): dropped, no notice.
   2. **Missing/empty:** default (or "not set" for optional numbers), no notice.
   3. **Unparseable** or unknown choice/catalog id: default, notice `Invalid`.
   4. **Numbers:** snap and clamp with ST-02; notice `Snapped` or `Clamped` when changed.
   5. **Unknown keys:** ignored, notice `Ignored`.
   6. **Repeating groups:** each item normalized with its item schema (notice keys like `drawers[2].height`); extra items truncated, missing items padded from defaults (notice `Clamped`).
5. **Typed access:** `GetNumber` (decimal?, null when optional and unset), `GetCount` (int), `GetChoice`, `GetBool`, `GetCatalogRef` (id or `custom`), `GetGroup` (list). Asking for a hidden or undeclared key is a programming error.
6. **Canonical form:** `ToCanonical()` gives a deterministic string map: keys sorted ordinally, numbers in invariant culture without trailing zeros (`0.75`, `5`), hidden inputs and unset optional numbers omitted, booleans as `true`/`false`, repeating-group fields flattened as `key[i].field` (i 0-based). Equivalent raw inputs give identical canonical forms. (Used later for URLs and build hashes.)
7. Not in this story: plan-specific validation, DB catalog lookups, HTTP binding.

## Assumptions
- ST-02 (formatter and snapper) is done.
- Gate PE-G1 is cleared and any contract change requests from the paper test are applied to this story first.
- PE-D10 (optional and conditional inputs) and PE-D11 (repeating groups now) stand.

## Acceptance criteria
1. **ST-04.AC1** A schema with each self-check problem reports each; a valid schema reports none.
2. **ST-04.AC2** An empty raw map gives every visible input its default and no notices.
3. **ST-04.AC3** `gap=0.8` on a ¼"-step input → 0.75 with one `Snapped` notice (raw `0.8`, used `0.75`).
4. **ST-04.AC4** `bays=abc` → default with an `Invalid` notice.
5. **ST-04.AC5** With `tote=greenmade-27`, raw values for inputs declaring `VisibleWhen tote=custom` are absent from the result and the canonical form, with no notices.
6. **ST-04.AC6** With `tote=custom`, those inputs are present (defaults if not sent).
7. **ST-04.AC7** An optional number with no raw value: `GetNumber` returns null and the canonical form omits it.
8. **ST-04.AC8** Unknown key `foo=1` → `Ignored` notice, key absent from the result.
9. **ST-04.AC9** A group with `MaxItems` 3 and 4 raw items keeps 3 with a `Clamped` notice; a bad item field yields a notice keyed `group[i].field`.
10. **ST-04.AC10** Raw maps differing only in key order and number spelling (`0.750` vs `.75`) give identical canonical forms.
11. **ST-04.AC11** A catalog ref id not in `catalogOptions` → default with an `Invalid` notice.

## Questions
(none)

## Implementation notes
(filled in by the build agent)

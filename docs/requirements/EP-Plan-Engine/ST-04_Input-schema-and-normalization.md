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
Open, none blocking. Each was built the most conservative way; the choice is noted in Implementation notes.

1. **An empty item list means "use the default".** Req 4.2 says missing *or empty* gets the default, so `drawers: []` gives `DefaultItems` items, not zero. Side effects: a user can't choose zero items when `DefaultItems > 0`, and zero items and "not sent" have the same canonical form (no keys). Is that right, or should an explicitly empty list mean zero items (and the canonical form carry an item count, e.g. `drawers.count`)?
2. **`DefaultItems` is a count.** Read as "how many items to start with"; every item gets its fields' own defaults. A plan can't yet say "start with three drawers of 4, 6 and 8 inches". Enough for plan #2?
3. **An item field's `VisibleWhen` can only name another field of the same item**, not a top-level input. Is that the intended scope?
4. **Fractions aren't parsed.** `30 1/4` or `30¼` in a raw value is `Invalid` (default used). The form will send decimals; should a hand-edited URL or a typed tape-measure value be accepted?
5. **Turning `key[i].field` back into items** (reading a canonical URL) isn't in this story: Req 3 gives items as a list of maps. Assumed to be HTTP binding in ST-08; worth stating there.
6. **Optional number with a default.** Req 1 allows `Optional` with a non-null `Default`; Req 4.2 gives missing/empty the default. So such an input always has a value and the user can't clear it. Built literally (default used). Should the self-check forbid `Optional` + `Default`, or should empty mean "not set" for optional numbers even when they have a default? (Raised by code review.)
7. **Carried over from ST-02:** `6.1` on a 0–6 ¼" input reports `Snapped`, not `Clamped` (ST-02 Req 3.3). The notice message reads "moved to the nearest 1/4\" step: 6\"", which is accurate but may surprise; same UX question as ST-02.

## Implementation notes
Built ahead of Gate PE-G1, stacked on ST-02 (branch `story/EP-Plan-Engine/ST-02`, merge that first). Nothing here depends on the part/result model (ST-03); the paper test's known misfits that touch inputs (plywood thickness ½–¾" by ⅛, an optional mounting height) fit the schema as is. If PE-G1 produces a CR to ST-04, it lands on this code.

**Files** (namespace `Plans.Core.Inputs`, no new references):
- `InputDefinition.cs`: `InputDefinition` (abstract record) and `NumberInput`, `ChoiceInput`, `BoolInput`, `CatalogRefInput`, `RepeatingGroupInput`; `VisibleWhen`, `ChoiceOption`, `InputType`, `NumberUnit` (`Inches` = `in`, `Count` = `count`). List properties copy what they're given (`[.. value]`), so a declared schema can't be changed afterwards.
- `InputSchema.cs`: `InputSchema` (inputs sorted by `Order`, ties keep declaration order) and its `Check()` self-check.
- `SchemaProblem.cs`: `SchemaProblem(InputKey, Kind, Message)` and `SchemaProblemKind`.
- `RawInputs.cs` (`Values`: key → text; `Groups`: key → list of item maps), `CatalogOptions.cs` (catalog → ids).
- `InputNormalizer.cs`: `InputNormalizer.Normalize(schema, raw, catalogOptions)` → `NormalizationResult(Inputs, Notices)`.
- `NormalizedInputs.cs`: typed getters and `ToCanonical()`. `InputNotice.cs`: `InputNotice` and `InputNoticeKind`.
- `InputValues.cs` (internal): the one place values are parsed from and written to text.

**`VisibleWhen` rules: per proposed CR-D (paper test), pending Gate PE-G1.** The ST-01 paper test (`paper-test.md` §6) proposes clarifications where ST-04 is silent; they are built as follows:
- An input whose `VisibleWhen` input is itself hidden is hidden (one pass, in `Order`). Test: `ST04_CRD_InputHiddenBehindAHiddenInputIsHidden` (A → B → C, values sent for B and C, no notices).
- `VisibleWhen` may only depend on a Choice, Bool or CatalogRef input; a Number or RepeatingGroup dependency is reported as `VisibleWhenUnsupportedType` (a new problem kind). Tests: `ST04_CRD_VisibleWhenOnANumberIsNotSupported`, `ST04_CRD_VisibleWhenOnARepeatingGroupIsNotSupported`.
- "Impossible value": Bool → anything but exactly `true`/`false`; Choice → not an option value; CatalogRef → `custom` when `AllowCustom` is off (or an empty value); other catalog ids are accepted.
- Comparison: the dependency's canonical string (as `ToCanonical` writes it) equals the required value, ordinal (case-sensitive). So `VisibleWhen("flag", "True")` can never match and is reported as impossible; a raw `TRUE` still normalizes to `true` and matches `"true"`. Test: `ST04_CRD_VisibleWhenComparesCanonicalStringsOrdinally`.
- Difference from ST-04's text: none conflict. ST-04 Req 2 lists "an impossible value" without defining it; CR-D's definition is used. My first draft also allowed number dependencies (compared numerically); that was removed for CR-D.

**Self-check** reports every Req 2 item, plus things that would otherwise crash or mislead at run time (kind `InvalidDefinition` unless noted): key not camelCase (`InvalidKey`), step ≤ 0, a required number with no default, a count with a non-whole `Min`/`Step` (`GetCount` returns `int`), a range too large for decimal arithmetic, a choice with no or duplicate option values, a catalog ref with no catalog or default or defaulting to `custom` without `AllowCustom`, `MinItems < 0`, `DefaultItems` outside the item range (`DefaultOutOfRange`), a group with no item fields, a nested group. Item fields are checked with the same rules and reported as `group[].field`. Grid alignment is checked with `%` before a `StepRange` is ever built (overflow caught), so an off-grid `Max` is reported as `OffStepGrid`, never thrown. Choice option values must also be non-empty (an empty value is "missing" to the normalizer, so it could never be chosen). A default outside the range is reported as `DefaultOutOfRange` even when it is huge (the grid arithmetic only runs on in-range defaults). "Earlier" means a strictly smaller `Order`, so equal `Order` is reported too.

**Normalizer choices:**
- An invalid schema is a programming error: `Normalize` throws `InvalidOperationException` listing the problems. So is a visible catalog ref whose catalog isn't in `catalogOptions` (`ArgumentException`); a hidden one doesn't need it. If a catalog ref's default isn't among the supplied ids it is still used (resolving ids to specs is ST-05's job).
- Raw text is trimmed; empty or whitespace-only is "missing". Numbers: invariant culture, digits with an optional sign and decimal point (`.75`, `0.750`, `+1`); no thousands separators, exponents or fractions; too large for decimal is `Invalid`. Bools: `true`/`false` in any letter case. Choice values, catalog ids and keys: exact, case-sensitive.
- `VisibleWhen` compares against the referenced input's *normalized* value (see CR-D above). So with `tote=nope` (invalid, falls back to the preset default) the custom inputs stay hidden.
- Notices come in schema order; within a group, the item-count notice first, then each item's notices; then unknown keys sorted ordinally (values, then groups). `RawValue` is the text as sent; `UsedValue` is the canonical text (null for `Ignored` and for an optional number left unset). Item-count notices use counts (`"4"` → `"3"`). Messages start with the input's label (`Drawers 3, Height: …`) and show lengths in tape-measure form via `InchFormatter` (`0.8 was moved to the nearest 1/4" step: 3/4"`).
- `custom` is reserved in every catalog: with `AllowCustom` off it is `Invalid` even if a catalog offered an id `custom` (Req 1: `AllowCustom` "adds reserved value `custom`").
- Notice messages show lengths as tape-measure fractions only when exact; a value or step that isn't a whole number of sixteenths is shown as a decimal (`0.1"`), so a 0.1" step never reads as `1/8"`.
- Shape mismatches: a group key sent as a single value (non-empty; an empty one is just "missing"), or a single-value key sent as a list, gives an `Invalid` notice and that entry is disregarded (the input is normalized from the right-shaped entry, or its default).
- Groups: absent or empty list → `DefaultItems` items with field defaults, no notice (Question 1). More than `MaxItems` → first `MaxItems` kept; fewer than `MinItems` → padded with default items; one `Clamped` notice either way. Each item is normalized like the top level, with notice keys `group[i].field`. Unknown item fields are `Ignored` (`drawers[0].colour`).
- **Typed access:** undeclared key → `ArgumentException`; hidden key, or the wrong getter for the type (including `GetCount` on an inches input) → `InvalidOperationException`; `GetCount` on an unset optional count → `InvalidOperationException` (use `GetNumber`).
- **Canonical form:** a read-only dictionary that enumerates in ordinal key order. Numbers use format `0.############################` (no trailing zeros, never exponent notation, never `-0`). Group fields are `key[i].field`, so `drawers[10]` sorts before `drawers[2]`; still deterministic, as Req 6 asks for ordinal order.

**Proving the tests can fail** (each mutation made, tests run, code restored):
- Snapping integration (`Normalize` returns the parsed value instead of the snapped one): 8 tests fail, incl. AC3, AC6, clamping and round-trip.
- Hidden-input dropping (`VisibleWhen` ignored): 12 tests fail, incl. AC5 (both), AC9, hidden groups and item fields; repeated after the CR-D rewrite of the comparison: 10 fail.
- Every test added for CR-D and the code-review fixes was run against the code before its fix: 9 failed for the expected reason; the chain and canonical-comparison tests already passed (CR-D: "if ST-04's implementation already behaves this way, the CR only adds tests").
- Canonical form (numbers written with `ToString()`, keeping trailing zeros): 4 tests fail, incl. AC7 and the AC10 trailing-zero test. (The AC10 key-order test alone survives this mutation because snapping already rebuilds values as `Min + k × Step`; the dedicated trailing-zero test covers it.)

| AC | Proven by |
|---|---|
| ST-04.AC1 | `InputSchemaCheckTests.ST04_AC1_SchemaWithEveryProblemReportsEach`, `ST04_AC1_ValidSchemaReportsNoProblems`; each problem alone in the `ST04_Req2_*` tests |
| ST-04.AC2 | `InputNormalizerTests.ST04_AC2_EmptyRawGivesEveryVisibleInputItsDefaultAndNoNotices` |
| ST-04.AC3 | `InputNormalizerTests.ST04_AC3_QuarterStepInputSnapsWithOneNotice` |
| ST-04.AC4 | `InputNormalizerTests.ST04_AC4_UnparseableNumberUsesTheDefaultWithAnInvalidNotice` (`abc`, `1,5`, `1e2`, `5 bays`) |
| ST-04.AC5 | `InputNormalizerTests.ST04_AC5_HiddenInputsAreDroppedWithNoNotices`, `ST04_AC5_InputsHiddenByAnInvalidReferenceAreDroppedToo`; `NormalizedInputsTests.ST04_AC5_HiddenInputsAreOmittedFromCanonical` |
| ST-04.AC6 | `InputNormalizerTests.ST04_AC6_CustomToteRevealsTheCustomInputsWithDefaults` |
| ST-04.AC7 | `NormalizedInputsTests.ST04_AC7_UnsetOptionalNumberIsNullAndOmittedFromCanonical` (+ `ST04_AC7_SetOptionalNumberAppearsInCanonical`) |
| ST-04.AC8 | `InputNormalizerTests.ST04_AC8_UnknownKeyIsIgnoredWithANotice`, `ST04_AC8_UnknownGroupIsIgnoredWithANotice` |
| ST-04.AC9 | `InputNormalizerTests.ST04_AC9_ExtraItemsAreTruncatedWithAClampedNotice`, `ST04_AC9_BadItemFieldIsNoticedWithItsItemKey` |
| ST-04.AC10 | `NormalizedInputsTests.ST04_AC10_KeyOrderAndNumberSpellingDoNotChangeTheCanonicalForm`, `ST04_AC10_SnappedValuesHaveNoTrailingZeros` |
| ST-04.AC11 | `InputNormalizerTests.ST04_AC11_CatalogIdNotOfferedUsesTheDefaultWithAnInvalidNotice` |

**Code review (medium)** found, and these were fixed test-first: an empty value under a group's key gave an `Invalid` notice (now "missing", no notice); notice text showed non-sixteenth steps as the nearest fraction; a huge out-of-range default was misreported as "range too large"; empty choice option values passed the self-check. Not changed: optional number with a default can't be cleared (literal reading of Req 1/4.2; Question 6); `custom` reserved even if a catalog offers it (Req 1 says reserved); `CatalogOptions`'s constructor takes `IReadOnlyDictionary<string, IEnumerable<string>>`, so a caller with `Dictionary<string, List<string>>` must project it (`.ToDictionary(p => p.Key, p => (IEnumerable<string>)p.Value)`); left for ST-05 to reshape if it's awkward there. A first review run looked at the lead's checkout rather than this worktree and only commented on `epic.md` statuses (ST-04 started ahead of PE-G1 and stacked on ST-02, both by the lead's choice); nothing to fix here.

Requirement details the ACs don't name are tested as `ST04_Req<n>_*` (self-check items, canonical booleans and `key[i].field`, getters throwing on hidden, undeclared and wrong-type keys, `VisibleWhen` ordering and chains, padding, shape mismatches, notice order, absurd numbers). ST-04 has no golden cases in `golden-cases.json`; the sample schema lives in `tests/Plans.Core.Tests/Inputs/SampleSchema.cs`.

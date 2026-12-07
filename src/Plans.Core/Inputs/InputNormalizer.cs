using Plans.Core.Units;

namespace Plans.Core.Inputs;

/// <summary>Clean typed values plus a notice for everything that was changed, ignored or replaced.</summary>
public sealed record NormalizationResult(NormalizedInputs Inputs, IReadOnlyList<InputNotice> Notices);

/// <summary>
/// Turns whatever the browser sent into clean, typed values a plan can trust (ST-04 Req 4),
/// and says what it changed: inputs are never silently altered (PE-D4). Pure and
/// deterministic: the same schema, raw inputs and catalog options always give the same result.
/// </summary>
public static class InputNormalizer
{
    /// <summary>
    /// Normalizes <paramref name="raw"/> against <paramref name="schema"/>, in schema order:
    /// hidden inputs are dropped silently; missing or empty values get their default; values
    /// that can't be read get their default with an <see cref="InputNoticeKind.Invalid"/>
    /// notice; numbers are snapped and clamped (ST-02); keys the schema doesn't declare get an
    /// <see cref="InputNoticeKind.Ignored"/> notice; repeating groups are truncated or padded to
    /// their item limits and each item is normalized the same way.
    /// </summary>
    /// <exception cref="InvalidOperationException">The schema fails its self-check (a bug in the plan).</exception>
    /// <exception cref="ArgumentException">A visible catalog ref's catalog is missing from <paramref name="catalogOptions"/> (a bug in the caller).</exception>
    public static NormalizationResult Normalize(InputSchema schema, RawInputs raw, CatalogOptions catalogOptions)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(raw);
        ArgumentNullException.ThrowIfNull(catalogOptions);

        var problems = schema.Check();
        if (problems.Count > 0)
            throw new InvalidOperationException(
                "The input schema fails its self-check: " +
                string.Join("; ", problems.Select(p => $"{p.InputKey}: {p.Message}")));

        var notices = new List<InputNotice>();
        var inputs = new Level(schema, catalogOptions, notices, keyPrefix: "", labelPrefix: "")
            .Normalize(raw.Values, raw.Groups);
        return new NormalizationResult(inputs, notices);
    }

    /// <summary>One schema level: the top-level inputs, or the fields of one group item.</summary>
    private sealed class Level(InputSchema schema, CatalogOptions catalogs, List<InputNotice> notices,
        string keyPrefix, string labelPrefix)
    {
        public NormalizedInputs Normalize(
            IReadOnlyDictionary<string, string> values,
            IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>? groups)
        {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);

            foreach (var input in schema.Inputs)
            {
                // 4.1 Hidden: dropped, no notice. The self-check guarantees the referenced input
                // comes earlier, so its value (or its absence, if it's hidden too) is already known.
                if (input.VisibleWhen is { } visibleWhen && !IsMet(visibleWhen, result))
                    continue;

                values.TryGetValue(input.Key, out var rawText);
                List<IReadOnlyDictionary<string, string>>? rawItems = null;
                if (groups is not null && groups.TryGetValue(input.Key, out var sentItems))
                    rawItems = [.. sentItems ?? []];

                if (input is RepeatingGroupInput group)
                {
                    if (!string.IsNullOrWhiteSpace(rawText))   // empty counts as missing (4.2)
                        Notice(input, InputNoticeKind.Invalid, rawText, null,
                            $"expects a list of items, not the single value \"{rawText}\", so the value was ignored.");
                    result[input.Key] = NormalizeGroup(group, rawItems);
                }
                else
                {
                    result[input.Key] = NormalizeSingle(input, rawText);
                    if (rawItems is not null)
                        Notice(input, InputNoticeKind.Invalid, $"{rawItems.Count} items", null,
                            "expects a single value, not a list of items, so the list was ignored.");
                }
            }

            // 4.5 Unknown keys: ignored with a notice, after the declared inputs, sorted so the
            // order doesn't depend on how the caller's dictionary happens to enumerate.
            foreach (var key in values.Keys.Order(StringComparer.Ordinal))
                if (!schema.TryGet(key, out _))
                    NoticeForKey(key, InputNoticeKind.Ignored, values[key], null,
                        $"\"{key}\" isn't an input of this plan, so it was ignored.");
            if (groups is not null)
                foreach (var key in groups.Keys.Order(StringComparer.Ordinal))
                    if (!schema.TryGet(key, out _))
                        NoticeForKey(key, InputNoticeKind.Ignored, $"{groups[key]?.Count ?? 0} items", null,
                            $"\"{key}\" isn't an input of this plan, so it was ignored.");

            return new NormalizedInputs(schema, result);
        }

        /// <summary>
        /// The referenced input's canonical text equals the required value, ordinally (proposed
        /// CR-D, pending PE-G1). If it is hidden itself it has no value, so this input is hidden
        /// too: visibility chains resolve in one pass because references always come earlier.
        /// </summary>
        private static bool IsMet(VisibleWhen visibleWhen, Dictionary<string, object?> resolved) =>
            resolved.TryGetValue(visibleWhen.Key, out var value)
            && value is decimal or bool or string
            && string.Equals(InputValues.Format(value), visibleWhen.Value, StringComparison.Ordinal);

        private object? NormalizeSingle(InputDefinition input, string? rawText)
        {
            // 4.2 Missing or empty (whitespace counts as empty): the default, no notice.
            var text = rawText?.Trim();
            var sent = !string.IsNullOrEmpty(text);

            switch (input)
            {
                case NumberInput number:
                    if (!sent)
                        return number.Default;
                    if (!InputValues.TryParseNumber(text!, out var parsed))
                    {
                        InvalidNotice(input, rawText!, number.Default, "isn't a number");
                        return number.Default;
                    }
                    // 4.4 Snap and clamp with ST-02.
                    var snap = StepSnapper.Snap(parsed, number.Range);
                    if (snap.Notice != SnapNotice.None)
                        SnapNoticeFor(number, rawText!, parsed, snap);
                    return snap.Value;

                case ChoiceInput choice:
                    if (!sent)
                        return choice.Default;
                    if (choice.Options.Any(o => o.Value == text))
                        return text;
                    InvalidNotice(input, rawText!, choice.Default, "isn't one of the options");
                    return choice.Default;

                case BoolInput flag:
                    if (!sent)
                        return flag.Default;
                    if (InputValues.TryParseBool(text!, out var value))
                        return value;
                    InvalidNotice(input, rawText!, flag.Default, "isn't true or false");
                    return flag.Default;

                case CatalogRefInput catalogRef:
                    if (!catalogs.Has(catalogRef.Catalog))
                        throw new ArgumentException(
                            $"No options were supplied for catalog \"{catalogRef.Catalog}\" (input \"{KeyOf(input)}\").", "catalogOptions");
                    if (!sent)
                        return catalogRef.Default;
                    if (text == CatalogRefInput.Custom ? catalogRef.AllowCustom : catalogs.Contains(catalogRef.Catalog, text!))
                        return text;
                    InvalidNotice(input, rawText!, catalogRef.Default, $"isn't an available {catalogRef.Catalog} option");
                    return catalogRef.Default;

                default:
                    throw new InvalidOperationException($"Unknown input type {input.GetType().Name}.");
            }
        }

        private IReadOnlyList<NormalizedInputs> NormalizeGroup(RepeatingGroupInput group,
            List<IReadOnlyDictionary<string, string>>? rawItems)
        {
            // 4.2 Missing or empty: DefaultItems items, each with its fields' defaults, no notice.
            if (rawItems is null || rawItems.Count == 0)
                rawItems = [.. Enumerable.Repeat(Empty, group.DefaultItems)];

            // 4.6 Too many: keep the first MaxItems. Too few: pad with defaults.
            var sentCount = rawItems.Count;
            if (sentCount > group.MaxItems)
            {
                rawItems.RemoveRange(group.MaxItems, sentCount - group.MaxItems);
                Notice(group, InputNoticeKind.Clamped, Count(sentCount), Count(group.MaxItems),
                    $"{sentCount} items is more than the maximum of {group.MaxItems}, so the extra items were dropped.");
            }
            else if (sentCount < group.MinItems)
            {
                rawItems.AddRange(Enumerable.Repeat(Empty, group.MinItems - sentCount));
                Notice(group, InputNoticeKind.Clamped, Count(sentCount), Count(group.MinItems),
                    $"{sentCount} items is fewer than the minimum of {group.MinItems}, so items with default values were added.");
            }

            var itemSchema = schema.ItemSchema(group.Key);
            var items = new List<NormalizedInputs>(rawItems.Count);
            for (var i = 0; i < rawItems.Count; i++)
            {
                var item = new Level(itemSchema, catalogs, notices,
                    keyPrefix: $"{KeyOf(group)}[{i}].", labelPrefix: $"{labelPrefix}{group.Label} {i + 1}, ");
                items.Add(item.Normalize(rawItems[i] ?? Empty, groups: null));
            }
            return items.AsReadOnly();
        }

        private void SnapNoticeFor(NumberInput number, string rawText, decimal parsed, SnapResult snap)
        {
            var used = Display(number, snap.Value);
            var message = snap.Notice == SnapNotice.Snapped
                ? $"{rawText.Trim()} was moved to the nearest {Display(number, number.Step)} step: {used}."
                : parsed < number.Min
                    ? $"{rawText.Trim()} is below the minimum, so {used} was used."
                    : $"{rawText.Trim()} is above the maximum, so {used} was used.";
            var kind = snap.Notice == SnapNotice.Snapped ? InputNoticeKind.Snapped : InputNoticeKind.Clamped;
            Notice(number, kind, rawText, InputValues.FormatNumber(snap.Value), message);
        }

        private void InvalidNotice(InputDefinition input, string rawText, object? used, string why)
        {
            var outcome = used is null
                ? "so it was left unset"
                : $"so the default, {Display(input, used)}, was used";
            Notice(input, InputNoticeKind.Invalid, rawText, used is null ? null : InputValues.Format(used),
                $"\"{rawText}\" {why}, {outcome}.");
        }

        private void Notice(InputDefinition input, InputNoticeKind kind, string? rawValue, string? usedValue, string message) =>
            notices.Add(new InputNotice(KeyOf(input), kind, $"{labelPrefix}{input.Label}: {message}", rawValue, usedValue));

        private void NoticeForKey(string key, InputNoticeKind kind, string? rawValue, string? usedValue, string message) =>
            notices.Add(new InputNotice(keyPrefix + key, kind, labelPrefix + message, rawValue, usedValue));

        private string KeyOf(InputDefinition input) => keyPrefix + input.Key;

        /// <summary>A value as the user reads it: tape-measure inches, option labels.</summary>
        private static string Display(InputDefinition input, object value) => (input, value) switch
        {
            // Tape-measure form only when it's exact; a 0.1" step would otherwise read as 1/8".
            (NumberInput { Unit: NumberUnit.Inches }, decimal inches) when inches % Sixteenth == 0 => InchFormatter.Format(inches),
            (NumberInput { Unit: NumberUnit.Inches }, decimal inches) => InputValues.FormatNumber(inches) + "\"",
            (ChoiceInput choice, string option) => choice.Options.First(o => o.Value == option).Label,
            _ => InputValues.Format(value),
        };

        private const decimal Sixteenth = 0.0625m;

        private static string Count(int items) => InputValues.FormatNumber(items);
    }

    private static readonly IReadOnlyDictionary<string, string> Empty = new Dictionary<string, string>();
}

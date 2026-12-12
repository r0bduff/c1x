namespace Plans.Core.Inputs;

/// <summary>
/// A plan's inputs, sorted by <see cref="InputDefinition.Order"/> (ties keep declaration order).
/// Building a schema never fails, so that <see cref="Check"/> can report every problem at once;
/// the normalizer refuses a schema that has problems.
/// </summary>
public sealed class InputSchema
{
    private readonly Dictionary<string, InputDefinition> _byKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, InputSchema> _itemSchemas = new(StringComparer.Ordinal);
    private readonly Lazy<IReadOnlyList<SchemaProblem>> _problems;

    public InputSchema(IEnumerable<InputDefinition> inputs, IEnumerable<string>? collapsedGroups = null)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        CollapsedGroups = [.. collapsedGroups ?? []];

        // OrderBy is a stable sort, so equal Orders keep the order the plan declared them in.
        Inputs = [.. inputs.OrderBy(i => i.Order)];

        foreach (var input in Inputs)
        {
            if (input.Key is null || !_byKey.TryAdd(input.Key, input))
                continue;   // duplicates: the first wins here; Check reports the rest
            if (input is RepeatingGroupInput group)
                _itemSchemas[input.Key] = new InputSchema(group.Items);
        }

        _problems = new(() => SchemaCheck.Run(this));
    }

    /// <summary>The inputs in form order: the order they're normalized and their notices reported in.</summary>
    public IReadOnlyList<InputDefinition> Inputs { get; }

    /// <summary>The groups the plan starts collapsed (CR-19). A group not listed is open.</summary>
    public IReadOnlyList<string> CollapsedGroups { get; }

    /// <summary>Every group an input uses, in form order (the group of the lowest-<c>Order</c> input first), with its collapsed flag.</summary>
    public IReadOnlyList<InputGroup> Groups =>
        [.. Inputs.Select(i => i.Group).Distinct(StringComparer.Ordinal).Select(g => new InputGroup(g, CollapsedGroups.Contains(g)))];

    /// <summary>
    /// Every problem in the declaration (ST-04 Req 2), in form order; empty when the schema is
    /// usable. Run at startup (ST-05) so a broken plan fails registration, not a user's request.
    /// </summary>
    public IReadOnlyList<SchemaProblem> Check() => _problems.Value;

    internal bool TryGet(string key, out InputDefinition definition) => _byKey.TryGetValue(key, out definition!);

    /// <summary>The schema each item of a repeating group is normalized with.</summary>
    internal InputSchema ItemSchema(string groupKey) => _itemSchemas[groupKey];
}

/// <summary>A form section and whether it starts collapsed under "More options" (CR-19).</summary>
public sealed record InputGroup(string Name, bool Collapsed);

/// <summary>The rules behind <see cref="InputSchema.Check"/>.</summary>
internal static class SchemaCheck
{
    public static IReadOnlyList<SchemaProblem> Run(InputSchema schema)
    {
        var problems = new List<SchemaProblem>();
        CheckLevel(schema, keyPrefix: "", isItemLevel: false, problems);
        foreach (var name in schema.CollapsedGroups.Where(n => schema.Inputs.All(i => i.Group != n)))
            problems.Add(new(name, SchemaProblemKind.InvalidDefinition, $"Collapsed group \"{name}\" isn't used by any input."));
        return problems;
    }

    private static void CheckLevel(InputSchema schema, string keyPrefix, bool isItemLevel, List<SchemaProblem> problems)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var input in schema.Inputs)
        {
            var path = keyPrefix + input.Key;
            void Report(SchemaProblemKind kind, string message) => problems.Add(new(path, kind, message));

            if (!IsCamelCase(input.Key))
                Report(SchemaProblemKind.InvalidKey, $"Key \"{input.Key}\" must be camelCase: a lowercase letter, then letters and digits.");
            else if (!seen.Add(input.Key))
                Report(SchemaProblemKind.DuplicateKey, $"Key \"{input.Key}\" is declared more than once.");

            if (input.VisibleWhen is { } visibleWhen)
                CheckVisibleWhen(schema, input, visibleWhen, Report);

            switch (input)
            {
                case NumberInput number:
                    CheckNumber(number, Report);
                    break;
                case ChoiceInput choice:
                    CheckChoice(choice, Report);
                    break;
                case CatalogRefInput catalogRef:
                    CheckCatalogRef(catalogRef, Report);
                    break;
                case RepeatingGroupInput group when isItemLevel:
                    Report(SchemaProblemKind.InvalidDefinition, "A repeating group's items can't contain another repeating group.");
                    break;
                case RepeatingGroupInput group:
                    CheckGroup(schema, group, path, Report, problems);
                    break;
            }
        }
    }

    private static void CheckVisibleWhen(InputSchema schema, InputDefinition input, VisibleWhen visibleWhen,
        Action<SchemaProblemKind, string> report)
    {
        if (!schema.TryGet(visibleWhen.Key ?? "", out var referenced))
        {
            report(SchemaProblemKind.VisibleWhenMissingKey, $"VisibleWhen names \"{visibleWhen.Key}\", which isn't declared here.");
            return;
        }

        // Strictly earlier: visibility then resolves in one pass, in Order, and can never loop.
        if (referenced.Order >= input.Order)
            report(SchemaProblemKind.VisibleWhenNotEarlier,
                $"VisibleWhen names \"{visibleWhen.Key}\" (Order {referenced.Order}), which must come before this input (Order {input.Order}).");

        // Proposed CR-D (pending PE-G1): only inputs with a small set of text values can be
        // depended on, so "impossible" can be decided here and comparison is plain text.
        if (referenced is not (ChoiceInput or BoolInput or CatalogRefInput))
            report(SchemaProblemKind.VisibleWhenUnsupportedType,
                $"VisibleWhen names \"{visibleWhen.Key}\", a {referenced.Type} input; it may only depend on a Choice, Bool or CatalogRef.");
        else if (!CanHaveValue(referenced, visibleWhen.Value))
            report(SchemaProblemKind.VisibleWhenImpossibleValue,
                $"VisibleWhen asks for {visibleWhen.Key} = \"{visibleWhen.Value}\", a value it can never have.");
    }

    /// <summary>
    /// Could the referenced input's canonical text ever equal <paramref name="value"/>? The
    /// normalizer compares ordinally with the canonical form, so this checks the same way.
    /// </summary>
    private static bool CanHaveValue(InputDefinition input, string? value) => input switch
    {
        BoolInput => value is "true" or "false",
        ChoiceInput choice => choice.Options.Any(o => o.Value == value),
        // Catalog ids aren't known until normalization, so any non-empty id could exist.
        CatalogRefInput catalogRef => value == CatalogRefInput.Custom ? catalogRef.AllowCustom : !string.IsNullOrEmpty(value),
        _ => false,
    };

    private static void CheckNumber(NumberInput number, Action<SchemaProblemKind, string> report)
    {
        if (number.Default is null && !number.Optional)
            report(SchemaProblemKind.InvalidDefinition, "A number that isn't Optional needs a Default.");

        if (number.Step <= 0)
        {
            report(SchemaProblemKind.InvalidDefinition, $"Step must be greater than zero (is {Text(number.Step)}).");
            return;   // every check below divides by the step
        }

        if (number.Min > number.Max)
        {
            report(SchemaProblemKind.MinGreaterThanMax, $"Min ({Text(number.Min)}) is greater than Max ({Text(number.Max)}).");
            return;   // no range to check the default or the grid against
        }

        bool maxOnGrid, defaultOnGrid;
        try
        {
            maxOnGrid = (number.Max - number.Min) % number.Step == 0;
            // Only a default inside the range is checked against the grid, so a huge one is
            // reported as out of range rather than overflowing here.
            defaultOnGrid = number.Default is not { } d || d < number.Min || d > number.Max
                || (d - number.Min) % number.Step == 0;

            // StepRange is the snapper's own judge of "too large for decimal"; it also throws for
            // an off-grid Max, which is reported below as OffStepGrid instead.
            if (maxOnGrid)
                _ = new Units.StepRange(number.Min, number.Max, number.Step);
        }
        catch (Exception e) when (e is OverflowException or ArgumentOutOfRangeException)
        {
            report(SchemaProblemKind.InvalidDefinition,
                $"Range {Text(number.Min)}..{Text(number.Max)} by {Text(number.Step)} is too large for decimal arithmetic.");
            return;
        }

        if (!maxOnGrid)
            report(SchemaProblemKind.OffStepGrid,
                $"Max ({Text(number.Max)}) isn't on the step grid: Min ({Text(number.Min)}) + a whole number of {Text(number.Step)} steps.");

        if (number.Default is { } value)
        {
            if (value < number.Min || value > number.Max)
                report(SchemaProblemKind.DefaultOutOfRange,
                    $"Default ({Text(value)}) is outside {Text(number.Min)}..{Text(number.Max)}.");
            else if (!defaultOnGrid)
                report(SchemaProblemKind.OffStepGrid,
                    $"Default ({Text(value)}) isn't on the step grid: Min ({Text(number.Min)}) + a whole number of {Text(number.Step)} steps.");
        }

        // GetCount returns an int, so every value a count can take must be a whole number that fits.
        if (number.Unit == NumberUnit.Count &&
            (number.Min % 1 != 0 || number.Step % 1 != 0 || number.Min < int.MinValue || number.Max > int.MaxValue))
            report(SchemaProblemKind.InvalidDefinition, "A count's Min and Step must be whole numbers, and its range must fit in an int.");
    }

    private static void CheckChoice(ChoiceInput choice, Action<SchemaProblemKind, string> report)
    {
        if (choice.Options.Count == 0)
        {
            report(SchemaProblemKind.InvalidDefinition, "A choice needs at least one option.");
            return;
        }

        // An empty value is "missing" to the normalizer, so such an option could never be chosen.
        if (choice.Options.Any(o => string.IsNullOrWhiteSpace(o.Value)))
            report(SchemaProblemKind.InvalidDefinition, "Option values can't be empty.");

        if (choice.Options.Select(o => o.Value).Distinct(StringComparer.Ordinal).Count() != choice.Options.Count)
            report(SchemaProblemKind.InvalidDefinition, "Option values must be unique.");

        if (!choice.Options.Any(o => o.Value == choice.Default))
            report(SchemaProblemKind.ChoiceDefaultNotAnOption, $"Default \"{choice.Default}\" isn't one of the option values.");
    }

    private static void CheckCatalogRef(CatalogRefInput catalogRef, Action<SchemaProblemKind, string> report)
    {
        if (string.IsNullOrEmpty(catalogRef.Catalog))
            report(SchemaProblemKind.InvalidDefinition, "A catalog ref must name its catalog.");

        if (string.IsNullOrEmpty(catalogRef.Default))
            report(SchemaProblemKind.InvalidDefinition, "A catalog ref needs a Default id.");
        else if (catalogRef.Default == CatalogRefInput.Custom && !catalogRef.AllowCustom)
            report(SchemaProblemKind.InvalidDefinition, $"Default is \"{CatalogRefInput.Custom}\" but AllowCustom is off.");
    }

    private static void CheckGroup(InputSchema schema, RepeatingGroupInput group, string path,
        Action<SchemaProblemKind, string> report, List<SchemaProblem> problems)
    {
        if (group.MinItems < 0)
            report(SchemaProblemKind.InvalidDefinition, $"MinItems can't be negative (is {group.MinItems}).");

        if (group.MinItems > group.MaxItems)
            report(SchemaProblemKind.MinItemsGreaterThanMaxItems, $"MinItems ({group.MinItems}) is greater than MaxItems ({group.MaxItems}).");
        else if (group.DefaultItems < group.MinItems || group.DefaultItems > group.MaxItems)
            report(SchemaProblemKind.DefaultOutOfRange, $"DefaultItems ({group.DefaultItems}) is outside {group.MinItems}..{group.MaxItems}.");

        if (group.Items.Count == 0)
        {
            report(SchemaProblemKind.InvalidDefinition, "A repeating group needs at least one item field.");
            return;
        }

        // Only the first group with a given key has an item schema; a duplicate is already reported.
        if (schema.TryGet(group.Key, out var first) && ReferenceEquals(first, group))
            CheckLevel(schema.ItemSchema(group.Key), path + "[].", isItemLevel: true, problems);
    }

    private static bool IsCamelCase(string? key) =>
        !string.IsNullOrEmpty(key) && char.IsAsciiLetterLower(key[0]) && key.All(char.IsAsciiLetterOrDigit);

    private static string Text(decimal value) => InputValues.FormatNumber(value);
}

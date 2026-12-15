using System.Collections.ObjectModel;
using Plans.Core.Units;

namespace Plans.Core.Inputs;

/// <summary>
/// Clean, typed input values: what a plan reads. Holds only visible inputs; hidden ones
/// (PE-D10) are gone entirely. Built by <see cref="InputNormalizer"/>.
/// <para>
/// The getters treat a wrong key as a bug in the plan, not bad user input, and throw:
/// an undeclared key throws <see cref="ArgumentException"/>; a hidden key, or one of a
/// different type, throws <see cref="InvalidOperationException"/>. A plan checks the input
/// a <c>VisibleWhen</c> depends on (e.g. <c>GetCatalogRef("tote") == "custom"</c>) before
/// reading the inputs it reveals.
/// </para>
/// </summary>
public sealed class NormalizedInputs
{
    private readonly InputSchema _schema;

    // Visible inputs only. Values: decimal? (number; null = optional and unset), string
    // (choice or catalog id), bool, or IReadOnlyList<NormalizedInputs> (group items).
    private readonly IReadOnlyDictionary<string, object?> _values;

    internal NormalizedInputs(InputSchema schema, IReadOnlyDictionary<string, object?> values)
    {
        _schema = schema;
        _values = values;
    }

    /// <summary>A number input's value; null when it's optional and not set.</summary>
    public decimal? GetNumber(string key) => (decimal?)Get(key, InputType.Number);

    /// <summary>A count input's value (unit <c>count</c>, never unset).</summary>
    public int GetCount(string key)
    {
        var value = GetNumber(key);
        var definition = (NumberInput)Definition(key);
        if (definition.Unit != NumberUnit.Count)
            throw new InvalidOperationException($"Input \"{key}\" is measured in inches, not a count: use GetNumber.");
        if (value is not { } count)
            throw new InvalidOperationException($"Input \"{key}\" is optional and not set: use GetNumber, which returns null.");
        return (int)count;   // the self-check guarantees counts are whole and fit in an int
    }

    /// <summary>A choice input's option value.</summary>
    public string GetChoice(string key) => (string)Get(key, InputType.Choice)!;

    public bool GetBool(string key) => (bool)Get(key, InputType.Bool)!;

    /// <summary>A catalog ref's id, or <see cref="CatalogRefInput.Custom"/>.</summary>
    public string GetCatalogRef(string key) => (string)Get(key, InputType.CatalogRef)!;

    /// <summary>A repeating group's items, each read with the same getters using the item field keys.</summary>
    public IReadOnlyList<NormalizedInputs> GetGroup(string key) => (IReadOnlyList<NormalizedInputs>)Get(key, InputType.RepeatingGroup)!;

    /// <summary>
    /// A deterministic text form of these inputs (ST-04 Req 6), used later for URLs and build
    /// hashes: keys sorted ordinally; numbers in invariant culture without trailing zeros;
    /// <c>true</c>/<c>false</c>; group fields as <c>key[i].field</c> (i 0-based); hidden inputs
    /// and unset optional numbers left out. Equivalent raw inputs give identical forms.
    /// </summary>
    public IReadOnlyDictionary<string, string> ToCanonical()
    {
        var canonical = new SortedDictionary<string, string>(StringComparer.Ordinal);
        AddCanonical(canonical, keyPrefix: "", inchText: false);
        return new ReadOnlyDictionary<string, string>(canonical);
    }

    /// <summary>
    /// The inch inputs as a tape measure reads them, without the inch mark (<c>1 1/2</c>), through the one length
    /// formatter (PE-D5): what a settings box shows (EP-Plan-Page/ST-03.AC3). Same keys as
    /// <see cref="ToCanonical"/>, inch numbers only; the canonical form stays the value that is sent and kept.
    /// </summary>
    public IReadOnlyDictionary<string, string> ToInchText()
    {
        var text = new SortedDictionary<string, string>(StringComparer.Ordinal);
        AddCanonical(text, keyPrefix: "", inchText: true);
        return new ReadOnlyDictionary<string, string>(text);
    }

    private void AddCanonical(SortedDictionary<string, string> canonical, string keyPrefix, bool inchText)
    {
        foreach (var (key, value) in _values)
        {
            switch (value)
            {
                case null:
                    break;   // optional number not set
                case IReadOnlyList<NormalizedInputs> items:
                    for (var i = 0; i < items.Count; i++)
                        items[i].AddCanonical(canonical, $"{keyPrefix}{key}[{i}].", inchText);
                    break;
                case decimal inches when inchText && Definition(key) is NumberInput { Unit: NumberUnit.Inches }:
                    canonical.Add(keyPrefix + key, InchFormatter.Format(inches)[..^1]);   // [..^1]: drop the " (the box has its own "in")
                    break;
                case object when inchText:
                    break;   // not an inch number
                default:
                    canonical.Add(keyPrefix + key, InputValues.Format(value));
                    break;
            }
        }
    }

    private InputDefinition Definition(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _schema.TryGet(key, out var definition)
            ? definition
            : throw new ArgumentException($"\"{key}\" isn't an input of this schema.", nameof(key));
    }

    private object? Get(string key, InputType type)
    {
        var definition = Definition(key);
        if (definition.Type != type)
            throw new InvalidOperationException($"Input \"{key}\" is a {definition.Type} input, not a {type} input.");
        if (!_values.TryGetValue(key, out var value))
            throw new InvalidOperationException(
                $"Input \"{key}\" is hidden (its VisibleWhen is false), so it has no value. Check the input it depends on first.");
        return value;
    }
}

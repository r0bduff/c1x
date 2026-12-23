namespace Plans.Core.Results;

/// <summary>Unit of a numeric summary value or table cell.</summary>
public enum SummaryUnit
{
    /// <summary><c>in</c></summary>
    Inches,

    /// <summary><c>count</c></summary>
    Count,

    /// <summary><c>sqft</c></summary>
    SquareFeet,

    /// <summary><c>ft</c>, e.g. the board length to buy (CR-09); written in feet and inches (CR-13).</summary>
    Feet,

    /// <summary><c>degrees</c>, e.g. a lid's slope; written to 0.1.</summary>
    Degrees,

    /// <summary><c>cubic-feet</c>, e.g. soil to fill a bed; written to 0.1.</summary>
    CubicFeet,
}

/// <summary>
/// A labelled result for the configurator (PE-D9): either a <see cref="SingleSummaryValue"/> or a
/// <see cref="TableSummaryValue"/>, never both. That is enforced by construction (ST-03.AC6): there
/// are only those two kinds, both sealed, and the internal abstract <see cref="Kind"/> means no
/// other assembly can add a third.
/// </summary>
public abstract record SummaryValue
{
    private protected SummaryValue(string key, string label, bool isHeadline)
    {
        Key = key;
        Label = label;
        IsHeadline = isHeadline;
    }

    public string Key { get; }

    public string Label { get; }

    /// <summary>Shown in the headline strip (e.g. "114 in wide · 25 totes").</summary>
    public bool IsHeadline { get; }

    /// <summary><c>single</c> or <c>table</c>.</summary>
    internal abstract string Kind { get; }
}

/// <summary>One labelled number, e.g. Wide 114 in.</summary>
public sealed record SingleSummaryValue : SummaryValue
{
    public SingleSummaryValue(string key, string label, bool isHeadline, decimal value, SummaryUnit unit)
        : base(key, label, isHeadline)
    {
        Value = value;
        Unit = unit;
    }

    public decimal Value { get; }

    public SummaryUnit Unit { get; }

    /// <summary>Include this number in the plan page's Holds cell.</summary>
    public bool ShowInHolds { get; init; }

    internal override string Kind => "single";
}

/// <summary>A small labelled table, e.g. Rail heights: Row / Rail top.</summary>
public sealed record TableSummaryValue : SummaryValue
{
    /// <exception cref="ArgumentException">A row doesn't have one cell per column.</exception>
    public TableSummaryValue(
        string key,
        string label,
        bool isHeadline,
        IEnumerable<string> columns,
        IEnumerable<IEnumerable<SummaryCell>> rows)
        : base(key, label, isHeadline)
    {
        Columns = Immutable.Copy(columns);
        ArgumentNullException.ThrowIfNull(rows);
        Rows = Immutable.Copy(rows.Select(Immutable.Copy));

        for (var i = 0; i < Rows.Count; i++)
        {
            if (Rows[i].Count != Columns.Count)
            {
                throw new ArgumentException(
                    $"Row {i} of '{key}' has {Rows[i].Count} cells; the table has {Columns.Count} columns.", nameof(rows));
            }
        }
    }

    public IReadOnlyList<string> Columns { get; }

    public IReadOnlyList<IReadOnlyList<SummaryCell>> Rows { get; }

    internal override string Kind => "table";
}

/// <summary>A table cell (CR-C): either <see cref="TextCell"/> or <see cref="NumberCell"/>.</summary>
public abstract record SummaryCell
{
    private protected SummaryCell()
    {
    }

    /// <summary><c>text</c> or <c>number</c>.</summary>
    internal abstract string Kind { get; }
}

/// <summary>A text cell, e.g. "Shelf 2".</summary>
public sealed record TextCell(string Text) : SummaryCell
{
    internal override string Kind => "text";
}

/// <summary>A numeric cell with its unit, e.g. 15.875 in.</summary>
public sealed record NumberCell(decimal Value, SummaryUnit Unit) : SummaryCell
{
    internal override string Kind => "number";
}

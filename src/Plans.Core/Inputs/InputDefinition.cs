using Plans.Core.Units;

namespace Plans.Core.Inputs;

/// <summary>The kinds of input a plan can declare (design doc §5.2).</summary>
public enum InputType
{
    /// <summary>A stepped decimal: a length in inches or a count.</summary>
    Number,
    /// <summary>One of a fixed list of options.</summary>
    Choice,
    /// <summary>Yes/no.</summary>
    Bool,
    /// <summary>An id from a reference-data catalog (e.g. a tote model), optionally <c>custom</c>.</summary>
    CatalogRef,
    /// <summary>A list of items, each with the same sub-inputs (e.g. drawers). PE-D11.</summary>
    RepeatingGroup,
}

/// <summary>What a number input measures. Imperial only (PE-D3).</summary>
public enum NumberUnit
{
    /// <summary>Decimal inches (<c>in</c>).</summary>
    Inches,
    /// <summary>A whole number of things, e.g. bays (<c>count</c>).</summary>
    Count,
}

/// <summary>
/// Shows an input only while another input has a given value (PE-D10), e.g. the custom tote
/// sizes only while <c>tote=custom</c>. <see cref="Key"/> must name an earlier Choice, Bool or
/// CatalogRef input, and <see cref="Value"/> is compared ordinally with that input's canonical
/// text (<c>custom</c>, <c>true</c>): proposed CR-D, pending Gate PE-G1.
/// </summary>
public sealed record VisibleWhen(string Key, string Value);

/// <summary>One option of a <see cref="ChoiceInput"/>: the value sent and stored, and the label shown.</summary>
public sealed record ChoiceOption(string Value, string Label);

/// <summary>
/// One input a plan accepts. The front end builds the whole form from these, and the
/// normalizer cleans raw values against them. Immutable: lists are copied when set, so a
/// schema can't change after a plan declares it.
/// </summary>
public abstract record InputDefinition
{
    /// <summary>camelCase, unique within its schema. Used in URLs and the canonical form.</summary>
    public required string Key { get; init; }

    public required string Label { get; init; }

    /// <summary>Form section, e.g. "Size", "Spacing", "Tote".</summary>
    public required string Group { get; init; }

    /// <summary>
    /// Position in the form and the order inputs are normalized in. An input's
    /// <see cref="VisibleWhen"/> must name an input with a smaller Order, so visibility
    /// resolves in one pass and can never loop.
    /// </summary>
    public required int Order { get; init; }

    public string? Help { get; init; }

    public VisibleWhen? VisibleWhen { get; init; }

    public abstract InputType Type { get; }
}

/// <summary>A stepped number. Typed values snap to <c>Min + k × Step</c> and clamp to [Min, Max] (PE-D4).</summary>
public sealed record NumberInput : InputDefinition
{
    public override InputType Type => InputType.Number;

    public required NumberUnit Unit { get; init; }
    public required decimal Min { get; init; }
    public required decimal Max { get; init; }
    public required decimal Step { get; init; }

    /// <summary>Used when nothing (or garbage) is sent. Null only when <see cref="Optional"/>: "not set".</summary>
    public decimal? Default { get; init; }

    /// <summary>Empty means "not set" (e.g. ceiling height), rather than the default.</summary>
    public bool Optional { get; init; }

    /// <summary>The snapping grid. Only valid once the schema self-check passes; throws otherwise.</summary>
    internal StepRange Range => new(Min, Max, Step);
}

/// <summary>One of a fixed list of options.</summary>
public sealed record ChoiceInput : InputDefinition
{
    public override InputType Type => InputType.Choice;

    public required IReadOnlyList<ChoiceOption> Options { get; init => field = [.. value]; }

    /// <summary>The <see cref="ChoiceOption.Value"/> used when nothing valid is sent.</summary>
    public required string Default { get; init; }
}

/// <summary>Yes/no. Canonical form writes <c>true</c> / <c>false</c>.</summary>
public sealed record BoolInput : InputDefinition
{
    public override InputType Type => InputType.Bool;

    public required bool Default { get; init; }
}

/// <summary>
/// An id from a reference-data catalog, e.g. a tote model. The valid ids aren't known until
/// normalization (they come from the database), so they're passed to the normalizer as
/// <see cref="CatalogOptions"/>.
/// </summary>
public sealed record CatalogRefInput : InputDefinition
{
    /// <summary>The reserved value meaning "the user enters the sizes" (only with <see cref="AllowCustom"/>).</summary>
    public const string Custom = "custom";

    public override InputType Type => InputType.CatalogRef;

    /// <summary>Which catalog the ids come from, e.g. <c>totes</c>.</summary>
    public required string Catalog { get; init; }

    /// <summary>Adds the reserved value <see cref="Custom"/> to the catalog's ids.</summary>
    public bool AllowCustom { get; init; }

    public required string Default { get; init; }
}

/// <summary>
/// A list of items that each have the same sub-inputs (e.g. drawers, each with a height).
/// Items can't contain another group. An item field's <see cref="InputDefinition.VisibleWhen"/>
/// refers to another field of the same item.
/// </summary>
public sealed record RepeatingGroupInput : InputDefinition
{
    public override InputType Type => InputType.RepeatingGroup;

    /// <summary>The sub-inputs every item has.</summary>
    public required IReadOnlyList<InputDefinition> Items { get; init => field = [.. value]; }

    public int MinItems { get; init; }
    public required int MaxItems { get; init; }

    /// <summary>How many items (each with its fields' defaults) to use when none are sent.</summary>
    public required int DefaultItems { get; init; }
}

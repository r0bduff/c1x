using System.Text.Json.Serialization;
using Plans.Core.Inputs;

namespace Plans.Api.Contracts;

/// <summary>
/// One input of a plan's form (ST-04 Req 1), every definition field included. A polymorphic
/// type: <c>type</c> says which kind it is (<c>number</c>, <c>choice</c>, <c>bool</c>,
/// <c>catalog-ref</c>, <c>repeating-group</c>), so a generated client gets a union it can switch on.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(NumberInputDto), "number")]
[JsonDerivedType(typeof(ChoiceInputDto), "choice")]
[JsonDerivedType(typeof(BoolInputDto), "bool")]
[JsonDerivedType(typeof(CatalogRefInputDto), "catalog-ref")]
[JsonDerivedType(typeof(RepeatingGroupInputDto), "repeating-group")]
public abstract record InputDto
{
    /// <summary>camelCase; the name used in URLs, request bodies and the canonical inputs.</summary>
    public required string Key { get; init; }

    public required string Label { get; init; }

    /// <summary>Form section, e.g. "Size".</summary>
    public required string Group { get; init; }

    /// <summary>Position in the form.</summary>
    public required int Order { get; init; }

    public required string? Help { get; init; }

    /// <summary>Shown only while another input has a given value; null = always shown.</summary>
    public required VisibleWhenDto? VisibleWhen { get; init; }

    public static InputDto From(InputDefinition input) => input switch
    {
        NumberInput number => new NumberInputDto
        {
            Key = number.Key, Label = number.Label, Group = number.Group, Order = number.Order, Help = number.Help,
            VisibleWhen = VisibleWhenDto.From(number.VisibleWhen),
            Unit = number.Unit, Min = number.Min, Max = number.Max, Step = number.Step,
            Default = number.Default, Optional = number.Optional,
        },
        ChoiceInput choice => new ChoiceInputDto
        {
            Key = choice.Key, Label = choice.Label, Group = choice.Group, Order = choice.Order, Help = choice.Help,
            VisibleWhen = VisibleWhenDto.From(choice.VisibleWhen),
            Options = [.. choice.Options.Select(o => new ChoiceOptionDto(o.Value, o.Label))], Default = choice.Default,
        },
        BoolInput boolean => new BoolInputDto
        {
            Key = boolean.Key, Label = boolean.Label, Group = boolean.Group, Order = boolean.Order, Help = boolean.Help,
            VisibleWhen = VisibleWhenDto.From(boolean.VisibleWhen),
            Default = boolean.Default,
        },
        CatalogRefInput catalogRef => new CatalogRefInputDto
        {
            Key = catalogRef.Key, Label = catalogRef.Label, Group = catalogRef.Group, Order = catalogRef.Order,
            Help = catalogRef.Help, VisibleWhen = VisibleWhenDto.From(catalogRef.VisibleWhen),
            Catalog = catalogRef.Catalog, AllowCustom = catalogRef.AllowCustom, Default = catalogRef.Default,
        },
        RepeatingGroupInput group => new RepeatingGroupInputDto
        {
            Key = group.Key, Label = group.Label, Group = group.Group, Order = group.Order, Help = group.Help,
            VisibleWhen = VisibleWhenDto.From(group.VisibleWhen),
            Items = [.. group.Items.OrderBy(i => i.Order).Select(From)],
            MinItems = group.MinItems, MaxItems = group.MaxItems, DefaultItems = group.DefaultItems,
        },
        _ => throw new NotSupportedException($"Input type {input.GetType().Name} has no API shape."),
    };
}

/// <summary>Show this input only while input <c>key</c> has the canonical value <c>value</c>.</summary>
public sealed record VisibleWhenDto(string Key, string Value)
{
    public static VisibleWhenDto? From(VisibleWhen? visibleWhen) =>
        visibleWhen is null ? null : new(visibleWhen.Key, visibleWhen.Value);
}

/// <summary>A stepped number (decimal inches or a count). Typed values snap to <c>min + k × step</c>.</summary>
public sealed record NumberInputDto : InputDto
{
    public required NumberUnit Unit { get; init; }
    public required decimal Min { get; init; }
    public required decimal Max { get; init; }
    public required decimal Step { get; init; }

    /// <summary>Null only when <c>optional</c>: "not set".</summary>
    public required decimal? Default { get; init; }

    /// <summary>Empty means "not set" rather than the default.</summary>
    public required bool Optional { get; init; }
}

/// <summary>One of a fixed list of options.</summary>
public sealed record ChoiceInputDto : InputDto
{
    public required IReadOnlyList<ChoiceOptionDto> Options { get; init; }

    /// <summary>The option value used when nothing valid is sent.</summary>
    public required string Default { get; init; }
}

/// <summary>An option: the value sent and stored, and the label shown.</summary>
public sealed record ChoiceOptionDto(string Value, string Label);

/// <summary>Yes/no; canonical text <c>true</c> / <c>false</c>.</summary>
public sealed record BoolInputDto : InputDto
{
    public required bool Default { get; init; }
}

/// <summary>An id from a catalog (see the plan's <c>catalogs</c>), or <c>custom</c> when allowed.</summary>
public sealed record CatalogRefInputDto : InputDto
{
    /// <summary>Which catalog the ids come from, e.g. <c>totes</c>.</summary>
    public required string Catalog { get; init; }

    /// <summary>Whether <c>custom</c> (the user enters the sizes) may be picked.</summary>
    public required bool AllowCustom { get; init; }

    public required string Default { get; init; }
}

/// <summary>A list of items that each have the same sub-inputs (<c>items</c>).</summary>
public sealed record RepeatingGroupInputDto : InputDto
{
    public required IReadOnlyList<InputDto> Items { get; init; }
    public required int MinItems { get; init; }
    public required int MaxItems { get; init; }

    /// <summary>How many items to use when none are sent.</summary>
    public required int DefaultItems { get; init; }
}

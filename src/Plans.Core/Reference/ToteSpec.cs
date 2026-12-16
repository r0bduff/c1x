namespace Plans.Core.Reference;

/// <summary>
/// One tote model from the reference catalog (design doc §5.5), as plain values: Core never
/// reads the database itself. Lengths are decimal inches. Rows are immutable once seeded
/// (PE-D12): a re-measurement is a new id, and the old one is retired, never edited.
/// </summary>
public sealed record ToteSpec
{
    /// <summary>Catalog id, e.g. <c>greenmade-27</c>; what a <c>totes</c> catalog-ref input holds.</summary>
    public required string Id { get; init; }

    public required string DisplayName { get; init; }

    public required string Brand { get; init; }

    public required string Model { get; init; }

    /// <summary>Where it's sold, e.g. Costco.</summary>
    public required string Store { get; init; }

    public required decimal NominalGallons { get; init; }

    /// <summary>Overall width including the rim.</summary>
    public required decimal RimWidth { get; init; }

    public required decimal Depth { get; init; }

    public required decimal HeightWithLid { get; init; }

    /// <summary>Bottom of the tote to the underside of its lip: where a rail top must sit.</summary>
    public required decimal LipHeight { get; init; }

    public required decimal RimThickness { get; init; }

    /// <summary>True when the dimensions were measured from a real tote, not copied from a listing.</summary>
    public required bool Verified { get; init; }

    /// <summary>Price guess and where to buy one (CR-25); null when the catalog has none.</summary>
    public Offer? Offer { get; init; }
}

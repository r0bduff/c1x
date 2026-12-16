namespace Plans.Data.Reference;

/// <summary>
/// A row of <c>tote_models</c>: one tote a user can build around (design doc §5.5). Lengths are
/// decimal inches.
/// </summary>
/// <remarks>
/// <b>Immutable once seeded (PE-D12).</b> No code path updates or deletes this row: saved builds
/// depend on its values never changing. A correction is a <b>new row with a new id</b> (e.g.
/// <c>greenmade-27-r2</c>) plus <c>retired = true</c> on the old row, both in a migration. The
/// properties are init-only and <see cref="PlansDbContext"/> refuses to save a modified or deleted
/// row. Set-based SQL (<c>ExecuteUpdate</c>, <c>ExecuteDelete</c>, raw SQL) would bypass that
/// check, so a test (ST-07.AC5) fails if Plans.Data ever contains one.
/// </remarks>
public sealed class ToteModel : IReferenceRow
{
    /// <summary>Catalog id, e.g. <c>greenmade-27</c>.</summary>
    public required string Id { get; init; }

    public required string Brand { get; init; }

    public required string Model { get; init; }

    /// <summary>Where it's sold, e.g. Costco.</summary>
    public required string Store { get; init; }

    public required decimal NominalGallons { get; init; }

    /// <summary>Overall width including the rim.</summary>
    public required decimal RimWidth { get; init; }

    public required decimal Depth { get; init; }

    public required decimal HeightWithLid { get; init; }

    /// <summary>Bottom of the tote to the underside of its lip.</summary>
    public required decimal LipHeight { get; init; }

    public required decimal RimThickness { get; init; }

    /// <summary>True when measured from a real tote, not copied from a listing.</summary>
    public required bool Verified { get; init; }

    public string? VerifiedBy { get; init; }

    public DateOnly? VerifiedOn { get; init; }

    public string? SourceNote { get; init; }

    /// <summary>Retired totes aren't offered any more but can still be looked up by id (PE-D12).</summary>
    public bool Retired { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Price guess for one tote, in cents (CR-25); null until someone sets one.</summary>
    public int? PriceCents { get; init; }

    /// <summary>Product link at <see cref="Store"/> (CR-25).</summary>
    public string? ProductUrl { get; init; }

    public DateOnly? PriceCheckedOn { get; init; }
}

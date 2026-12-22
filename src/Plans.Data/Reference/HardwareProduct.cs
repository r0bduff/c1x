namespace Plans.Data.Reference;

/// <summary>
/// A row of <c>hardware_products</c> (CR-25): one purchased item a plan lists (screws, bolts), by the
/// code the plan's hardware list uses, with its price guess and where to buy it.
/// </summary>
/// <remarks>
/// <b>Immutable once seeded (PE-D12).</b> No code path updates or deletes this row; a new price
/// guess is a migration, like every other reference change.
/// </remarks>
public sealed class HardwareProduct : IReferenceRow
{
    /// <summary>The plan's hardware code, e.g. <c>screw-3in</c>.</summary>
    public required string Id { get; init; }

    /// <summary>Items in one box; null when it is bought by the piece.</summary>
    public int? BoxSize { get; init; }

    /// <summary>
    /// Price guess in cents for one box (or one piece when there is no box size). 0 means no price (only
    /// <c>foam-weatherstrip</c>, CR-37): a NULL would break the previous release's read on rollback (PE-D18).
    /// </summary>
    public required int PriceCents { get; init; }

    public required string HomeDepotUrl { get; init; }

    public required string LowesUrl { get; init; }

    /// <summary>When the price guess was last checked.</summary>
    public required DateOnly PriceCheckedOn { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}

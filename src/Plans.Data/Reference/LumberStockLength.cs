namespace Plans.Data.Reference;

/// <summary>A row of <c>lumber_stock_lengths</c>: one length, in inches, that a stock is sold in.</summary>
/// <remarks>
/// <b>Immutable once seeded (PE-D12).</b> No code path updates or deletes this row; a change to a
/// stock's lengths is a new stock row with a new id, and the old one retired, in a migration.
/// </remarks>
public sealed class LumberStockLength : IReferenceRow
{
    public required string StockId { get; init; }

    public required decimal Length { get; init; }

    /// <summary>What the shopping list calls this length, e.g. <c>2x4 8 ft</c> (CR-25).</summary>
    public string? ShopName { get; init; }

    /// <summary>Price guess for one board (or sheet) of this length, in cents (CR-25); null until someone sets one.</summary>
    public int? PriceCents { get; init; }

    public string? HomeDepotUrl { get; init; }

    public string? LowesUrl { get; init; }

    /// <summary>When the price guess was last checked.</summary>
    public DateOnly? PriceCheckedOn { get; init; }
}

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
}

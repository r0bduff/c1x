using Plans.Core.Reference;

namespace Plans.Data.Reference;

/// <summary>
/// A row of <c>lumber_stock</c>: one kind of board, with its <b>actual</b> size (a 2x4 is
/// 1.5 × 3.5), in decimal inches. The lengths it is sold in are in <see cref="Lengths"/>.
/// </summary>
/// <remarks>
/// <b>Immutable once seeded (PE-D12).</b> No code path updates or deletes this row. A correction
/// is a <b>new row with a new id</b> plus <c>retired = true</c> on the old row, both in a
/// migration. The properties are init-only and <see cref="PlansDbContext"/> refuses to save a
/// modified or deleted row.
/// </remarks>
public sealed class LumberStock : IReferenceRow
{
    /// <summary>Stock id, e.g. <c>2x4</c> or <c>2x4-treated</c>.</summary>
    public required string Id { get; init; }

    public required string DisplayName { get; init; }

    public required decimal ActualThickness { get; init; }

    public required decimal ActualWidth { get; init; }

    public required bool Treated { get; init; }

    /// <summary>A <see cref="StockKind.Board"/> (sold by length) or a <see cref="StockKind.Sheet"/> (sold whole, CR-23).</summary>
    public StockKind Kind { get; init; } = StockKind.Board;

    /// <summary>A clear sheet or panel, drawn see-through (CR-37).</summary>
    public bool Glazing { get; init; }

    /// <summary>Retired stock isn't offered any more but can still be looked up by id.</summary>
    public bool Retired { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    private readonly List<LumberStockLength> _lengths = [];

    /// <summary>The lengths a store sells this stock in (rows of <c>lumber_stock_lengths</c>).</summary>
    /// <remarks>Read-only, so code can't add a length to an existing stock. EF fills the field.</remarks>
    public IReadOnlyList<LumberStockLength> Lengths
    {
        get => _lengths;
        init => _lengths = [.. value];
    }
}

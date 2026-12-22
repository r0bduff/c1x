using Plans.Core.Results;

namespace Plans.Core.Reference;

/// <summary>How a stock is sold (CR-23).</summary>
public enum StockKind
{
    /// <summary>Sold by length (a 2x4).</summary>
    Board,

    /// <summary>
    /// Sold whole (plywood, hardboard, pegboard): <see cref="StockSpec.ActualWidth"/> is the
    /// sheet's width (48") and each of <see cref="StockSpec.LengthsAvailable"/> a whole sheet (96").
    /// </summary>
    Sheet,
}

/// <summary>
/// One lumber stock from the reference catalog (design doc §5.5): its actual, not nominal,
/// size (a 2x4 is 1.5 × 3.5) and the lengths it is sold in. Decimal inches. Immutable once
/// seeded (PE-D12).
/// </summary>
/// <remarks>
/// Like the result records, the compiler-generated <c>Equals</c> compares
/// <see cref="LengthsAvailable"/> by reference, so two separately built specs are never <c>==</c>.
/// </remarks>
public sealed record StockSpec
{
    private readonly IReadOnlyList<decimal> _lengthsAvailable = [];

    /// <summary>Stock id, e.g. <c>2x4</c>; what <see cref="Part.Stock"/> names for a cut part.</summary>
    public required string Id { get; init; }

    public required string DisplayName { get; init; }

    public required decimal ActualThickness { get; init; }

    public required decimal ActualWidth { get; init; }

    public required bool Treated { get; init; }

    /// <summary>A board is sold by length; a sheet is sold whole (CR-23). Defaults to a board.</summary>
    public StockKind Kind { get; init; } = StockKind.Board;

    /// <summary>A clear sheet or panel the viewer draws see-through; laid out like any sheet (CR-37).</summary>
    public bool Glazing { get; init; }

    /// <summary>Price guess and store links per length in <see cref="LengthsAvailable"/> (CR-25). A length with no offer can't go on a shopping list.</summary>
    public IReadOnlyDictionary<decimal, Offer> Offers { get; init; } = new Dictionary<decimal, Offer>();

    /// <summary>The lengths a store sells it in, e.g. 96, 120, 144, 192. Copied on construction.</summary>
    public required IReadOnlyList<decimal> LengthsAvailable
    {
        get => _lengthsAvailable;
        init => _lengthsAvailable = Immutable.Copy(value);
    }
}

using Plans.Core.Results;

namespace Plans.Core.Reference;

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

    /// <summary>The lengths a store sells it in, e.g. 96, 120, 144, 192. Copied on construction.</summary>
    public required IReadOnlyList<decimal> LengthsAvailable
    {
        get => _lengthsAvailable;
        init => _lengthsAvailable = Immutable.Copy(value);
    }
}

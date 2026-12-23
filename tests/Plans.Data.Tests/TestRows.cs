using Plans.Data.Reference;

namespace Plans.Data.Tests;

/// <summary>Hand-built rows for the tests that don't need a database.</summary>
internal static class TestRows
{
    public static ToteModel Tote(string id, bool retired = false, decimal lipHeight = 12.875m) => new()
    {
        Id = id, Brand = "Greenmade", Model = "27 gal", Store = "Costco", NominalGallons = 27,
        RimWidth = 20.25m, Depth = 30m, HeightWithLid = 14.5m, LipHeight = lipHeight, RimThickness = 1.25m,
        Verified = true, VerifiedBy = "Robert (own build)", VerifiedOn = new DateOnly(2026, 11, 18),
        SourceNote = "note", Retired = retired, CreatedAt = DateTimeOffset.UnixEpoch,
    };

    public static LumberStock Stock(string id, bool retired = false, params decimal[] lengths) => new()
    {
        Id = id, DisplayName = id + " board", ActualThickness = 1.5m, ActualWidth = 3.5m, Treated = false,
        Retired = retired, CreatedAt = DateTimeOffset.UnixEpoch,
        Lengths = [.. lengths.Select(l => new LumberStockLength { StockId = id, Length = l })],
    };

    private static readonly ToolCatalog Tools = new(Path.Combine(AppContext.BaseDirectory, "Reference", "Tools"));

    /// <summary>The seeded reference rows and shipped tools, served without a database.</summary>
    public static EfReferenceDataProvider Seeded() => new(() => new ReferenceRows(
        ReferenceSeed.Totes,
        [
            .. ReferenceSeed.Stock.Select(stock => new LumberStock
            {
                Id = stock.Id,
                DisplayName = stock.DisplayName,
                ActualThickness = stock.ActualThickness,
                ActualWidth = stock.ActualWidth,
                Treated = stock.Treated,
                Kind = stock.Kind,
                Glazing = stock.Glazing,
                Retired = stock.Retired,
                // The seed keeps lengths in their own list, as the database does in its own table.
                Lengths = [.. ReferenceSeed.StockLengths.Where(length => length.StockId == stock.Id)],
            }),
        ])
    {
        Hardware = ReferenceSeed.Hardware,
    }, Tools);
}

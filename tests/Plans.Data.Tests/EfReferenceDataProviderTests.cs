using Plans.Core.Reference;
using Plans.Data.Reference;

namespace Plans.Data.Tests;

/// <summary>
/// The provider's own logic, with rows supplied by a fake loader instead of a database: mapping
/// rows to Core specs, active vs. by-id, and loading once (ST-07 Req 5, Req 9). The same
/// behaviour against real PostgreSQL is in <see cref="ReferenceDatabaseTests"/>.
/// </summary>
public class EfReferenceDataProviderTests
{
    private static EfReferenceDataProvider Provider(params IReferenceRow[] rows) =>
        new(() => new ReferenceRows([.. rows.OfType<ToteModel>()], [.. rows.OfType<LumberStock>()]));

    [Fact]
    public void ST07_Req5_ToteRowMapsToToteSpec()
    {
        var spec = Assert.Single(Provider(TestRows.Tote("greenmade-27")).ActiveTotes());

        Assert.Equal(new ToteSpec
        {
            Id = "greenmade-27", DisplayName = "Greenmade 27 gal (Costco)", Brand = "Greenmade", Model = "27 gal",
            Store = "Costco", NominalGallons = 27, RimWidth = 20.25m, Depth = 30m, HeightWithLid = 14.5m,
            LipHeight = 12.875m, RimThickness = 1.25m, Verified = true,
        }, spec);
    }

    [Fact]
    public void CR23_AC1_TheSeededSheetsAreSheetsWithTheirRealThicknessAndEveryOtherStockIsABoard()
    {
        var stock = TestRows.Seeded().ActiveStock().ToDictionary(s => s.Id);

        (string Id, string Name, decimal Thickness)[] sheets =
        [
            ("plywood-3-4", "3/4 plywood", 23m / 32m),
            ("cabinet-plywood-3-4", "3/4 cabinet plywood", 23m / 32m),
            ("plywood-1-2", "1/2 plywood", 15m / 32m),
            ("plywood-1-4", "1/4 plywood", 7m / 32m),
            ("hardboard-1-4", "1/4 hardboard", 0.25m),
            ("pegboard-1-4", "1/4 pegboard", 0.25m),
        ];
        foreach (var (id, name, thickness) in sheets)
        {
            var sheet = stock[id];
            Assert.Equal(StockKind.Sheet, sheet.Kind);
            Assert.Equal(name, sheet.DisplayName);
            Assert.Equal(thickness, sheet.ActualThickness);
            Assert.Equal(48m, sheet.ActualWidth);
            Assert.Equal(id == "cabinet-plywood-3-4" ? [48m, 96m] : [96m], sheet.LengthsAvailable);
        }

        Assert.Equal(StockKind.Board, stock["2x4"].Kind);
        Assert.Equal(StockKind.Board, stock["2x4-treated"].Kind);
        // The rest of the sheets are CR-37's five.
        Assert.Equal(sheets.Length + 5, stock.Values.Count(s => s.Kind == StockKind.Sheet));
        Assert.Equal(19, stock.Count);
    }

    [Fact]
    public void ST07_Req5_StockRowMapsToStockSpecWithLengthsAscending()
    {
        var spec = Assert.Single(Provider(TestRows.Stock("2x4", false, 192m, 96m, 144m, 120m)).ActiveStock());

        Assert.Equal("2x4", spec.Id);
        Assert.Equal("2x4 board", spec.DisplayName);
        Assert.Equal(1.5m, spec.ActualThickness);
        Assert.Equal(3.5m, spec.ActualWidth);
        Assert.False(spec.Treated);
        Assert.Equal([96m, 120m, 144m, 192m], spec.LengthsAvailable);
    }

    [Fact]
    public void ST07_Req5_TrailingZerosFromNumericColumnsAreDropped()
    {
        // PostgreSQL numeric(8,4) hands back 20.2500, not 20.25. Equal as numbers, but they print
        // and serialize differently, which would change the reference snapshot (PE-D12).
        var provider = Provider(TestRows.Tote("t", lipHeight: 12.8750m), TestRows.Stock("s", false, 96.0000m, 120.0000m));

        Assert.Equal("12.875", Invariant(provider.ToteById("t")!.LipHeight));
        Assert.Equal(["96", "120"], provider.StockById("s")!.LengthsAvailable.Select(Invariant));
    }

    private static string Invariant(decimal value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void ST07_AC3_RetiredToteIsNotActiveButIsFoundById()
    {
        var provider = Provider(TestRows.Tote("greenmade-27"), TestRows.Tote("old-tote", retired: true));

        Assert.Equal(["greenmade-27"], provider.ActiveTotes().Select(t => t.Id));
        Assert.Equal("old-tote", provider.ToteById("old-tote")?.Id);
    }

    [Fact]
    public void ST07_Req5_RetiredStockIsNotActiveButIsFoundById()
    {
        var provider = Provider(TestRows.Stock("2x4", false, 96m), TestRows.Stock("2x4-old", true, 96m));

        Assert.Equal(["2x4"], provider.ActiveStock().Select(s => s.Id));
        Assert.Equal("2x4-old", provider.StockById("2x4-old")?.Id);
    }

    [Fact]
    public void ST07_Req5_UnknownIdsReturnNull()
    {
        var provider = Provider(TestRows.Tote("greenmade-27"), TestRows.Stock("2x4", false, 96m));

        Assert.Null(provider.ToteById("nope"));
        Assert.Null(provider.StockById("nope"));
        Assert.Null(provider.ToteById("GREENMADE-27")); // ids are exact, like the database key
    }

    [Fact]
    public void ST07_Req5_ActiveListsAreInIdOrder()
    {
        var provider = Provider(TestRows.Tote("b"), TestRows.Tote("a"), TestRows.Tote("C"),
            TestRows.Stock("z", false, 96m), TestRows.Stock("y", false, 96m));

        Assert.Equal(["C", "a", "b"], provider.ActiveTotes().Select(t => t.Id)); // ordinal
        Assert.Equal(["y", "z"], provider.ActiveStock().Select(s => s.Id));
    }

    [Fact]
    public void ST07_Req9_RowsAreLoadedOnceAndServedFromMemory()
    {
        var loads = 0;
        var provider = new EfReferenceDataProvider(() =>
        {
            loads++;
            return new ReferenceRows([TestRows.Tote("greenmade-27")], [TestRows.Stock("2x4", false, 96m)]);
        });

        Assert.Equal(0, loads); // nothing is read until it's needed
        provider.ActiveTotes();
        provider.ToteById("greenmade-27");
        provider.ActiveStock();
        provider.StockById("2x4");

        Assert.Equal(1, loads);
    }

    [Fact]
    public void ST07_Req9_AFailedLoadIsNotCachedSoTheNextCallRetries()
    {
        var attempts = 0;
        var provider = new EfReferenceDataProvider(() =>
        {
            if (++attempts == 1)
                throw new InvalidOperationException("database briefly unavailable");
            return new ReferenceRows([TestRows.Tote("greenmade-27")], []);
        });

        Assert.Throws<InvalidOperationException>(() => provider.ActiveTotes());
        Assert.Equal("greenmade-27", Assert.Single(provider.ActiveTotes()).Id);
        Assert.Equal(2, attempts);
    }

    [Fact]
    public void ST07_Req5_DuplicateIdsAreRejected()
    {
        var provider = Provider(TestRows.Tote("same"), TestRows.Tote("same"));

        Assert.Throws<ArgumentException>(() => provider.ActiveTotes());
    }
}

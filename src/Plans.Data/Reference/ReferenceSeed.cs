using Plans.Core.Reference;

namespace Plans.Data.Reference;

/// <summary>
/// The reference rows the first migration seeds (ST-07 Req 4). EF turns these into
/// <c>InsertData</c> calls in the migration; they reach the database only through migrations.
/// </summary>
/// <remarks>
/// Once released, a row here is never edited (PE-D12), with one exception: a correction adds the
/// new row here (new id) and sets <c>Retired = true</c> on the old one here. <c>dotnet ef
/// migrations add</c> then generates an <c>InsertData</c> for the new row and an
/// <c>UpdateData</c> of <c>retired</c> alone for the old, keeping this file, the model snapshot
/// and the database in step.
/// </remarks>
internal static class ReferenceSeed
{
    // A fixed timestamp keeps the generated migration deterministic.
    private static readonly DateTimeOffset Seeded = new(2026, 12, 6, 0, 0, 0, TimeSpan.Zero);

    // Catalog order is created-at order, then id (EfReferenceDataProvider): one second apart keeps the picker's order.
    private static readonly DateTimeOffset AddedByCr11 = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);

    private const string ListingNote =
        "Store listing size. Lip height and rim thickness are estimates; measure your own tote if it's a tight fit.";

    /// <summary>Lengths both 2x4 stocks are sold in: 8, 10, 12 and 16 ft (PE-D17).</summary>
    private static readonly decimal[] StudLengths = [96m, 120m, 144m, 192m];

    public static readonly ToteModel[] Totes =
    [
        new()
        {
            Id = "greenmade-27", Brand = "Greenmade", Model = "27 gal", Store = "Costco", NominalGallons = 27m,
            RimWidth = 20.25m, Depth = 30m, HeightWithLid = 14.5m, LipHeight = 12.875m, RimThickness = 1.25m,
            Verified = true, VerifiedBy = "Robert (own build)", VerifiedOn = new DateOnly(2026, 11, 18),
            SourceNote = "Measured from Robert's basement tote wall build.", Retired = false, CreatedAt = Seeded,
            PriceCents = 799, PriceCheckedOn = PricesChecked,
            ProductUrl = "https://www.costco.com/CatalogSearch?keyword=greenmade+27+gallon+tote",
        },
        new()
        {
            Id = "hdx-27", Brand = "HDX", Model = "Tough Tote 27 gal", Store = "Home Depot", NominalGallons = 27m,
            RimWidth = 19.625m, Depth = 28.5m, HeightWithLid = 15.25m, LipHeight = 13.625m, RimThickness = 1.25m,
            Verified = false, SourceNote = ListingNote, Retired = false, CreatedAt = AddedByCr11,
            PriceCents = 998, PriceCheckedOn = new DateOnly(2026, 12, 16),
            ProductUrl = "https://www.homedepot.com/s/HDX%2027%20gal%20tough%20tote",
        },
        new()
        {
            Id = "commander-27", Brand = "Project Source", Model = "Commander 27 gal", Store = "Lowe's", NominalGallons = 27m,
            RimWidth = 20.625m, Depth = 30.625m, HeightWithLid = 14.5m, LipHeight = 12.875m, RimThickness = 1.25m,
            Verified = false, SourceNote = ListingNote, Retired = false, CreatedAt = AddedByCr11.AddSeconds(1),
            PriceCents = 998, PriceCheckedOn = new DateOnly(2026, 12, 16),
            ProductUrl = "https://www.lowes.com/search?searchTerm=Project%20Source%20Commander%2027%20gallon%20tote",
        },
        new()
        {
            Id = "members-mark-27", Brand = "Member's Mark", Model = "27 gal", Store = "Sam's Club", NominalGallons = 27m,
            RimWidth = 20.625m, Depth = 30.625m, HeightWithLid = 14.5m, LipHeight = 12.875m, RimThickness = 1.25m,
            Verified = false, SourceNote = ListingNote, Retired = false, CreatedAt = AddedByCr11.AddSeconds(2),
            PriceCents = 798, PriceCheckedOn = new DateOnly(2026, 12, 16),
            ProductUrl = "https://www.samsclub.com/s/members%20mark%2027%20gallon%20storage%20tote",
        },
    ];

    // ---- price guesses (CR-25) --------------------------------------------------------------------
    // Guesses, not quotes: each links to the store's search for the item, so nothing here goes stale
    // when a store changes its product pages. A newer guess is a new migration, with a new date.

    // Properties, not fields: the tote row above is built before a field declared here would be set.
    private static DateOnly PricesChecked => new(2026, 12, 15);

    private static DateTimeOffset PricesSeeded => new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);

    private static string HomeDepot(string search) => $"https://www.homedepot.com/s/{Uri.EscapeDataString(search)}";

    private static string Lowes(string search) => $"https://www.lowes.com/search?searchTerm={Uri.EscapeDataString(search)}";

    private static LumberStockLength Length(string stockId, decimal inches, string shopName, int cents) => new()
    {
        StockId = stockId, Length = inches, ShopName = shopName, PriceCents = cents,
        HomeDepotUrl = HomeDepot(shopName), LowesUrl = Lowes(shopName), PriceCheckedOn = PricesChecked,
    };

    private static LumberStockLength[] Boards(string stockId, string name, params int[] cents) =>
        [.. StudLengths.Select((inches, i) => Length(stockId, inches, $"{name} {inches / 12m:0} ft", cents[i]))];

    private static HardwareProduct Screws(string code, int? boxSize, int cents, string search) => new()
    {
        Id = code, BoxSize = boxSize, PriceCents = cents, HomeDepotUrl = HomeDepot(search), LowesUrl = Lowes(search),
        PriceCheckedOn = PricesChecked, CreatedAt = PricesSeeded,
    };

    /// <summary>The purchased items the plans list (CR-25), by their hardware code.</summary>
    public static readonly HardwareProduct[] Hardware =
    [
        Screws("screw-3in", 100, 1198, "3 in construction screws"),
        Screws("screw-2-5in", 100, 998, "2 1/2 in construction screws"),
        Screws("wall-screw", 25, 2498, "1/4 x 3 1/2 in structural screws"),
    ];

    private static readonly DateTimeOffset SheetsSeeded = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);

    /// <summary>A sheet is sold whole: 48" wide (its <c>ActualWidth</c>) by 96" (its one length), CR-23 Req 2.</summary>
    private const decimal SheetWidth = 48m;

    private const decimal SheetLength = 96m;

    private static LumberStock Sheet(string id, string name, decimal realThickness) => new()
    {
        Id = id, DisplayName = name, ActualThickness = realThickness, ActualWidth = SheetWidth,
        Treated = false, Kind = StockKind.Sheet, Retired = false, CreatedAt = SheetsSeeded,
    };

    /// <summary>The common sheets (CR-23 Req 3): trade name, real thickness (23/32 and so on).</summary>
    private static readonly LumberStock[] Sheets =
    [
        Sheet("plywood-3-4", "3/4 plywood", 0.71875m),
        Sheet("plywood-1-2", "1/2 plywood", 0.46875m),
        Sheet("plywood-1-4", "1/4 plywood", 0.21875m),
        Sheet("hardboard-1-4", "1/4 hardboard", 0.25m),
        Sheet("pegboard-1-4", "1/4 pegboard", 0.25m),
    ];

    // Lengths are seeded separately (StockLengths), so these rows leave Lengths empty.
    public static readonly LumberStock[] Stock =
    [
        new()
        {
            Id = "2x4", DisplayName = "2x4 (kiln-dried stud)", ActualThickness = 1.5m, ActualWidth = 3.5m,
            Treated = false, Retired = false, CreatedAt = Seeded,
        },
        new()
        {
            Id = "2x4-treated", DisplayName = "2x4 pressure-treated", ActualThickness = 1.5m, ActualWidth = 3.5m,
            Treated = true, Retired = false, CreatedAt = Seeded,
        },
        .. Sheets,
    ];

    // Sheet prices in cents, by stock id (a sheet has the one length, SheetLength).
    private static readonly Dictionary<string, int> SheetCents = new()
    {
        ["plywood-3-4"] = 5498, ["plywood-1-2"] = 3998, ["plywood-1-4"] = 2598,
        ["hardboard-1-4"] = 1898, ["pegboard-1-4"] = 2298,
    };

    public static readonly LumberStockLength[] StockLengths =
    [
        .. Boards("2x4", "2x4", 428, 698, 898, 1448),
        .. Boards("2x4-treated", "2x4 pressure-treated", 698, 1098, 1398, 2098),
        .. Sheets.Select(s => Length(s.Id, SheetLength, $"{s.DisplayName} 4x8 ft sheet", SheetCents[s.Id])),
    ];
}

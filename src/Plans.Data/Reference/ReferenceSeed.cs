using Plans.Core.Reference;

namespace Plans.Data.Reference;

/// <summary>
/// The reference rows the migrations seed (ST-07 Req 4). EF turns these into
/// <c>InsertData</c> calls in a migration; they reach the database only through migrations.
/// </summary>
/// <remarks>
/// Once released, a row here is never edited (PE-D12), with one exception: a correction adds the
/// new row here (new id) and sets <c>Retired = true</c> on the old one here. <c>dotnet ef
/// migrations add</c> then generates an <c>InsertData</c> for the new row and an
/// <c>UpdateData</c> of <c>retired</c> alone for the old, keeping this file, the model snapshot
/// and the database in step. CR-37 Req 4 made one more exception, by Robert's say: <c>wall-screw</c>'s
/// store searches and checked date were updated in place. And on 2026-12-27, by Robert's say, prices,
/// box sizes and store searches were updated in place from the stores' own pages.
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
            PriceCents = 898, PriceCheckedOn = StoreChecked,
            ProductUrl = "https://www.homedepot.com/s/HDX%2027%20gal%20tough%20tote",
        },
        new()
        {
            Id = "commander-27", Brand = "Project Source", Model = "Commander 27 gal", Store = "Lowe's", NominalGallons = 27m,
            RimWidth = 20.625m, Depth = 30.625m, HeightWithLid = 14.5m, LipHeight = 12.875m, RimThickness = 1.25m,
            Verified = false, SourceNote = ListingNote, Retired = false, CreatedAt = AddedByCr11.AddSeconds(1),
            PriceCents = 898, PriceCheckedOn = StoreChecked,
            ProductUrl = "https://www.lowes.com/search?searchTerm=Project%20Source%20Commander%2027%20gallon%20tote",
        },
        new()
        {
            Id = "members-mark-27", Brand = "Member's Mark", Model = "27 gal", Store = "Sam's Club", NominalGallons = 27m,
            RimWidth = 20.625m, Depth = 30.625m, HeightWithLid = 14.5m, LipHeight = 12.875m, RimThickness = 1.25m,
            Verified = false, SourceNote = ListingNote, Retired = false, CreatedAt = AddedByCr11.AddSeconds(2),
            PriceCents = 798, PriceCheckedOn = StoreChecked,
            ProductUrl = "https://www.samsclub.com/s/members%20mark%2027%20gallon%20storage%20tote",
        },
    ];

    // ---- prices (CR-25) ---------------------------------------------------------------------------
    // Estimates, not quotes: each links to the store's search for the item, so nothing here goes stale
    // when a store changes its product pages. A newer price is a new migration, with a new date.

    // Properties, not fields: the tote row above is built before a field declared here would be set.
    private static DateOnly PricesChecked => new(2026, 12, 15);

    private static DateTimeOffset PricesSeeded => new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);

    // Looked up at the Home Depot and Lowe's near 66212. The higher of the two where both sell it.
    private static DateOnly StoreChecked => new(2026, 12, 27);

    private static DateTimeOffset ZeroSixSeeded => new(2026, 12, 21, 0, 0, 0, TimeSpan.Zero);

    // The workbench's version 2: Robert's own picks, their price and count from the store's page.
    private static DateOnly ShelfChecked => new(2026, 12, 26);

    private static DateTimeOffset ShelfSeeded => new(2026, 12, 27, 0, 0, 0, TimeSpan.Zero);

    private static string HomeDepot(string search) => $"https://www.homedepot.com/s/{Uri.EscapeDataString(search)}";

    private static string Lowes(string search) => $"https://www.lowes.com/search?searchTerm={Uri.EscapeDataString(search)}";

    // Where the item's own name finds nothing, or the wrong thing, at a store (null: the name works).
    private static (string? HomeDepot, string? Lowes) BetterSearch(string key) => key switch
    {
        "2x4 8 ft" => (null, "2x4x8 stud"),
        "2x4 10 ft" => (null, "2x4x10 kiln dried lumber"),
        "2x4 12 ft" => (null, "2x4x12 lumber"),
        "2x4 16 ft" => (null, "2x4x16 kiln dried lumber"),
        "3/4 plywood 4x8 ft sheet" => ("3/4 sanded plywood 4x8", "3/4 sanded plywood 4x8"),
        "1/4 hardboard 4x8 ft sheet" => ("1/4 hardboard panel 4x8", "1/4 hardboard panel 4x8"),
        "4x4 untreated pine 8 ft" => ("4x4x8 douglas fir", "4x4x8 douglas fir"),
        "3/4 MDF 4x8 ft sheet" => ("ultrastock 3/4 MDF 4x8", "3/4 MDF panel"),
        "wall-screw" => (null, "GRK RSS 1/4 x 3-1/2"),
        "wood-glue" => (null, "titebond wood glue 8 oz"),
        "pocket-screw-1-1-4in" => (null, "Kreg pocket screws 1-1/4"),
        "contact-cement" => ("contact cement 1 qt", "contact cement quart"),
        "saw-bolt" => ("5/16 x 3 hex bolt", "5/16 x 3 hex bolt"),
        "roofing-screw" => ("metal roofing screws 1-1/2 in", "metal roofing screws 1-1/2 in"),
        "closure-strip" => ("polycarbonate foam closure strip", "polycarbonate foam closure strip"),
        _ => (null, null),
    };

    private static LumberStockLength Length(string stockId, decimal inches, string shopName, int cents)
    {
        var (homeDepot, lowes) = BetterSearch(shopName);
        return new()
        {
            StockId = stockId, Length = inches, ShopName = shopName, PriceCents = cents,
            HomeDepotUrl = HomeDepot(homeDepot ?? shopName), LowesUrl = Lowes(lowes ?? shopName), PriceCheckedOn = StoreChecked,
        };
    }

    private static LumberStockLength[] Boards(string stockId, string name, params int[] cents) =>
        [.. StudLengths.Select((inches, i) => Length(stockId, inches, $"{name} {inches / 12m:0} ft", cents[i]))];

    private static HardwareProduct Item(string code, int? boxSize, int cents, string search, DateTimeOffset? added = null)
    {
        var (homeDepot, lowes) = BetterSearch(code);
        return new()
        {
            Id = code, BoxSize = boxSize, PriceCents = cents, HomeDepotUrl = HomeDepot(homeDepot ?? search),
            LowesUrl = Lowes(lowes ?? search), PriceCheckedOn = StoreChecked, CreatedAt = added ?? PricesSeeded,
        };
    }

    private static HardwareProduct ZeroSixItem(string code, int? boxSize, int cents, string search) =>
        Item(code, boxSize, cents, search, ZeroSixSeeded);

    /// <summary>The purchased items the plans list (CR-25), by their hardware code.</summary>
    public static readonly HardwareProduct[] Hardware =
    [
        Item("screw-3in", 72, 1048, "3 in construction screws"),
        Item("screw-2-5in", 85, 1048, "2 1/2 in construction screws"),
        Item("wall-screw", 50, 2671, "1/4 x 3 1/2 in flat head structural screws"),
        ZeroSixItem("wood-glue", null, 498, "waterproof wood glue 8 fl oz"),
        ZeroSixItem("wood-screw-1-5-8in", 175, 1398, "#8 x 1 5/8 in wood screws"),
        ZeroSixItem("wood-screw-1-1-4in", 100, 898, "#8 x 1 1/4 in wood screws"),
        ZeroSixItem("pocket-screw-1-1-4in", 100, 998, "#8 x 1 1/4 in coarse thread pocket screws"),
        ZeroSixItem("wood-screw-2in", 125, 1398, "#8 x 2 in flat head wood screws"),
        ZeroSixItem("brad-1-1-4in", 1000, 1148, "18 gauge 1 1/4 in brad nails"),
        ZeroSixItem("contact-cement", null, 2598, "contact cement 1 qt"),
        ZeroSixItem("saw-bolt", null, 150, "5/16 x 3 in hex bolt with flat washers and nylon lock nut"),
        ZeroSixItem("exterior-screw", 153, 1098, "#8 x 1 5/8 in exterior screws"),
        ZeroSixItem("exterior-screw-3in", 50, 1398, "#10 x 3 in exterior screws"),
        ZeroSixItem("roofing-screw", 100, 1698, "#10 x 1 1/2 in washered roofing screws for polycarbonate panels"),
        ZeroSixItem("strap-hinge", null, 648, "4 in galvanized T-hinge"),
        ZeroSixItem("closure-strip", null, 325, "corrugated polycarbonate foam closure strip 36 in"),
        // No price: the line shows the feet needed (CR-37 Req 3).
        ZeroSixItem("foam-weatherstrip", null, 0, "3/8 in closed cell foam weatherstrip"),
        new()
        {
            Id = "exterior-screw-3-1-2in", BoxSize = 53, PriceCents = 997, PriceCheckedOn = ShelfChecked, CreatedAt = ShelfSeeded,
            LowesUrl = Lowes("#10 x 3 1/2 in wood deck screws"),
            HomeDepotUrl = "https://www.homedepot.com/p/Grip-Rite-10-x-3-1-2-in-2-Phillips-Bugle-Head-Coarse-Thread-Coated-Exterior-Wood-Screws-1lb-Box-PTN312S1/100161193",
        },
    ];

    private static readonly DateTimeOffset SheetsSeeded = new(2026, 12, 15, 0, 0, 0, TimeSpan.Zero);

    /// <summary>A sheet is sold whole: 48" wide (its <c>ActualWidth</c>) by 96" (its one length), CR-23 Req 2.</summary>
    private const decimal SheetWidth = 48m;

    private const decimal SheetLength = 96m;

    private static LumberStock Sheet(string id, string name, decimal realThickness,
        decimal width = SheetWidth, bool glazing = false, DateTimeOffset? added = null) => new()
    {
        Id = id, DisplayName = name, ActualThickness = realThickness, ActualWidth = width,
        Treated = false, Kind = StockKind.Sheet, Glazing = glazing, Retired = false, CreatedAt = added ?? SheetsSeeded,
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

    /// <summary>CR-37's boards, each sold in 8 ft lengths only.</summary>
    private static readonly (LumberStock Row, string ShopName, int Cents)[] ZeroSixBoards =
    [
        (Board("4x4", "4x4 (untreated pine)", 3.5m, 3.5m), "4x4 untreated pine 8 ft", 1444),
        (Board("1x2", "1x2 (untreated pine)", 0.75m, 1.5m), "1x2 untreated pine 8 ft", 498),
        (Board("cedar-1x6", "1x6 cedar", 0.75m, 5.5m), "1x6 cedar 8 ft", 1827),
        (Board("cedar-2x2", "2x2 cedar", 1.5m, 1.5m), "2x2 cedar 8 ft", 1628),
        (Board("cedar-2x4", "2x4 cedar", 1.5m, 3.5m), "2x4 cedar 8 ft", 1798),
        (Board("cedar-1x2", "1x2 cedar", 0.75m, 1.5m), "1x2 cedar 8 ft", 474),
    ];

    private static LumberStock Board(string id, string name, decimal thickness, decimal width) => new()
    {
        Id = id, DisplayName = name, ActualThickness = thickness, ActualWidth = width,
        Treated = false, Retired = false, CreatedAt = ZeroSixSeeded,
    };

    /// <summary>CR-37's sheets and roof panels, one length each.</summary>
    private static readonly (LumberStock Row, decimal Length, string ShopName, int Cents)[] ZeroSixSheets =
    [
        WoodSheet("birch-plywood-3-4", "3/4 birch plywood", 0.71875m, 8664),
        WoodSheet("mdf-3-4", "3/4 MDF", 0.75m, 5098),
        WoodSheet("laminate", "Plastic laminate", 0.0625m, 6976),
        RoofPanel("poly-corrugated-6ft", 6, 3879),
        RoofPanel("poly-corrugated-8ft", 8, 2898),
    ];

    private static (LumberStock, decimal, string, int) WoodSheet(string id, string name, decimal thickness, int cents) =>
        (Sheet(id, name, thickness, added: ZeroSixSeeded), SheetLength, $"{name} 4x8 ft sheet", cents);

    private static (LumberStock, decimal, string, int) RoofPanel(string id, int feet, int cents)
    {
        var name = $"Corrugated polycarbonate roof panel, 26 in x {feet} ft";
        return (Sheet(id, name, 0.5m, width: 26m, glazing: true, added: ZeroSixSeeded), feet * 12m, name, cents);
    }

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
        .. ZeroSixBoards.Select(b => b.Row),
        .. ZeroSixSheets.Select(s => s.Row),
        Sheet(CabinetPlywood, "3/4 cabinet plywood", 0.71875m, added: ShelfSeeded),
    ];

    private const string CabinetPlywood = "cabinet-plywood-3-4";

    // Sheet prices in cents, by stock id (a sheet has the one length, SheetLength).
    private static readonly Dictionary<string, int> SheetCents = new()
    {
        ["plywood-3-4"] = 4977, ["plywood-1-2"] = 4946, ["plywood-1-4"] = 3000,
        ["hardboard-1-4"] = 2252, ["pegboard-1-4"] = 2598,
    };

    public static readonly LumberStockLength[] StockLengths =
    [
        .. Boards("2x4", "2x4", 378, 542, 572, 758),
        .. Boards("2x4-treated", "2x4 pressure-treated", 468, 778, 938, 1478),
        .. Sheets.Select(s => Length(s.Id, SheetLength, $"{s.DisplayName} 4x8 ft sheet", SheetCents[s.Id])),
        .. ZeroSixBoards.Select(b => Length(b.Row.Id, 96m, b.ShopName, b.Cents)),
        .. ZeroSixSheets.Select(s => Length(s.Row.Id, s.Length, s.ShopName, s.Cents)),
        new()
        {
            StockId = CabinetPlywood, Length = SheetLength, ShopName = "3/4\" cabinet plywood 4x8 ft sheet", PriceCents = 4977, PriceCheckedOn = ShelfChecked,
            LowesUrl = Lowes("3/4 cabinet plywood 4x8"),
            HomeDepotUrl = "https://www.homedepot.com/p/23-32-in-x-4-ft-x-8-ft-Cabinet-Grade-Plywood-Panel-Actual-0-688-in-x-48-in-x-96-in-1077486/302610611",
        },
        // The 4x4 stores carry in this thickness is sanded B/C plywood (EP-Cut-Optimizer/CR-04).
        new()
        {
            StockId = CabinetPlywood, Length = 48m, ShopName = "3/4\" sanded plywood 4x4 ft sheet", PriceCents = 4132, PriceCheckedOn = ShelfChecked,
            LowesUrl = "https://www.lowes.com/pd/3-4-in-Common-Fir-Sanded-Plywood-Application-as-4-x-4/50080988",
            HomeDepotUrl = "https://www.homedepot.com/p/3-4-in-x-4-ft-x-4-ft-B-C-Plywood-Project-Panel-00123/206211955",
        },
    ];
}

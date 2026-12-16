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
        },
        new()
        {
            Id = "hdx-27", Brand = "HDX", Model = "Tough Tote 27 gal", Store = "Home Depot", NominalGallons = 27m,
            RimWidth = 19.625m, Depth = 28.5m, HeightWithLid = 15.25m, LipHeight = 13.625m, RimThickness = 1.25m,
            Verified = false, SourceNote = ListingNote, Retired = false, CreatedAt = AddedByCr11,
        },
        new()
        {
            Id = "commander-27", Brand = "Project Source", Model = "Commander 27 gal", Store = "Lowe's", NominalGallons = 27m,
            RimWidth = 20.625m, Depth = 30.625m, HeightWithLid = 14.5m, LipHeight = 12.875m, RimThickness = 1.25m,
            Verified = false, SourceNote = ListingNote, Retired = false, CreatedAt = AddedByCr11.AddSeconds(1),
        },
        new()
        {
            Id = "members-mark-27", Brand = "Member's Mark", Model = "27 gal", Store = "Sam's Club", NominalGallons = 27m,
            RimWidth = 20.625m, Depth = 30.625m, HeightWithLid = 14.5m, LipHeight = 12.875m, RimThickness = 1.25m,
            Verified = false, SourceNote = ListingNote, Retired = false, CreatedAt = AddedByCr11.AddSeconds(2),
        },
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
    ];

    public static readonly LumberStockLength[] StockLengths =
    [
        .. StudLengths.Select(l => new LumberStockLength { StockId = "2x4", Length = l }),
        .. StudLengths.Select(l => new LumberStockLength { StockId = "2x4-treated", Length = l }),
    ];
}

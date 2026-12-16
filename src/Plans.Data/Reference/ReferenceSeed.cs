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

    public static readonly LumberStockLength[] StockLengths =
    [
        .. StudLengths.Select(l => new LumberStockLength { StockId = "2x4", Length = l }),
        .. StudLengths.Select(l => new LumberStockLength { StockId = "2x4-treated", Length = l }),
        .. Sheets.Select(s => new LumberStockLength { StockId = s.Id, Length = SheetLength }),
    ];
}

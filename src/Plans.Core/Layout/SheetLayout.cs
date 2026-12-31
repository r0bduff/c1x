namespace Plans.Core.Layout;

/// <summary>
/// One part as it lies on the sheet: <paramref name="Width"/> across the sheet and <paramref name="Length"/> along it,
/// <paramref name="At"/> its near corner. <paramref name="Turned"/>: its short side runs along the sheet.
/// </summary>
public sealed record SheetPart(string PartNumber, decimal Width, decimal Length, bool Turned, SheetSpot At)
{
    public string? Letter { get; init; }
}

/// <summary>A place on a sheet: how far along it and how far across.</summary>
public sealed record SheetSpot(decimal Along, decimal Across);

/// <summary>A strip as wide as its sheet, and the parts on it.</summary>
public sealed record SheetStrip(decimal Width, IReadOnlyList<SheetPart> Parts);

/// <summary>One sheet to buy.</summary>
public sealed record CutSheet(IReadOnlyList<SheetStrip> Strips);

/// <summary>Every sheet of one stock, all <paramref name="Width"/> × <paramref name="Length"/> (ST-02 Req 5).</summary>
public sealed record StockSheets(string Stock, decimal Width, decimal Length, IReadOnlyList<CutSheet> Sheets);

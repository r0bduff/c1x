using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Layout;

/// <summary>
/// One part on a strip, as it lies on the sheet: <paramref name="Width"/> across the strip and
/// <paramref name="Length"/> along it. <paramref name="Turned"/>: its short side runs along the strip.
/// </summary>
public sealed record SheetPart(string PartNumber, decimal Width, decimal Length, bool Turned)
{
    public string? Letter { get; init; }

    /// <summary>
    /// Where it lies on its strip, from the strip's start and its near edge, when the parts don't simply follow one
    /// another (<see cref="FewestSheets"/>).
    /// </summary>
    public SheetSpot? At { get; init; }
}

/// <summary>A place on a strip: how far along it and how far across.</summary>
public sealed record SheetSpot(decimal Along, decimal Across);

/// <summary>A strip and its parts in cutting order.</summary>
public sealed record SheetStrip(decimal Width, IReadOnlyList<SheetPart> Parts);

/// <summary>One sheet to buy, its strips in cutting order.</summary>
public sealed record CutSheet(IReadOnlyList<SheetStrip> Strips);

/// <summary>Every sheet of one stock, all <paramref name="Width"/> × <paramref name="Length"/> (ST-02 Req 5).</summary>
public sealed record StockSheets(string Stock, decimal Width, decimal Length, IReadOnlyList<CutSheet> Sheets);

/// <summary>The strip layout of one sheet stock (ST-02).</summary>
internal static class SheetLayouter
{
    /// <exception cref="InvalidOperationException">A part doesn't fit on one sheet (a plan bug).</exception>
    public static StockSheets Build(StockSpec spec, IEnumerable<Part> parts)
    {
        const decimal kerf = BoardLayouter.Kerf;
        var (sheetWidth, sheetLength) = (spec.ActualWidth, spec.LengthsAvailable.Max());
        var sheets = new List<List<(decimal Width, List<SheetPart> Parts)>>();

        var ordered = Pieces(parts)
            .OrderByDescending(p => Math.Min(p.Length, p.Width))
            .ThenByDescending(p => Math.Max(p.Length, p.Width))
            .ThenBy(p => p.PartNumber, StringComparer.Ordinal)
            .ThenBy(p => p.Id, StringComparer.Ordinal);
        foreach (var part in ordered)
        {
            var (shortSide, longSide) = (Math.Min(part.Length, part.Width), Math.Max(part.Length, part.Width));
            var given = new SheetPart(part.PartNumber, shortSide, longSide, Turned: false) { Letter = part.Letter };
            // Preferred first. Glazing is never turned, so a panel's ribs keep running along its length (Req 2).
            SheetPart[] ways = spec.Glazing || shortSide == longSide
                ? [given]
                : [given, given with { Width = longSide, Length = shortSide, Turned = true }];

            if (!AddToStrip(ways))
                StartStrip(part, ways);
        }

        return new(spec.Id, sheetWidth, sheetLength,
            [.. sheets.Select(s => new CutSheet([.. s.Select(strip => new SheetStrip(strip.Width, strip.Parts))]))]);

        bool AddToStrip(SheetPart[] ways)
        {
            foreach (var strip in sheets.SelectMany(s => s))
            {
                var used = strip.Parts.Sum(p => p.Length + kerf);
                if (ways.FirstOrDefault(w => w.Width <= strip.Width && used + w.Length <= sheetLength) is not { } way)
                    continue;
                strip.Parts.Add(way);
                return true;
            }
            return false;
        }

        // A new strip on the first sheet with room for its width, else on a new sheet.
        void StartStrip(Part part, SheetPart[] ways)
        {
            SheetPart? WayOnto(List<(decimal Width, List<SheetPart> Parts)> sheet)
            {
                var used = sheet.Sum(s => s.Width + kerf);
                return ways.FirstOrDefault(w => w.Length <= sheetLength && used + w.Width <= sheetWidth);
            }

            var target = sheets.FirstOrDefault(s => WayOnto(s) is not null);
            if (target is null)
                sheets.Add(target = []);
            var first = WayOnto(target) ?? throw new InvalidOperationException(
                $"Part '{part.Id}' ({part.Length}\" × {part.Width}\") doesn't fit on one {spec.Id} sheet.");
            target.Add((first.Width, [first]));
        }
    }

    // A blank occupies the position of its first member in the plan's part order.
    internal static IEnumerable<Part> Pieces(IEnumerable<Part> parts)
    {
        var blanks = new Dictionary<string, Part>(StringComparer.Ordinal);
        foreach (var part in parts)
        {
            if (part.SheetBlank is not { } blank)
            {
                yield return part;
                continue;
            }

            if (blanks.TryAdd(blank.Id, part))
            {
                yield return part with { Length = blank.Length, Width = blank.Width };
                continue;
            }

            var first = blanks[blank.Id];
            if (first.SheetBlank != blank || first.PartNumber != part.PartNumber || first.Letter != part.Letter)
                throw new InvalidOperationException($"Parts sharing sheet blank '{blank.Id}' must agree on its dimensions, part number and letter.");
        }
    }
}

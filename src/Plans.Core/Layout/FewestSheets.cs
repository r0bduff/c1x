using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Layout;

/// <summary>
/// Sheets packed to use as few as possible (PE-D41). First full-length rips, where the end of a strip is ripped
/// again for narrower parts. If a sheet can be saved, straight cuts that each run clear across what is left, tried in
/// every order it knows. Same parts in, same layout out.
/// </summary>
internal static class FewestSheets
{
    private const decimal Kerf = BoardLayouter.Kerf;

    /// <summary>A sheet as it is cut up: its parts in place and the widths it is ripped to.</summary>
    /// <param name="CrosscutFirst">Some cut across the sheet comes before a rip.</param>
    internal sealed record Packed(IReadOnlyList<SheetPart> Parts, IReadOnlyList<decimal> Rips, bool CrosscutFirst);

    public static StockSheets Build(StockSpec spec, IEnumerable<Part> parts) =>
        new(spec.Id, spec.ActualWidth, spec.LengthsAvailable.Max(),
            [.. Pack(spec, parts).Select(sheet => new CutSheet([new SheetStrip(spec.ActualWidth, sheet.Parts)]))]);

    /// <exception cref="InvalidOperationException">A part doesn't fit on one sheet (a plan bug).</exception>
    internal static IReadOnlyList<Packed> Pack(StockSpec spec, IEnumerable<Part> parts)
    {
        var (width, length) = (spec.ActualWidth, spec.LengthsAvailable.Max());
        // A part half a sheet wide gives up half the saw's cut: ripped down the middle, both come out a hair under.
        decimal Half(decimal size) => size * 2 == width ? size - Kerf / 2 : size;
        var pieces = SheetLayouter.Pieces(parts).Select(part =>
            {
                var (shortSide, longSide) = (Math.Min(part.Length, part.Width), Math.Max(part.Length, part.Width));
                return new Piece(part, shortSide, longSide, Half(shortSide), Half(longSide));
            })
            .OrderByDescending(p => p.Wide).ThenByDescending(p => p.Long)
            .ThenBy(p => p.Part.PartNumber, StringComparer.Ordinal).ThenBy(p => p.Part.Id, StringComparer.Ordinal).ToList();

        var strips = Strips(pieces, width, length);
        return ClearCuts(pieces, width, length, strips.Count - 1) ?? strips;
    }

    /// <summary>A part to cut: its real sides, and the room each takes on the sheet.</summary>
    private sealed record Piece(Part Part, decimal ShortSide, decimal LongSide, decimal Wide, decimal Long)
    {
        /// <summary>Its long side along the sheet, then across it.</summary>
        public (decimal Along, decimal Across, bool Turned)[] Ways { get; } = [(Long, Wide, false), (Wide, Long, true)];

        public SheetPart Lay(bool turned, decimal along, decimal across) =>
            new(Part.PartNumber, turned ? LongSide : ShortSide, turned ? ShortSide : LongSide, turned)
            {
                Letter = Part.Letter, At = new(along, across),
            };
    }

    private sealed class Row { public required decimal High, Across; public decimal Along; }

    private sealed class Strip
    {
        public required decimal Across, Wide;
        public decimal Along;
        /// <summary>What is ripped out of the strip's end, once something narrower than the strip lies there.</summary>
        public List<Row>? Tail;
        public decimal TailAcross;
    }

    private static List<Packed> Strips(List<Piece> pieces, decimal width, decimal length)
    {
        var sheets = new List<(List<Strip> Strips, List<SheetPart> Parts)>();
        foreach (var piece in pieces)
            if (!InRow(piece) && !InStrip(piece))
                NewStrip(piece);

        return
        [
            .. sheets.Select(s => new Packed(s.Parts,
                [.. s.Strips.SelectMany(t => (t.Tail ?? []).Select(row => row.High).Prepend(t.Wide)).Distinct()], CrosscutFirst: false)),
        ];

        bool InRow(Piece piece)
        {
            foreach (var (sheet, strip) in sheets.SelectMany(s => s.Strips.Select(t => (s, t))).Where(x => x.t.Tail is not null))
                foreach (var way in piece.Ways)
                {
                    if (strip.Tail!.Find(r => r.High == way.Across && r.Along + way.Along <= length) is { } row)
                    {
                        sheet.Parts.Add(piece.Lay(way.Turned, row.Along, strip.Across + row.Across));
                        row.Along += way.Along + Kerf;
                        return true;
                    }

                    if (strip.TailAcross + way.Across <= strip.Wide && strip.Along + way.Along <= length)
                    {
                        sheet.Parts.Add(piece.Lay(way.Turned, strip.Along, strip.Across + strip.TailAcross));
                        strip.Tail.Add(new() { High = way.Across, Across = strip.TailAcross, Along = strip.Along + way.Along + Kerf });
                        strip.TailAcross += way.Across + Kerf;
                        return true;
                    }
                }

            return false;
        }

        bool InStrip(Piece piece)
        {
            foreach (var (sheet, strip) in sheets.SelectMany(s => s.Strips.Select(t => (s, t))).Where(x => x.t.Tail is null))
                foreach (var way in piece.Ways)
                {
                    if (strip.Along + way.Along > length || way.Across > strip.Wide)
                        continue;
                    sheet.Parts.Add(piece.Lay(way.Turned, strip.Along, strip.Across));
                    if (way.Across == strip.Wide)
                    {
                        strip.Along += way.Along + Kerf;
                        return true;
                    }

                    strip.Tail = [new() { High = way.Across, Across = 0, Along = strip.Along + way.Along + Kerf }];
                    strip.TailAcross = way.Across + Kerf;
                    return true;
                }

            return false;
        }

        void NewStrip(Piece piece)
        {
            for (var i = 0; ; i++)
            {
                if (i == sheets.Count)
                    sheets.Add(([], []));
                var (strips, parts) = sheets[i];
                var across = strips.Count == 0 ? 0 : strips[^1].Across + strips[^1].Wide + Kerf;
                foreach (var way in piece.Ways.Where(w => w.Along <= length && across + w.Across <= width))
                {
                    strips.Add(new() { Across = across, Wide = way.Across, Along = way.Along + Kerf });
                    parts.Add(piece.Lay(way.Turned, 0, across));
                    return;
                }

                if (strips.Count == 0)
                    throw new InvalidOperationException(
                        $"Part '{piece.Part.Id}' ({piece.Part.Length}\" × {piece.Part.Width}\") doesn't fit on one sheet.");
            }
        }
    }

    private sealed record Free(int Sheet, decimal Along, decimal Across, decimal Length, decimal Width);

    // How to order the parts, which free piece of sheet suits one best (lowest), and which way to cut what is left.
    private static readonly Func<Piece, decimal>[] Orders = [p => p.Long * p.Wide, p => p.Long, p => p.Wide, p => p.Long + p.Wide];
    private static readonly Func<Free, decimal, decimal, decimal>[] Scores =
        [(f, _, _) => f.Length * f.Width, (f, l, w) => Math.Min(f.Length - l, f.Width - w), (f, _, _) => f.Across * 100 + f.Along];
    private static readonly Func<Free, decimal, decimal, bool>[] Crosscuts =
        [(f, l, w) => f.Length - l > f.Width - w, (f, l, w) => f.Length - l <= f.Width - w, (_, _, _) => true, (_, _, _) => false];

    /// <summary>The fewest sheets clear cuts can do it on, or null when that is more than <paramref name="most"/>.</summary>
    private static List<Packed>? ClearCuts(List<Piece> pieces, decimal width, decimal length, int most)
    {
        List<Packed>? best = null;
        foreach (var order in Orders)
        {
            var sorted = pieces.OrderByDescending(order).ThenByDescending(p => p.Long)
                .ThenBy(p => p.Part.PartNumber, StringComparer.Ordinal).ThenBy(p => p.Part.Id, StringComparer.Ordinal).ToList();
            foreach (var score in Scores)
                foreach (var crosscut in Crosscuts)
                    // Only fewer sheets than the best so far are worth having.
                    if (most > 0 && Try(sorted, score, crosscut) is { } found)
                        (best, most) = (found, found.Count - 1);
        }

        return best;

        List<Packed>? Try(List<Piece> sorted, Func<Free, decimal, decimal, decimal> score, Func<Free, decimal, decimal, bool> crosscut)
        {
            var free = new List<Free>();
            var sheets = new List<List<SheetPart>>();
            foreach (var piece in sorted)
            {
                var spot = Best(piece);
                if (spot is null)
                {
                    if (sheets.Count == most)
                        return null;
                    free.Add(new(sheets.Count, 0, 0, length, width));
                    sheets.Add([]);
                    spot = Best(piece);
                }

                var (at, (along, across, turned)) = spot!.Value;
                free.Remove(at);
                sheets[at.Sheet].Add(piece.Lay(turned, at.Along, at.Across));
                var clear = crosscut(at, along, across);   // the crosscut runs clear across, else the rip runs its full length
                Free[] rest =
                [
                    new(at.Sheet, at.Along + along + Kerf, at.Across, at.Length - along - Kerf, clear ? at.Width : across),
                    new(at.Sheet, at.Along, at.Across + across + Kerf, clear ? along : at.Length, at.Width - across - Kerf),
                ];
                free.AddRange(rest.Where(f => f is { Length: > 1, Width: > 1 }));
            }

            return [.. sheets.Select(parts => new Packed(parts, [.. parts.Select(p => Math.Min(p.Width, p.Length)).Distinct()], CrosscutFirst: true))];

            (Free, (decimal Along, decimal Across, bool Turned))? Best(Piece piece) => free
                .SelectMany(f => piece.Ways.Where(w => w.Along <= f.Length && w.Across <= f.Width).Select(w => (Free: f, Way: w)))
                .OrderBy(x => x.Free.Sheet).ThenBy(x => score(x.Free, x.Way.Along, x.Way.Across))
                .Select(x => ((Free, (decimal, decimal, bool))?)x).FirstOrDefault();
        }
    }
}

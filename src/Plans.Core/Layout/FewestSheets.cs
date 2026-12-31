using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Layout;

/// <summary>
/// The sheets of every plan, packed to use as few as possible (PE-D41). First full-length rips, where the end of a strip is ripped
/// again for narrower parts. If a sheet can be saved, or the last one can be a smaller panel (CR-04), straight cuts that
/// each run clear across what is left, tried in every order it knows. Same parts in, same layout out.
/// </summary>
internal static class FewestSheets
{
    private const decimal Kerf = BoardLayouter.Kerf;

    /// <summary>A panel smaller than a full sheet is sold up to this much under its name each way.</summary>
    private const decimal PanelShort = 0.25m;

    /// <summary>A sheet as it is cut up: its parts in place and the widths it is ripped to.</summary>
    /// <param name="CrosscutFirst">Some cut across the sheet comes before a rip.</param>
    internal sealed record Packed(decimal Length, IReadOnlyList<SheetPart> Parts, IReadOnlyList<decimal> Rips, bool CrosscutFirst)
    {
        /// <summary>
        /// The pieces the sheet is first cut into, clear across its width (or along its length), each with its parts.
        /// </summary>
        public IReadOnlyList<(decimal From, decimal Wide, IReadOnlyList<SheetPart> Parts)> Bands(bool across)
        {
            var bands = new List<(decimal From, decimal Wide, IReadOnlyList<SheetPart> Parts)>();
            foreach (var part in Parts.OrderBy(p => across ? p.At.Along : p.At.Across))
            {
                var (from, wide) = across ? (part.At.Along, part.Length) : (part.At.Across, part.Width);
                if (bands.Count > 0 && bands[^1] is var last && from < last.From + last.Wide)
                    bands[^1] = (last.From, Math.Max(last.Wide, from + wide - last.From), [.. last.Parts, part]);
                else
                    bands.Add((from, wide, [part]));
            }

            // Two half-sheet parts side by side share the saw's hair, so their band is measured without it.
            return [.. bands.Select(b => (b.From, Math.Floor(b.Wide * 8) / 8, b.Parts))];
        }
    }

    /// <summary>The full sheets to buy, then the smaller panel when the last sheet can be one.</summary>
    public static IEnumerable<StockSheets> Build(StockSpec spec, IEnumerable<Part> parts, bool crosscutFirst = false) =>
        Pack(spec, parts, crosscutFirst).GroupBy(sheet => sheet.Length).Select(size => new StockSheets(spec.Id, spec.ActualWidth, size.Key,
            [.. size.Select(sheet => new CutSheet([new SheetStrip(spec.ActualWidth, sheet.Parts)]))]));

    /// <param name="crosscutFirst">Parts short enough to cut across the sheet use up as little of its length as they can (CR-04).</param>
    /// <exception cref="InvalidOperationException">A part doesn't fit on one sheet (a plan bug).</exception>
    internal static IReadOnlyList<Packed> Pack(StockSpec spec, IEnumerable<Part> parts, bool crosscutFirst = false)
    {
        var (width, length) = (spec.ActualWidth, spec.LengthsAvailable.Max());
        // A part half a sheet wide gives up half the saw's cut: ripped down the middle, both come out a hair under.
        decimal Half(decimal size) => size * 2 == width ? size - Kerf / 2 : size;
        var pieces = Pieces(parts).Select(part =>
            {
                var (shortSide, longSide) = (Math.Min(part.Length, part.Width), Math.Max(part.Length, part.Width));
                return new Piece(part, shortSide, longSide, Half(shortSide), Half(longSide), spec.Glazing); // a panel's ribs keep running along its length
            })
            .OrderByDescending(p => p.Wide).ThenByDescending(p => p.Long)
            .ThenBy(p => p.Part.PartNumber, StringComparer.Ordinal).ThenBy(p => p.Part.Id, StringComparer.Ordinal).ToList();

        var strips = Strips(pieces, width, length);
        crosscutFirst &= pieces.All(p => p.LongSide <= width);
        // From the least to buy up. Strips has the parts on full sheets already, so this always ends.
        for (var count = 1; ; count++)
            foreach (var last in spec.LengthsAvailable.Order())
            {
                if (!crosscutFirst && count == strips.Count && last == length)
                    return strips;
                var tries = ClearCuts(pieces, width, [.. Enumerable.Repeat(length, count - 1), last], length);
                if ((crosscutFirst ? tries.MinBy(sheets => sheets[^1].Parts.Max(p => p.At.Along + p.Length)) : tries.FirstOrDefault()) is { } found)
                    return found;
            }
    }

    /// <summary>A part to cut: its real sides, and the room each takes on the sheet.</summary>
    private sealed record Piece(Part Part, decimal ShortSide, decimal LongSide, decimal Wide, decimal Long, bool Fixed)
    {
        /// <summary>Its long side along the sheet, then across it unless its direction is fixed.</summary>
        public (decimal Along, decimal Across, bool Turned)[] Ways { get; } =
            Fixed ? [(Long, Wide, false)] : [(Long, Wide, false), (Wide, Long, true)];

        public SheetPart Lay(bool turned, decimal along, decimal across) =>
            new(Part.PartNumber, turned ? LongSide : ShortSide, turned ? ShortSide : LongSide, turned, new(along, across)) { Letter = Part.Letter };
    }

    // A blank occupies the position of its first member in the plan's part order.
    private static IEnumerable<Part> Pieces(IEnumerable<Part> parts)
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
            .. sheets.Select(s => new Packed(length, s.Parts,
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

    /// <summary>Every way clear cuts get all the parts out of sheets of these <paramref name="lengths"/>.</summary>
    private static IEnumerable<List<Packed>> ClearCuts(List<Piece> pieces, decimal width, decimal[] lengths, decimal full)
    {
        if (pieces.Sum(p => p.Wide * p.Long) > width * lengths.Sum())
            yield break;

        foreach (var order in Orders)
        {
            var sorted = pieces.OrderByDescending(order).ThenByDescending(p => p.Long)
                .ThenBy(p => p.Part.PartNumber, StringComparer.Ordinal).ThenBy(p => p.Part.Id, StringComparer.Ordinal).ToList();
            foreach (var score in Scores)
                foreach (var crosscut in Crosscuts)
                    if (Try(sorted, score, crosscut) is { } found)
                        yield return found;
        }

        List<Packed>? Try(List<Piece> sorted, Func<Free, decimal, decimal, decimal> score, Func<Free, decimal, decimal, bool> crosscut)
        {
            var free = new List<Free>();
            var sheets = new List<List<SheetPart>>();
            foreach (var piece in sorted)
            {
                var spot = Best(piece);
                if (spot is null)
                {
                    if (sheets.Count == lengths.Length)
                        return null;
                    var size = lengths[sheets.Count];
                    var under = size < full ? PanelShort : 0;
                    free.Add(new(sheets.Count, 0, 0, size - under, width - under));
                    sheets.Add([]);
                    spot = Best(piece);
                }

                if (spot is not var (at, (along, across, turned)))
                    return null;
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

            return [.. sheets.Select((parts, i) => new Packed(lengths[i], parts, [.. parts.Select(p => Math.Min(p.Width, p.Length)).Distinct()], CrosscutFirst: true))];

            (Free, (decimal Along, decimal Across, bool Turned))? Best(Piece piece) => free
                .SelectMany(f => piece.Ways.Where(w => w.Along <= f.Length && w.Across <= f.Width).Select(w => (Free: f, Way: w)))
                .OrderBy(x => x.Free.Sheet).ThenBy(x => score(x.Free, x.Way.Along, x.Way.Across))
                .Select(x => ((Free, (decimal, decimal, bool))?)x).FirstOrDefault();
        }
    }
}

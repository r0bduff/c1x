using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Layout;

/// <summary>What a buy-list line is bought as.</summary>
public enum BuyKind
{
    Board,
    Sheet,
}

/// <summary>
/// One piece cut from a board: the part it makes, its letter when the plan declares one (CR-22),
/// and how many parts it yields once ripped (ST-01 Req 3, 5).
/// </summary>
public sealed record BoardPiece(string PartNumber, decimal Length, int Parts)
{
    public string? Letter { get; init; }
}

/// <summary>One board to buy: its pieces in cutting order and the length left over (kerfs counted).</summary>
public sealed record Board(IReadOnlyList<BoardPiece> Pieces, decimal Leftover);

/// <summary>Every board of one stock and length; a stock bought in two lengths has two of these (CR-05).</summary>
public sealed record StockBoards(string Stock, decimal BoardLength, IReadOnlyList<Board> Boards);

/// <summary>One line of the shopping list: <paramref name="Count"/> of <paramref name="Stock"/> at <paramref name="Length"/>.</summary>
public sealed record BuyLine(string Stock, BuyKind Kind, decimal Length, int Count)
{
    /// <summary>A sheet's width, so its size is <c>Width × Length</c>; null for a board.</summary>
    public decimal? Width { get; init; }
}

/// <summary>The boards to buy and how to cut each one (ST-01 Req 5), the sheets beside them (ST-02 Req 5).</summary>
public sealed record BoardLayout(IReadOnlyList<StockBoards> Stocks, IReadOnlyList<BuyLine> BuyList)
{
    /// <summary>Empty when the plan has no sheet parts.</summary>
    public IReadOnlyList<StockSheets> Sheets { get; init; } = [];
}

/// <summary>
/// The plan-agnostic layout: boards (ST-01) first-fit, longest piece first, with the saw kerf
/// between pieces; sheets by <see cref="SheetLayouter"/> or, when the plan asks, <see cref="FewestSheets"/>. Same parts in, same layout out:
/// no randomness (Req 4).
/// </summary>
public static class BoardLayouter
{
    /// <summary>The saw kerf (Req 2): between pieces on a board and between the parts of a rip.</summary>
    public const decimal Kerf = 0.125m;

    /// <summary>The longest board most people can get home, in inches, and the share a longer one must save to be worth it (CR-05).</summary>
    private const decimal EasyToMove = 120, WorthHauling = 0.2m;

    /// <exception cref="InvalidOperationException">A part is longer than any board sold in its stock, or too big for one sheet (a plan bug).</exception>
    public static BoardLayout Build(IReadOnlyList<Part> parts, ReferenceValues reference, bool crosscutSheetsFirst = false,
        bool fewestSheets = false)
    {
        var stocks = new List<StockBoards>();
        var sheets = new List<StockSheets>();
        var buyList = new List<BuyLine>();

        foreach (var byStock in parts.Where(p => p.Role == PartRole.Cut).GroupBy(p => p.Stock).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            if (!reference.Stock.TryGetValue(byStock.Key, out var spec) || spec.LengthsAvailable.Count == 0)
                continue;

            if (spec.Kind == StockKind.Sheet)
            {
                StockSheets[] sizes = (fewestSheets || crosscutSheetsFirst) && !spec.Glazing
                    ? [.. FewestSheets.Build(spec, byStock, crosscutSheetsFirst)]
                    : [SheetLayouter.Build(spec, byStock)];
                sheets.AddRange(sizes);
                buyList.AddRange(sizes.Select(size => new BuyLine(spec.Id, BuyKind.Sheet, size.Length, size.Sheets.Count) { Width = size.Width }));
                continue;
            }

            // Identical parts share a size, so they are cut together; ties go by part number, then part id (Req 4).
            var pieces = byStock
                .GroupBy(p => (p.PartNumber, p.Letter, p.Length, p.Width))
                .Select(g => (g.Key.PartNumber, g.Key.Letter, g.Key.Length, g.Key.Width, FirstId: g.Min(p => p.Id)!, Count: g.Count()))
                .OrderByDescending(g => g.Length).ThenBy(g => g.PartNumber, StringComparer.Ordinal).ThenBy(g => g.FirstId, StringComparer.Ordinal)
                .SelectMany(g => PiecesFor(g.PartNumber, g.Length, g.Width, g.Count, spec.ActualWidth)
                    .Select(piece => piece with { Letter = g.Letter }));

            foreach (var size in CheapestBoards(spec, [.. pieces]).GroupBy(b => b.Length).OrderBy(g => g.Key))
            {
                stocks.Add(new(spec.Id, size.Key, [.. size.Select(b => b.Board)]));
                buyList.Add(new(spec.Id, BuyKind.Board, size.Key, size.Count()));
            }
        }

        return new(stocks, buyList) { Sheets = sheets };
    }

    /// <summary>
    /// The cheapest boards that people can move by hand, a longer one only for a piece that needs it. When longer boards
    /// throughout cost at least <see cref="WorthHauling"/> less, those (CR-05).
    /// </summary>
    private static List<(decimal Length, Board Board)> CheapestBoards(StockSpec spec, IReadOnlyList<BoardPiece> pieces)
    {
        var lengths = spec.LengthsAvailable.Order().ToList();
        if (pieces[0].Length > lengths[^1])
            throw new InvalidOperationException(
                $"No {spec.Id} board is long enough for the {pieces[0].Length}\" part; the longest is {lengths[^1]}\".");

        var tries = lengths.Select(least => (Least: least, Boards: FirstFit(least)))
            .Select(t => (t.Least, t.Boards, Cost: t.Boards.Sum(b => spec.Offers.GetValueOrDefault(b.Length)?.PriceCents ?? b.Length)))
            .ToList();
        var (byHand, any) = (tries.Where(t => t.Least <= Math.Max(EasyToMove, lengths[0])).MinBy(t => t.Cost), tries.MinBy(t => t.Cost));
        return any.Cost <= byHand.Cost * (1 - WorthHauling) ? any.Boards : byHand.Boards;

        // First fit, longest first, on boards of at least this length; then each board as short as its pieces allow.
        List<(decimal Length, Board Board)> FirstFit(decimal least)
        {
            var boards = new List<(List<BoardPiece> Pieces, decimal Used, decimal Room)>();
            foreach (var piece in pieces)
            {
                var index = boards.FindIndex(b => b.Used + Kerf + piece.Length <= b.Room);
                if (index < 0)
                    boards.Add(([piece], piece.Length, lengths.First(l => l >= least && l >= piece.Length)));
                else
                {
                    boards[index].Pieces.Add(piece);
                    boards[index] = boards[index] with { Used = boards[index].Used + Kerf + piece.Length };
                }
            }

            return [.. boards.Select(b => (Length: lengths.First(l => l >= b.Used), b)).Select(x => (x.Length, new Board(x.b.Pieces, x.Length - x.b.Used)))];
        }
    }

    /// <summary>
    /// The pieces to cut for <paramref name="count"/> identical parts: a part narrower than the stock
    /// comes from a full-width piece ripped lengthwise, <c>floor((stock + kerf) / (part + kerf))</c> to a piece (Req 3).
    /// </summary>
    private static IEnumerable<BoardPiece> PiecesFor(string partNumber, decimal length, decimal width, int count, decimal stockWidth)
    {
        var perPiece = Math.Max(1, (int)Math.Floor((stockWidth + Kerf) / (width + Kerf)));
        for (var left = count; left > 0; left -= perPiece)
            yield return new(partNumber, length, Math.Min(perPiece, left));
    }
}

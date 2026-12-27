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

/// <summary>Every board of one stock, all the same length (ST-01 Req 1).</summary>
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
/// between pieces; sheets (ST-02) by <see cref="SheetLayouter"/>. Same parts in, same layout out:
/// no randomness (Req 4).
/// </summary>
public static class BoardLayouter
{
    /// <summary>The saw kerf (Req 2): between pieces on a board and between the parts of a rip.</summary>
    public const decimal Kerf = 0.125m;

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
                var sheetStock = fewestSheets && !spec.Glazing
                    ? FewestSheets.Build(spec, byStock)
                    : SheetLayouter.Build(spec, byStock, crosscutSheetsFirst);
                sheets.Add(sheetStock);
                buyList.Add(new(spec.Id, BuyKind.Sheet, sheetStock.Length, sheetStock.Sheets.Count) { Width = sheetStock.Width });
                continue;
            }

            var longest = byStock.Max(p => p.Length);
            var boardLength = spec.LengthsAvailable.Order().Cast<decimal?>().FirstOrDefault(length => length >= longest)
                ?? throw new InvalidOperationException(
                    $"No {spec.Id} board is long enough for the {longest}\" part; the longest is {spec.LengthsAvailable.Max()}\".");

            // Identical parts share a size, so they are cut together; ties go by part number, then part id (Req 4).
            var pieces = byStock
                .GroupBy(p => (p.PartNumber, p.Letter, p.Length, p.Width))
                .Select(g => (g.Key.PartNumber, g.Key.Letter, g.Key.Length, g.Key.Width, FirstId: g.Min(p => p.Id)!, Count: g.Count()))
                .OrderByDescending(g => g.Length).ThenBy(g => g.PartNumber, StringComparer.Ordinal).ThenBy(g => g.FirstId, StringComparer.Ordinal)
                .SelectMany(g => PiecesFor(g.PartNumber, g.Length, g.Width, g.Count, spec.ActualWidth)
                    .Select(piece => piece with { Letter = g.Letter }));

            var boards = new List<(List<BoardPiece> Pieces, decimal Used)>();
            foreach (var piece in pieces)
            {
                var index = boards.FindIndex(b => b.Used + Kerf + piece.Length <= boardLength);
                if (index < 0)
                    boards.Add(([piece], piece.Length));
                else
                {
                    boards[index].Pieces.Add(piece);
                    boards[index] = (boards[index].Pieces, boards[index].Used + Kerf + piece.Length);
                }
            }

            stocks.Add(new(spec.Id, boardLength, [.. boards.Select(b => new Board(b.Pieces, boardLength - b.Used))]));
            buyList.Add(new(spec.Id, BuyKind.Board, boardLength, boards.Count));
        }

        return new(stocks, buyList) { Sheets = sheets };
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

using Plans.Core.Engine;
using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.Results;
using Plans.Core.Tests.ToteWall;

namespace Plans.Core.Tests.Layout;

/// <summary>EP-Cut-Optimizer/ST-01: the boards to buy and how to cut each one.</summary>
public class BoardLayoutTests
{
    private static BoardLayout LayoutOf(string goldenId)
    {
        var result = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(goldenId)));
        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        return result.Layout!;
    }

    private static string Buy(BoardLayout layout) =>
        string.Join(", ", layout.BuyList.Select(l => $"{l.Stock} x {l.Length / 12m} ft x {l.Count}"));

    private static IEnumerable<BoardPiece> Pieces(BoardLayout layout, string stock, string partNumber) =>
        layout.Stocks.Single(s => s.Stock == stock).Boards.SelectMany(b => b.Pieces).Where(p => p.PartNumber == partNumber);

    /// <summary>Test parts of one stock (2x4, 3 1/2" wide) with the given lengths.</summary>
    private static List<Part> Parts(params decimal[] lengths) => [.. lengths.Select((length, i) =>
        SampleResults.Lumber($"p{i}", $"P-{i:00}", length, SampleResults.AlongX_FlatOnFloor, new Vec3(0, 0, 0), 1))];

    private static BoardLayout Layout(IReadOnlyList<Part> parts) =>
        BoardLayouter.Build(parts, new ReferenceValues([], [KeyValuePair.Create("2x4", InMemoryReferenceDataProvider.TwoByFour)]));

    private static string Describe(BoardLayout layout) => string.Join("|", layout.Stocks.SelectMany(s => s.Boards.Select(b =>
        $"{s.Stock}/{s.BoardLength}:{string.Join(",", b.Pieces.Select(p => $"{p.PartNumber}={p.Length}x{p.Parts}"))}@{b.Leftover}")));

    [Fact]
    public void ST01_AC1_TheDefaultToteWallBuysTwentyOneBoardsAndTwoTreated()
    {
        Assert.Equal("2x4 x 8 ft x 21, 2x4-treated x 8 ft x 2", Buy(LayoutOf("TW-GC-01")));
    }

    [Fact]
    public void ST01_AC2_TheRailsComeFromSevenBoardsOfThirtyInchPiecesEachRippedInTwo()
    {
        var layout = LayoutOf("TW-GC-01");
        var boards = layout.Stocks.Single(s => s.Stock == "2x4").Boards
            .Where(b => b.Pieces.Any(p => p.PartNumber == "R-01")).ToList();

        Assert.Equal([3, 3, 3, 3, 3, 3, 2], boards.Select(b => b.Pieces.Count));
        Assert.All(boards.SelectMany(b => b.Pieces), p => Assert.Equal((30m, 2), (p.Length, p.Parts)));
        Assert.Equal(40, boards.SelectMany(b => b.Pieces).Sum(p => p.Parts));
    }

    [Fact]
    public void ST01_AC3_EveryUprightIsOnItsOwnBoardAndLeftoverIsLengthMinusPiecesAndKerfs()
    {
        var layout = LayoutOf("TW-GC-01");
        var boards = layout.Stocks.Single(s => s.Stock == "2x4").Boards;

        var uprightBoards = boards.Where(b => b.Pieces.Any(p => p.PartNumber == "U-01")).ToList();
        Assert.Equal(10, uprightBoards.Count);
        Assert.All(uprightBoards, b => Assert.Equal(["U-01"], b.Pieces.Select(p => p.PartNumber)));
        Assert.Equal(96m - 81.5m, uprightBoards[0].Leftover);

        var railBoard = boards.First(b => b.Pieces.Any(p => p.PartNumber == "R-01"));
        Assert.Equal(96m - (3 * 30m + 2 * BoardLayouter.Kerf), railBoard.Leftover);
    }

    [Fact]
    public void ST01_AC4_WholeBoardRailsAreNotRipped()
    {
        var layout = LayoutOf("TW-GC-11");

        Assert.Equal("2x4 x 8 ft x 28, 2x4-treated x 8 ft x 2", Buy(layout));
        var rails = Pieces(layout, "2x4", "R-02").ToList();
        Assert.Equal(40, rails.Count);
        Assert.All(rails, p => Assert.Equal(1, p.Parts));
    }

    [Fact]
    public void ST01_AC5_FirstFitLongestFirstWithKerfBetweenPieces()
    {
        var layout = Layout(Parts(46m, 4m, 50m, 46m));

        var boards = layout.Stocks.Single().Boards;
        Assert.Equal([[50m, 4m], [46m, 46m]], boards.Select(b => b.Pieces.Select(p => p.Length).ToArray()));
        Assert.Equal(2, layout.BuyList.Single().Count);
    }

    [Fact]
    public void ST01_AC3_NoBoardHoldsMoreThanItsLengthAcrossMixedLengths()
    {
        var layout = Layout(Parts(93m, 70m, 70m, 45m, 33m, 25m, 25m, 25m, 12m, 12m, 3m, 95.9m, 48m, 48m));

        var stock = layout.Stocks.Single();
        Assert.Equal(96m, stock.BoardLength);
        Assert.All(stock.Boards, b =>
        {
            var used = b.Pieces.Sum(p => p.Length) + (b.Pieces.Count - 1) * BoardLayouter.Kerf;
            Assert.True(used <= stock.BoardLength);
            Assert.Equal(stock.BoardLength - used, b.Leftover);
        });
        Assert.Equal(14, stock.Boards.SelectMany(b => b.Pieces).Sum(p => p.Parts));
    }

    [Fact]
    public void ST01_AC6_TheSameInputsGiveTheSameLayout()
    {
        Assert.Equal(Describe(LayoutOf("TW-GC-01")), Describe(LayoutOf("TW-GC-01")));
        Assert.Equal(Describe(Layout(Parts(46m, 4m, 50m, 46m))), Describe(Layout(Parts(46m, 4m, 50m, 46m))));
    }

    [Fact]
    public void ST01_AC7_ACallWithErrorsHasNoLayout()
    {
        var result = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-08")));

        Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);
        Assert.Null(result.Layout);
    }

    [Fact]
    public void CR05_AC2_AWideRackBuysLongBoardsOnlyForItsLongParts()
    {
        Assert.Equal("2x4 x 8 ft x 32, 2x4 x 12 ft x 2, 2x4 x 16 ft x 2, 2x4-treated x 16 ft x 2", Buy(LayoutOf("TW-GC-05")));
    }

    [Fact]
    public void ST01_Req3_APartTooLongForTheStockIsAPlanBugNotAnAnswer()
    {
        Assert.Throws<InvalidOperationException>(() => Layout(Parts(193m)));
    }

    [Fact]
    public void ST01_Req6_ReferencePartsAreNotInTheLayout()
    {
        var parts = Parts(50m);
        parts.Add(parts[0] with { Id = "tote", PartNumber = "B-01", Role = PartRole.Reference, Stock = "greenmade-27" });

        Assert.Equal(["P-00"], Layout(parts).Stocks.Single().Boards.SelectMany(b => b.Pieces).Select(p => p.PartNumber));
    }

    [Fact]
    public void ST01_Req6_SheetsAreNotInTheLayout()
    {
        // A sheet (CR-23) is sold in a 96" length too, so only its kind keeps it out.
        var plywood = InMemoryReferenceDataProvider.TwoByFour with { Id = "plywood", ActualWidth = 48m, Kind = StockKind.Sheet };
        var parts = Parts(50m);
        parts.Add(parts[0] with { Id = "panel", PartNumber = "S-01", Stock = "plywood" });

        var layout = BoardLayouter.Build(parts, new ReferenceValues([],
            [KeyValuePair.Create("2x4", InMemoryReferenceDataProvider.TwoByFour), KeyValuePair.Create("plywood", plywood)]));

        Assert.Equal(["2x4"], layout.Stocks.Select(s => s.Stock));
        Assert.Equal(["plywood"], layout.Sheets.Select(s => s.Stock));
    }

    [Fact]
    public void ST01_Req5_EachPieceCarriesItsPartsLetter()
    {
        var parts = Parts(50m, 40m);
        parts[0] = parts[0] with { Letter = "A" };

        var pieces = Layout(parts).Stocks.Single().Boards.SelectMany(b => b.Pieces).ToList();

        Assert.Equal([("P-00", "A"), ("P-01", null)], pieces.Select(p => (p.PartNumber, p.Letter)));
    }

    private static BoardLayout Priced(int[] cents, params decimal[] lengths) => BoardLayouter.Build(Parts(lengths), new ReferenceValues([],
        [KeyValuePair.Create("2x4", InMemoryReferenceDataProvider.TwoByFour with
        {
            Offers = InMemoryReferenceDataProvider.StudsAt(cents),
        })]));

    [Fact]
    public void CR05_OnlyAPieceThatNeedsALongBoardGetsOne()
    {
        Assert.Equal("2x4 x 8 ft x 2, 2x4 x 12 ft x 1", Buy(Priced([378, 542, 572, 758], 130, 80, 80)));
    }

    [Theory]
    [InlineData(604, "2x4 x 16 ft x 2")]   // 1,208 against 1,512: just over a fifth less
    [InlineData(606, "2x4 x 8 ft x 4")]
    public void CR05_LongBoardsWinOnlyWhenTheySaveAFifth(int sixteenFeet, string bought)
    {
        // Four 80" pieces: one to an 8, 10 or 12 ft board, two to a 16.
        Assert.Equal(bought, Buy(Priced([378, 542, 572, sixteenFeet], 80, 80, 80, 80)));
    }
}

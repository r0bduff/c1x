using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.Results;
using Plans.Core.Tests.ToteWall;

namespace Plans.Core.Tests.Layout;

/// <summary>EP-Cut-Optimizer/ST-02: the sheets to buy, packed the same way for every plan.</summary>
public class SheetLayoutTests
{
    private const string Plywood = "plywood-3-4";
    private const string Pegboard = "pegboard-1-4";
    private const string Glazed = "glazed-test";
    private const string Poly = "poly-corrugated-8ft";

    private static StockSpec Sheet(string id, decimal width = 48m, bool glazing = false) =>
        SheetGoodsTests.Plywood with { Id = id, ActualWidth = width, Glazing = glazing };

    /// <summary>One part per (width, length) on <paramref name="stock"/>, numbered in order.</summary>
    private static List<Part> Parts(string stock, params (decimal Width, decimal Length)[] sizes) =>
        [.. sizes.Select((size, i) => SampleResults.Lumber($"{stock}{i}", $"S-{i:00}", size.Length, SampleResults.AlongX_FlatOnFloor, new Vec3(0, 0, 0), 1)
            with { Stock = stock, Width = size.Width })];

    private static BoardLayout Layout(IEnumerable<Part> parts, bool crosscutFirst = false) => BoardLayouter.Build([.. parts], new ReferenceValues([],
        new[] { Sheet(Plywood), Sheet(Pegboard), Sheet(Glazed, glazing: true), Sheet(Poly, 26m, glazing: true) }
            .Select(s => KeyValuePair.Create(s.Id, s))), crosscutFirst);

    /// <summary>Each sheet's parts: <c>part=across x along</c> and where, with T when turned.</summary>
    private static string Describe(BoardLayout layout) => string.Join(" / ", layout.Sheets.SelectMany(stock => stock.Sheets.Select(sheet =>
        $"{stock.Stock}: " + string.Join(", ", sheet.Strips.Single().Parts.Select(p =>
            $"{p.PartNumber}={p.Width}x{p.Length}{(p.Turned ? "T" : "")} at {p.At.Along},{p.At.Across}")))));

    private static (decimal, decimal)[] Times(int count, decimal width, decimal length) => [.. Enumerable.Repeat((width, length), count)];

    [Fact]
    public void CR04_SixPanelsNowFitTheOneSheetTheirAreaDoes()
    {
        Assert.Single(Layout(Parts(Plywood, Times(6, 24, 30))).Sheets.Single().Sheets);
    }

    [Fact]
    public void CR03_Req4_PartsSharingABlankMustAgreeOnIt()
    {
        var parts = Parts(Plywood, (3.5m, 28), (3.5m, 28));
        Assert.Throws<InvalidOperationException>(() => Layout(parts.Select((p, i) =>
            p with { PartNumber = "S-00", SheetBlank = new SheetBlank("cleats", 6.5m + i, 28) })));
    }

    [Fact]
    public void ST02_AC2_FourFullLengthStripsFitOneSheet()
    {
        Assert.Single(Layout(Parts(Plywood, Times(4, 11.75m, 96))).Sheets.Single().Sheets);
    }

    [Fact]
    public void ST02_AC3_TwoWidePanelsTakeASheetEach()
    {
        Assert.Equal(2, Layout(Parts(Plywood, Times(2, 47, 60))).Sheets.Single().Sheets.Count);
    }

    [Fact]
    public void ST02_AC4_EachStockHasItsOwnSheets()
    {
        var layout = Layout([.. Parts(Plywood, (10, 20)), .. Parts(Pegboard, (10, 20))]);

        Assert.Equal("pegboard-1-4: S-00=10x20 at 0,0 / plywood-3-4: S-00=10x20 at 0,0", Describe(layout));
        Assert.Equal([(Pegboard, 1), (Plywood, 1)], layout.BuyList.Select(l => (l.Stock, l.Count)));
    }

    [Fact]
    public void ST02_AC5_TheToteWallHasNoSheetLayout()
    {
        var layout = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01"))).Layout!;

        Assert.Empty(layout.Sheets);
        Assert.All(layout.BuyList, l => Assert.Equal((BuyKind.Board, null), (l.Kind, l.Width)));
    }

    [Fact]
    public void ST02_AC6_TheSameInputsGiveTheSameLayout()
    {
        var parts = Parts(Plywood, (10, 22), (24, 30), (11.75m, 96), (10, 22));

        Assert.Equal(Describe(Layout(parts)), Describe(Layout(Enumerable.Reverse(parts))));
    }

    [Fact]
    public void ST02_AC8_TheBuyListHasOneSheetLineWithItsSizeAndCount()
    {
        var line = Assert.Single(Layout(Parts(Plywood, Times(2, 47, 60))).BuyList);

        Assert.Equal(new BuyLine(Plywood, BuyKind.Sheet, 96, 2) { Width = 48 }, line);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ST02_AC9_APartOnGlazingIsNeverTurned(bool crosscutFirst)
    {
        // Turned, the second part would fit at the end of the first.
        Assert.Equal("glazed-test: S-00=24x75.875 at 0,0, S-01=10x22 at 0,24.0625",
            Describe(Layout(Parts(Glazed, (24, 75.875m), (10, 22)), crosscutFirst)));
    }

    [Fact]
    public void ST02_AC9_TheColdFrameRoofTakesTwoPanels()
    {
        var sheets = Layout(Parts(Poly, Times(4, 26, 47.9375m))).Sheets.Single().Sheets;

        Assert.Equal(2, sheets.Count);
        Assert.All(sheets, s => Assert.Equal(2, s.Strips.Single().Parts.Count));
    }

    [Fact]
    public void ST02_Req2_APartTooBigForASheetIsAPlanBugNotAnAnswer()
    {
        Assert.Throws<InvalidOperationException>(() => Layout(Parts(Plywood, (49, 50))));
    }
}

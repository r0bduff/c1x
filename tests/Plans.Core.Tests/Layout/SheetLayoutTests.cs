using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.Results;
using Plans.Core.Tests.ToteWall;

namespace Plans.Core.Tests.Layout;

/// <summary>EP-Cut-Optimizer/ST-02: the sheets to buy, from a strip layout.</summary>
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

    /// <summary>Each sheet as its strips: <c>width[part=across x along]</c>, with T when turned.</summary>
    private static string Describe(BoardLayout layout) => string.Join(" / ", layout.Sheets.SelectMany(stock => stock.Sheets.Select(sheet =>
        $"{stock.Stock}: " + string.Join(" + ", sheet.Strips.Select(strip =>
            $"{strip.Width}[{string.Join(", ", strip.Parts.Select(p => $"{p.PartNumber}={p.Width}x{p.Length}{(p.Turned ? "T" : "")}"))}]")))));

    private static (decimal, decimal)[] Times(int count, decimal width, decimal length) => [.. Enumerable.Repeat((width, length), count)];

    [Fact]
    public void ST02_AC1_SixPanelsTakeTwoSheetsThoughByAreaTheyFitOne()
    {
        Assert.Equal(
            "plywood-3-4: 24[S-00=24x30, S-01=24x30, S-02=24x30] / plywood-3-4: 24[S-03=24x30, S-04=24x30, S-05=24x30]",
            Describe(Layout(Parts(Plywood, Times(6, 24, 30)))));
    }

    [Fact]
    public void CR03_AC3_DefaultLayoutKeepsTheST02StripsAndCutsAlong()
    {
        var layout = Layout(Parts(Plywood, (10, 22), (24, 30)));
        Assert.Equal(SheetCutDirection.Along, Assert.Single(layout.Sheets).CutFirst);
        Assert.Equal("plywood-3-4: 24[S-01=24x30, S-00=10x22]", Describe(layout));
    }

    [Fact]
    public void CR03_Req2_AStripGoesOnTheFirstSheetWithRoomAndAPieceJoinsTheFirstStripStarted()
    {
        // The 20" strip needs sheet 2; the later 7" strip still fits sheet 1. The last piece matches both, and the 20" strip came first.
        Assert.Equal("plywood-3-4: 48[S-00=48x48] + 40[S-01=40x48] + 7[S-03=7x25] / plywood-3-4: 20[S-02=20x30, S-04=20x7T]",
            Describe(Layout(Parts(Plywood, (48, 48), (40, 48), (20, 30), (7, 25), (7, 20)), crosscutFirst: true)));
    }

    [Fact]
    public void CR03_GlazingStaysAlongWhenThePlanAsksForCrosscutFirst()
    {
        var layout = Layout(Parts(Glazed, (10, 22), (24, 30)), crosscutFirst: true);
        Assert.Equal(SheetCutDirection.Along, Assert.Single(layout.Sheets).CutFirst);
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
        var sheet = Assert.Single(Layout(Parts(Plywood, Times(4, 11.75m, 96))).Sheets.Single().Sheets);

        Assert.Equal([11.75m, 11.75m, 11.75m, 11.75m], sheet.Strips.Select(s => s.Width));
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

        Assert.Equal("pegboard-1-4: 10[S-00=10x20] / plywood-3-4: 10[S-00=10x20]", Describe(layout));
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
        var line = Assert.Single(Layout(Parts(Plywood, Times(6, 24, 30))).BuyList);

        Assert.Equal(new BuyLine(Plywood, BuyKind.Sheet, 96, 2) { Width = 48 }, line);
    }

    [Fact]
    public void ST02_AC9_APartIsTurnedIntoAStripBeforeANewStripStarts()
    {
        Assert.Equal("plywood-3-4: 24[S-00=24x75.875, S-01=22x10T]", Describe(Layout(Parts(Plywood, (24, 75.875m), (10, 22)))));
    }

    [Fact]
    public void ST02_AC9_APartOnGlazingIsNeverTurned()
    {
        Assert.Equal("glazed-test: 24[S-00=24x75.875] + 10[S-01=10x22]", Describe(Layout(Parts(Glazed, (24, 75.875m), (10, 22)))));
    }

    [Fact]
    public void ST02_AC9_TheColdFrameRoofTakesTwoPanels()
    {
        var sheets = Layout(Parts(Poly, Times(4, 26, 47.9375m))).Sheets.Single().Sheets;

        Assert.Equal(2, sheets.Count);
        Assert.All(sheets, s => Assert.Equal((26m, 2), (s.Strips.Single().Width, s.Strips.Single().Parts.Count)));
    }

    [Fact]
    public void ST02_Req2_ANewStripGoesOnTheFirstSheetWithRoomAcross()
    {
        // The two 30" strips can't share a sheet; the 10" part is too long for either strip, so it rips a new one on sheet 1.
        Assert.Equal("plywood-3-4: 30[S-00=30x90] + 10[S-02=10x90] / plywood-3-4: 30[S-01=30x90]",
            Describe(Layout(Parts(Plywood, (30, 90), (30, 90), (10, 90)))));
    }

    [Fact]
    public void ST02_Req2_APartTooBigForASheetIsAPlanBugNotAnAnswer()
    {
        Assert.Throws<InvalidOperationException>(() => Layout(Parts(Plywood, (49, 50))));
    }
}

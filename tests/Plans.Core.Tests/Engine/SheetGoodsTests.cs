using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.ToteWall;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Plan-Engine/CR-23: sheets as stock, and the sheet-fit check.</summary>
public class SheetGoodsTests
{
    /// <summary>3/4 plywood as seeded: real thickness 23/32, one 48 × 96 in sheet.</summary>
    public static readonly StockSpec Plywood = new()
    {
        Id = TestSheetPlan.Stock, DisplayName = "3/4 plywood", ActualThickness = 0.71875m, ActualWidth = 48m,
        Treated = false, Kind = StockKind.Sheet, LengthsAvailable = [96m], Offers = InMemoryReferenceDataProvider.PricedAt(96m),
    };

    private static ConfigureResult Configure(TestSheetPlan plan, string length, string width, StockSpec? sheet = null) =>
        new PlanEngine(new PlanCatalog([plan]), new InMemoryReferenceDataProvider([], [sheet ?? Plywood]))
            .Configure(TestSheetPlan.Id, null, new RawInputs { Values = new Dictionary<string, string> { ["length"] = length, ["width"] = width } });

    private static IReadOnlyList<ResultProblem> Problems(ConfigureResult configured) =>
        PlanResultChecker.Check(configured.Result!, configured.Reference);

    // Generated without the engine, which refuses to lay out a part that fits no sheet (ST-02) before a check could name it.
    private static IReadOnlyList<ResultProblem> GeneratedProblems(string length, string width, StockSpec sheet)
    {
        var plan = new TestSheetPlan();
        var reference = new ReferenceValues([], [KeyValuePair.Create(sheet.Id, sheet)]);
        var raw = new RawInputs { Values = new Dictionary<string, string> { ["length"] = length, ["width"] = width } };
        var (inputs, _) = InputNormalizer.Normalize(plan.Schema, raw, CatalogOptions.Empty);
        return PlanResultChecker.Check(plan.Generate(inputs, reference), reference);
    }

    [Fact]
    public void CR23_AC2_APartCutFromPlywoodConfiguresWithThatStock()
    {
        var configured = Configure(new TestSheetPlan(), "30", "24");

        Assert.Equal(ConfigureOutcome.Ok, configured.Outcome);
        var part = Assert.Single(configured.Result!.Parts);
        Assert.Equal("plywood-3-4", part.Stock);
        Assert.Equal(0.71875m, part.Thickness);
        Assert.Empty(Problems(configured));
        Assert.Equal(StockKind.Sheet, configured.Reference!.GetStock("plywood-3-4").Kind);
    }

    [Theory]
    [InlineData("48", "96")]   // exactly one sheet
    [InlineData("96", "48")]   // the other way round
    public void CR23_Req5_APartThatFillsASheetFitsEitherWayRound(string length, string width) =>
        Assert.Empty(Problems(Configure(new TestSheetPlan(), length, width)));

    [Theory]
    [InlineData("30", "20", true)]    // 30 runs along the 48 side
    [InlineData("49", "20", false)]   // longer than either side
    [InlineData("30", "25", false)]   // wider than the 24 side
    public void CR23_Req5_ASheetWiderThanItIsLongStillFitsEitherWayRound(string length, string width, bool fits)
    {
        var halfSheet = Plywood with { LengthsAvailable = [24m] };   // 48 wide by 24 long

        Assert.Equal(fits, GeneratedProblems(length, width, halfSheet).Count == 0);
    }

    [Theory]
    [InlineData("50", "50")]   // the story's case
    [InlineData("49", "49")]   // wider than the sheet either way round
    [InlineData("100", "10")]  // longer than the sheet
    public void CR23_AC3_APartTooBigForItsSheetFailsTheCheckNamingThePart(string length, string width)
    {
        var problem = Assert.Single(GeneratedProblems(length, width, Plywood));

        Assert.Equal(CheckRule.SheetFit, problem.Rule);
        Assert.Contains("'panel'", problem.Message);
    }

    [Fact]
    public void CR23_AC4_APartWithTheWrongThicknessFailsTheCheckNamingThePart()
    {
        var problem = Assert.Single(Problems(Configure(new TestSheetPlan { Thickness = 0.75m }, "30", "24")));

        Assert.Equal(CheckRule.SheetFit, problem.Rule);
        Assert.Contains("'panel'", problem.Message);
    }

    [Fact]
    public void CR23_AC5_TheToteWallsStockIsAllBoardsAndItsOutputStillPassesTheChecks()
    {
        var inputs = ToteWallTestKit.Case("TW-GC-01").GetProperty("inputs").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.GetString()!);

        var configured = ToteWallTestKit.Configure(inputs);

        Assert.Equal(ConfigureOutcome.Ok, configured.Outcome);
        Assert.All(configured.Reference!.Stock.Values, stock => Assert.Equal(StockKind.Board, stock.Kind));
        Assert.Empty(PlanResultChecker.Check(configured.Result!, configured.Reference));
    }
}

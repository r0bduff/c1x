using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.Results;

namespace Plans.Core.Tests.Layout;

public class CrosscutSheetLayoutTests
{
    [Fact]
    public void CR03_AC1_PowerWallCutsAcrossInPlanOrder() => AssertGoldenLayout("PW-GC-01");

    [Fact]
    public void CR03_AC2_AnOversizePieceMakesTheWholeStockRipFirst() => AssertGoldenLayout("PW-GC-06");

    private static void AssertGoldenLayout(string caseId)
    {
        using var cases = JsonDocument.Parse(File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory, "GoldenCases", "EP-Power-Wall.json")));
        var expected = cases.RootElement.GetProperty("cases").EnumerateArray()
            .Single(c => c.GetProperty("id").GetString() == caseId).GetProperty("expected");
        var expectedSheets = expected.GetProperty("sheets");
        var stockId = expectedSheets.GetProperty("stock").GetString()!;
        var cutRows = expected.GetProperty("cutList").EnumerateArray()
            .Where(row => row.GetProperty("stock").GetString() == stockId)
            .ToDictionary(row => row.GetProperty("letter").GetString()!);
        var letters = cutRows.ToDictionary(row => row.Value.GetProperty("partNumber").GetString()!, row => row.Key);

        // The draft has two bevel cleats that come from one 6 1/2-inch blank (PW-D45).
        var parts = new List<Part>();
        foreach (var letter in new[] { "C", "A", "B", "F", "D", "E", "G", "H" })
        {
            var row = cutRows[letter];
            var length = row.GetProperty("length").GetDecimal();
            var width = row.GetProperty("width").GetDecimal();
            var number = row.GetProperty("partNumber").GetString()!;
            var blank = letter == "G" ? new SheetBlank("cleats", 6.5m, length) : null;
            for (var i = 0; i < row.GetProperty("qty").GetInt32(); i++)
                parts.Add(SampleResults.Lumber($"{number}-{i}", number, length, SampleResults.AlongX_FlatOnFloor,
                    new Vec3(0, 0, 0), 1) with
                {
                    Stock = stockId, Width = width, Thickness = row.GetProperty("thickness").GetDecimal(), SheetBlank = blank,
                });
        }

        var plan = new CrosscutPlan(parts, letters);
        var engine = new PlanEngine(new PlanCatalog([plan]), new InMemoryReferenceDataProvider([], [SheetGoodsTests.Plywood]));
        var result = engine.Configure(plan.Identity.Id, null, new RawInputs());
        var layout = Assert.Single(result.Layout!.Sheets);
        var actual = JsonSerializer.SerializeToElement(layout.Sheets.Select(sheet => sheet.Strips),
            new JsonSerializerOptions(JsonSerializerDefaults.Web) { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull });

        Assert.Equal(expectedSheets.GetProperty("cutFirst").GetString(), layout.CutFirst.ToString().ToLowerInvariant());
        Assert.Equal(expectedSheets.GetProperty("count").GetInt32(), layout.Sheets.Count);
        Assert.True(JsonElement.DeepEquals(expectedSheets.GetProperty("layout"), actual), actual.GetRawText());
        Assert.Equal(new BuyLine(stockId, BuyKind.Sheet, 96, layout.Sheets.Count) { Width = 48 },
            Assert.Single(result.Layout.BuyList));
    }

    private sealed class CrosscutPlan(IReadOnlyList<Part> parts, IReadOnlyDictionary<string, string> letters) : IPlanGenerator
    {
        public PlanIdentity Identity { get; } = new TestSheetPlan().Identity;
        public InputSchema Schema { get; } = new([]);
        public IReadOnlyList<string> StockIds { get; } = [TestSheetPlan.Stock];
        public IReadOnlyDictionary<string, string> PartLetters => letters;
        public bool CrosscutSheetsFirst => true;
        public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];
        public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => new() { Parts = parts };
    }
}


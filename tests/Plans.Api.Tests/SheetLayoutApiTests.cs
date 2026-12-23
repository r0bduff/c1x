using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Cut-Optimizer/ST-02 through the real API: the sheet layout and the sheet lines of the buy list.</summary>
public class SheetLayoutApiTests
{
    [Fact]
    public async Task ST02_AC8_TheResponseCarriesTheSheetLayoutItsBuyLineAndAPricedShoppingLine()
    {
        using var app = new ApiFactory { Plans = [new TestSheetPlan()], ReferenceData = new InMemoryReferenceDataProvider([], [SheetGoodsTests.Plywood]) };

        var response = await app.CreateClient().PostJson("/api/v1/plans/test-sheet/configure",
            JsonSerializer.Serialize(new { inputs = new { length = "30", width = "24" } }));

        var line = Assert.Single(response.Items("buyList"));
        Assert.Equal(("plywood-3-4", "sheet", 48m, 96m, 1), (line.Str("stock"), line.Str("kind"),
            line.GetProperty("width").GetDecimal(), line.GetProperty("length").GetDecimal(), line.GetProperty("count").GetInt32()));
        var stock = Assert.Single(response.Items("sheetLayout"));
        Assert.Equal(1, stock.GetProperty("sheetCount").GetInt32());
        Assert.Equal("along", stock.Str("cutFirst"));
        var part = Assert.Single(Assert.Single(Assert.Single(stock.Items("sheets")).Items("strips")).Items("parts"));
        Assert.Equal(("P-01", 24m, 30m, false), (part.Str("partNumber"),
            part.GetProperty("width").GetDecimal(), part.GetProperty("length").GetDecimal(), part.GetProperty("turned").GetBoolean()));
        var shopping = response.GetProperty("shopping").Items("groups").First().Items("lines").First();
        Assert.Equal("plywood-3-4@96", shopping.Str("id"));
    }

    [Fact]
    public async Task ST02_AC5_TheToteWallResponseHasNoSheetLayoutAndNoSheetFields()
    {
        using var app = new ApiFactory { Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData() };

        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure",
            JsonSerializer.Serialize(new { inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")) }));

        Assert.False(response.TryGetProperty("sheetLayout", out _));
        Assert.All(response.Items("buyList"), l => Assert.False(l.TryGetProperty("width", out _)));
    }

    [Fact]
    public async Task CR03_AC4_ThePublishedAndCommittedOpenApiDescribeBothCutDirections()
    {
        using var app = new ApiFactory { Environment = "Development" };
        CheckDirections(await app.CreateClient().GetJson("/openapi/v1.json"));

        var path = Path.Combine(ToteWallFixtureTests.RepositoryRoot(), "web", "src", "app", "api", "openapi.json");
        using var committed = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        CheckDirections(committed.RootElement);

        static void CheckDirections(JsonElement document)
        {
            var schemas = document.GetProperty("components").GetProperty("schemas");
            var stock = schemas.GetProperty("StockSheetsDto");
            Assert.DoesNotContain("cutFirst", stock.Items("required").Select(v => v.GetString()));
            Assert.Equal("#/components/schemas/SheetCutDirection",
                stock.GetProperty("properties").GetProperty("cutFirst").Str("$ref"));
            Assert.Equal(["along", "across"], schemas.GetProperty("SheetCutDirection").Items("enum").Select(v => v.GetString()));
        }
    }

    [Fact]
    public async Task ST02_AC7_TheOpenApiDocumentDescribesSheetLayoutAndSheetBuyLines()
    {
        using var app = new ApiFactory { Environment = "Development" };
        var document = await app.CreateClient().GetJson("/openapi/v1.json");
        var schemas = document.GetProperty("components").GetProperty("schemas");

        Assert.True(schemas.GetProperty("ConfigureResponseDto").GetProperty("properties").TryGetProperty("sheetLayout", out _));
        Assert.True(schemas.GetProperty("BuyLineDto").GetProperty("properties").TryGetProperty("width", out _));
        Assert.Contains("sheet", schemas.GetProperty("BuyKindDto").Items("enum").Select(v => v.GetString()));
        Assert.True(schemas.TryGetProperty("StockSheetsDto", out _));
    }
}

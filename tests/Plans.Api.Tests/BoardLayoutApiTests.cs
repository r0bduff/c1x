using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Cut-Optimizer/ST-01 through the real API: the configure response carries the layout and the buy list.</summary>
public class BoardLayoutApiTests
{
    private static async Task<JsonElement> Configure(string goldenId)
    {
        using var app = new ApiFactory { Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData() };
        return await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure",
            JsonSerializer.Serialize(new { inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case(goldenId)) }));
    }

    [Fact]
    public async Task ST01_Req5_TheResponseCarriesTheBuyListAndTheBoardLayout()
    {
        var response = await Configure("TW-GC-01");

        Assert.Equal(
            [("2x4", "board", 96m, 21), ("2x4-treated", "board", 96m, 2)],
            response.Items("buyList").Select(l => (l.Str("stock"), l.Str("kind"), l.GetProperty("length").GetDecimal(), l.GetProperty("count").GetInt32())));
        var stock = response.Items("boardLayout").First();
        Assert.Equal(21, stock.GetProperty("boardCount").GetInt32());
        Assert.Equal(21, stock.Items("boards").Count());
        var piece = stock.Items("boards").SelectMany(b => b.Items("pieces")).First(p => p.Str("partNumber") == "R-01");
        Assert.Equal((30m, 2), (piece.GetProperty("length").GetDecimal(), piece.GetProperty("parts").GetInt32()));
    }

    [Fact]
    public async Task ST01_AC8_TheOpenApiDocumentDescribesBoardLayoutAndBuyList()
    {
        using var app = new ApiFactory { Environment = "Development" };
        var document = await app.CreateClient().GetJson("/openapi/v1.json");
        var response = document.GetProperty("components").GetProperty("schemas").GetProperty("ConfigureResponseDto");

        Assert.Contains("boardLayout", response.GetProperty("properties").EnumerateObject().Select(p => p.Name));
        Assert.Contains("buyList", response.GetProperty("properties").EnumerateObject().Select(p => p.Name));
        Assert.Contains("buyList", response.Items("required").Select(r => r.GetString()));
        Assert.Contains("BuyLineDto", document.GetProperty("components").GetProperty("schemas").EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task ST01_AC7_AnInvalidCallHasNoLayout()
    {
        var response = await Configure("TW-GC-08");

        Assert.Equal("invalid", response.Str("outcome"));
        Assert.Empty(response.Items("boardLayout"));
        Assert.Empty(response.Items("buyList"));
    }
}

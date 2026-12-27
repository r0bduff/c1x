using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

public class PlanPricingApiTests
{
    private const string ListUrl = "/api/v1/plans";
    private const string DetailUrl = ListUrl + "/" + TestWallHungPlan.Id;

    private static ApiFactory PaidPlan(int price, PlanBuild build)
    {
        var plan = new TestWallHungPlan();
        return new()
        {
            ShowUnreleased = true,
            Plans = [new TestWallHungPlan { ShowsADrill = true, Identity = plan.Identity with
            {
                Access = PlanAccess.Paid,
                PriceCents = price,
                Build = build,
                Includes = [new(PlanIncludeCount.Steps, "steps"), new(PlanIncludeCount.Parts, "parts"), new("PDF", "printable plan")],
            } }],
        };
    }

    [Fact]
    public Task CR33_AC1_FirstBuildSellsForHalf() =>
        AssertPrices(1500, PlanBuild.FirstBuild, 750, "firstBuild");

    [Fact]
    public Task CR33_AC2_HalfACentRoundsUp() =>
        AssertPrices(999, PlanBuild.FirstBuild, 500, "firstBuild");

    [Fact]
    public Task CR33_AC3_BuiltAndTestedSellsForFullPrice() =>
        AssertPrices(1500, PlanBuild.BuiltAndTested, 1500, "builtAndTested");

    private static async Task AssertPrices(int full, PlanBuild build, int now, string wireBuild)
    {
        using var app = PaidPlan(full, build);
        using var client = app.CreateClient();
        var listed = Assert.Single((await client.GetJson(ListUrl)).EnumerateArray());
        var detail = await client.GetJson(DetailUrl);

        foreach (var response in new[] { listed, detail })
        {
            Assert.Equal(full, response.GetProperty("priceCents").GetInt32());
            Assert.Equal(now, response.GetProperty("priceNowCents").GetInt32());
            Assert.Equal(wireBuild, response.Str("build"));
            Assert.False(response.TryGetProperty("price", out _));
        }
    }

    [Fact]
    public void CR04_AC3_ThePowerToolWallKeepsItsFirstBuildPrice()
    {
        using var app = new ApiFactory { Plans = [], KeepRegisteredPlans = true };
        var wall = Assert.Single(app.Services.GetServices<IPlanGenerator>(), p => p.Identity is { Id: "drill-battery-wall", Version: 2 }).Identity;

        Assert.Equal(PlanBuild.FirstBuild, wall.Build);
        Assert.Equal(1000, wall.PriceCents);
        Assert.Equal(500, wall.PriceNowCents);
    }

    [Fact]
    public async Task CR33_AC5_ToteWallIsBuiltAndTestedAndOmitsBothPrices()
    {
        using var app = new ApiFactory
        {
            Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
        };
        using var client = app.CreateClient();
        var listed = Assert.Single((await client.GetJson(ListUrl)).EnumerateArray(), p => p.Str("id") == "tote-wall");
        var detail = await client.GetJson(ListUrl + "/tote-wall");

        foreach (var response in new[] { listed, detail })
        {
            Assert.Equal("tote-wall", response.Str("id"));
            Assert.Equal("builtAndTested", response.Str("build"));
            Assert.False(response.TryGetProperty("priceCents", out _));
            Assert.False(response.TryGetProperty("priceNowCents", out _));
        }
        Assert.Empty(detail.Items("includes"));
        Assert.False(detail.TryGetProperty("caution", out _));
    }

    [Theory]
    [InlineData(PlanBuild.FirstBuild)]
    [InlineData(PlanBuild.BuiltAndTested)]
    public async Task CR33_AC7_CR12_AC2_AC3_AC4_OnlyFirstBuildGetsThePriceNote(PlanBuild build)
    {
        using var app = PaidPlan(1500, build);
        using var client = app.CreateClient();
        var detail = await client.GetJson(DetailUrl);
        var notes = detail.Items("priceNotes");

        Assert.Equal(1500, detail.GetProperty("priceCents").GetInt32());
        Assert.Equal(build == PlanBuild.FirstBuild ? 750 : 1500, detail.GetProperty("priceNowCents").GetInt32());
        if (build == PlanBuild.FirstBuild)
            Assert.Equal("New project discount: half off until we've built it ourselves or 5 customers have.", Assert.Single(notes).GetString());
        else
            Assert.Empty(notes);
    }

    [Fact]
    public async Task CR33_AC8_IncludedFiguresUseTheDefaultBuild()
    {
        using var app = PaidPlan(1500, PlanBuild.FirstBuild);
        using var client = app.CreateClient();
        var detail = await client.GetJson(DetailUrl);
        var configured = await client.PostJson(DetailUrl + "/configure", "{}");
        Assert.Equal("ok", configured.Str("outcome"));

        var items = detail.Items("includes").ToDictionary(item => item.Str("text"), item => item.Str("figure"));
        Assert.Equal(configured.Items("steps").Length.ToString(CultureInfo.InvariantCulture), items["steps"]);
        Assert.Equal(4, configured.Items("parts").Length); // the backer and the drill's three boxes
        Assert.Equal("1", items["parts"]); // only the backer is cut
        Assert.Equal("PDF", items["printable plan"]);

        var caution = detail.GetProperty("caution");
        Assert.Equal("Check first", caution.Str("title"));
        Assert.Equal("Check that the build spans at least two studs.", Assert.Single(caution.Items("items")).GetString());
    }
}

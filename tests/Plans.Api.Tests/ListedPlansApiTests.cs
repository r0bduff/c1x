using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Plan-Engine/CR-17 and CR-24: what the real registrations list, with the card facts.</summary>
public class ListedPlansApiTests
{
    private static ApiFactory App() => new()
    {
        Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
    };

    [Fact]
    public async Task CR24_AC1_TheListHoldsOnlyBuiltPlansWithTheToteWallsCardFacts()
    {
        using var app = App();
        var client = app.CreateClient();

        var first = await client.GetJson("/api/v1/plans");
        var second = await client.GetJson("/api/v1/plans");

        var plans = first.EnumerateArray().ToList();
        Assert.Equal(["tote-wall", "drill-battery-wall", "file-cabinet-workbench", "cold-frame"], plans.Select(p => p.Str("id")));
        var plan = plans[0];
        Assert.Equal("Tote storage wall", plan.Str("name"));
        Assert.Equal("live", plan.Str("status"));
        Assert.Equal("Wall shelving for 27-gallon storage totes that pull out on rails, built for your wall and ceiling.", plan.Str("summary"));
        AssertToteWallFacts(plan);
        Assert.Equal(first.ToString(), second.ToString());
    }

    [Fact]
    public async Task CR24_AC5_TheToteWallDetailCarriesTheSameFacts()
    {
        using var app = App();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/tote-wall");

        Assert.StartsWith("Wall shelving for 27-gallon storage totes", plan.Str("summary"), StringComparison.Ordinal);
        AssertToteWallFacts(plan);
    }

    private static void AssertToteWallFacts(System.Text.Json.JsonElement plan)
    {
        Assert.Equal("garage-and-home", plan.Str("area"));
        Assert.Equal("beginner", plan.Str("skill"));
        Assert.Equal("Beginner", plan.Str("skillText"));
        Assert.Equal("One weekend", plan.Str("time"));
    }
}

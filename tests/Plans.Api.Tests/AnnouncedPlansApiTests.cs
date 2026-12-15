using System.Net;
using System.Net.Http.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Plan-Engine/CR-17 and CR-24: the real registrations list only the tote wall; announced plans answer 404.</summary>
public class AnnouncedPlansApiTests
{
    private static ApiFactory App() => new()
    {
        Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
    };

    [Fact]
    public async Task CR24_AC1_TheListHoldsOnlyTheToteWallWithItsCardFacts()
    {
        using var app = App();
        var client = app.CreateClient();

        var first = await client.GetJson("/api/v1/plans");
        var second = await client.GetJson("/api/v1/plans");

        var plans = first.EnumerateArray().ToList();
        var plan = Assert.Single(plans);
        Assert.Equal("tote-wall", plan.Str("id"));
        Assert.Equal("Tote storage wall", plan.Str("name"));
        Assert.Equal("live", plan.Str("status"));
        Assert.Equal("Wall shelving for 27-gallon storage totes that pull out on rails, built for your wall and ceiling.", plan.Str("summary"));
        AssertToteWallFacts(plan);
        Assert.Equal(first.ToString(), second.ToString());
    }

    [Theory]
    [InlineData("drill-battery-wall")]
    [InlineData("file-cabinet-workbench")]
    public async Task CR24_AC2_AnAnnouncedPlanIsNotListedAndAnswersLikeAnUnknownOne(string id)
    {
        using var app = App();
        var client = app.CreateClient();

        var list = await client.GetJson("/api/v1/plans");
        var detail = await client.GetAsync($"/api/v1/plans/{id}");
        var configure = await client.PostAsJsonAsync($"/api/v1/plans/{id}/configure", new { });
        var unknown = await client.GetAsync("/api/v1/plans/no-such-plan");

        Assert.DoesNotContain(id, list.EnumerateArray().Select(p => p.Str("id")));
        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, configure.StatusCode);
        Assert.Equal(unknown.Content.Headers.ContentType, detail.Content.Headers.ContentType);
        Assert.Contains("Plan not found", await detail.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Contains("Plan not found", await configure.Content.ReadAsStringAsync(), StringComparison.Ordinal);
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
        Assert.Equal(System.Text.Json.JsonValueKind.Null, plan.GetProperty("price").ValueKind);
        Assert.Equal("beginner", plan.Str("skill"));
        Assert.Equal("Beginner", plan.Str("skillText"));
        Assert.Equal("One weekend", plan.Str("time"));
    }
}

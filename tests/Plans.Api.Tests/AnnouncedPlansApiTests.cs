using System.Net;
using System.Net.Http.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Plan-Engine/CR-17: the real registrations list the tote wall and two announced plans.</summary>
public class AnnouncedPlansApiTests
{
    private static ApiFactory App() => new()
    {
        Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
    };

    [Fact]
    public async Task CR17_AC1_AC2_TheListHasThreePlansInOrderEachWithASummary()
    {
        using var app = App();
        var client = app.CreateClient();

        var first = await client.GetJson("/api/v1/plans");
        var second = await client.GetJson("/api/v1/plans");

        var plans = first.EnumerateArray().ToList();
        Assert.Equal(["tote-wall", "drill-battery-wall", "file-cabinet-workbench"], plans.Select(p => p.Str("id")));
        Assert.Equal(["live", "coming", "coming"], plans.Select(p => p.Str("status")));
        Assert.Equal("Wall shelving for 27-gallon storage totes that slide out like drawers, sized to your wall and ceiling.", plans[0].Str("summary"));
        Assert.Equal(["Power tool & battery rack", "File cabinet workbench"], plans.Skip(1).Select(p => p.Str("name")));
        Assert.All(plans.Skip(1), p => Assert.Equal("Plan being drawn up now.", p.Str("summary")));
        Assert.Equal(first.ToString(), second.ToString());
    }

    [Theory]
    [InlineData("drill-battery-wall")]
    [InlineData("file-cabinet-workbench")]
    public async Task CR17_AC3_AnAnnouncedPlanAnswersLikeAnUnknownOne(string id)
    {
        using var app = App();
        var client = app.CreateClient();

        var detail = await client.GetAsync($"/api/v1/plans/{id}");
        var configure = await client.PostAsJsonAsync($"/api/v1/plans/{id}/configure", new { });
        var unknown = await client.GetAsync("/api/v1/plans/no-such-plan");

        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, configure.StatusCode);
        Assert.Equal(unknown.Content.Headers.ContentType, detail.Content.Headers.ContentType);
        Assert.Contains("Plan not found", await detail.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Contains("Plan not found", await configure.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CR17_AC6_TheToteWallDetailCarriesItsSummary()
    {
        using var app = App();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/tote-wall");

        Assert.StartsWith("Wall shelving for 27-gallon storage totes", plan.Str("summary"), StringComparison.Ordinal);
    }
}

using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.ColdFrame;

namespace Plans.Api.Tests;

/// <summary>EP-Cold-Frame/ST-01 through the real API, registered by <c>AddPlans()</c>.</summary>
public class ColdFrameApiTests
{
    [Fact]
    public async Task ST01_AC1_TheLiveListHoldsTheColdFrameAsAReleasedPaidPlan()
    {
        using var app = new ApiFactory { Plans = [], KeepRegisteredPlans = true, ReferenceData = ColdFrameTestKit.ReferenceData() };
        using var client = app.CreateClient();
        var plans = await client.GetJson("/api/v1/plans");

        var plan = Assert.Single(plans.EnumerateArray(), p => p.Str("id") == "cold-frame");
        Assert.Equal(1, plan.GetProperty("version").GetInt32());
        Assert.Equal("Cold frame raised bed", plan.Str("name"));
        Assert.Equal("live", plan.Str("status"));
        Assert.Equal("paid", plan.Str("access"));
        Assert.Equal(1000, plan.GetProperty("priceCents").GetInt32());
        Assert.Equal("garden-and-yard", plan.Str("area"));
        Assert.Equal("beginner-plus", plan.Str("skill"));
        Assert.True(plan.GetProperty("released").GetBoolean());
    }
}

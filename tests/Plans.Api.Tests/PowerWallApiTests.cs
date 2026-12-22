using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Power-Wall/ST-01 through the real API, registered by <c>AddPlans()</c>.</summary>
public class PowerWallApiTests
{
    [Fact]
    public async Task ST01_AC1_ThePlansListHoldsThePowerWallAsAPaidTenDollarPlan()
    {
        using var app = new ApiFactory { Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData() };
        var plans = await app.CreateClient().GetJson("/api/v1/plans");
        var plan = Assert.Single(plans.EnumerateArray(), p => p.Str("id") == "drill-battery-wall");

        Assert.Equal(1, plan.GetProperty("version").GetInt32());
        Assert.Equal("Power tool and battery wall", plan.Str("name"));
        Assert.Equal("live", plan.Str("status"));
        Assert.Equal("paid", plan.Str("access"));
        Assert.Equal(1000, plan.GetProperty("priceCents").GetInt32());
        Assert.Equal(500, plan.GetProperty("priceNowCents").GetInt32());
        Assert.Equal("Storage", plan.Str("category"));
        Assert.Equal("garage-and-home", plan.Str("area"));
        Assert.Equal("beginner-plus", plan.Str("skill"));
        Assert.Equal("One day", plan.Str("time"));
        Assert.Equal("Tools hang through slots in the bottom, with chargers and spare packs on a shelf that tilts toward you.", plan.Str("summary"));
    }

    [Fact]
    public async Task ST01_AC1_AnUnpaidVisitorIsServedTheLockedModel()
    {
        using var app = new ApiFactory
        {
            Plans = [], KeepRegisteredPlans = true, ReferenceData = Core.Tests.PowerWall.PowerWallTests.ReferenceData(),
        };

        var configured = await app.CreateClient().PostJson("/api/v1/plans/drill-battery-wall/configure", "{}");

        Assert.Equal("ok", configured.Str("outcome"));
        Assert.True(configured.GetProperty("locked").GetBoolean());
        Assert.NotEmpty(configured.Items("parts"));
    }
}

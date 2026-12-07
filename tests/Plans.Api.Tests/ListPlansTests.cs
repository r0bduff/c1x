using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;

namespace Plans.Api.Tests;

/// <summary>ST-08 Req 1: <c>GET /api/v1/plans</c>.</summary>
public class ListPlansTests
{
    [Fact]
    public async Task ST08_AC1_ListsTheTestShelfWithLowercaseEnumStrings()
    {
        using var app = new ApiFactory();
        var plans = await app.CreateClient().GetJson("/api/v1/plans");

        var plan = Assert.Single(plans.EnumerateArray());
        Assert.Equal("test-shelf", plan.Str("id"));
        Assert.Equal(1, plan.GetProperty("version").GetInt32());
        Assert.Equal("Test shelf", plan.Str("name"));
        Assert.Equal("live", plan.Str("status"));
        Assert.Equal("free", plan.Str("access"));
        Assert.Equal("Test", plan.Str("category"));
    }

    [Fact]
    public async Task ST08_Req1_ListsOnlyTheLatestVersionOfEachPlan()
    {
        using var app = new ApiFactory { Plans = [new TestShelfPlan(1), new TestShelfPlan(2)] };
        var plans = await app.CreateClient().GetJson("/api/v1/plans");

        var plan = Assert.Single(plans.EnumerateArray());
        Assert.Equal(2, plan.GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task ST08_Req1_EmptyListWhenNoPlansAreRegistered()
    {
        using var app = new ApiFactory { Plans = [] };
        var plans = await app.CreateClient().GetJson("/api/v1/plans");

        Assert.Equal(JsonValueKind.Array, plans.ValueKind);
        Assert.Empty(plans.EnumerateArray());
    }
}

using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.FileCabinetWorkbench;

namespace Plans.Api.Tests;

/// <summary>EP-File-Cabinet-Workbench/ST-01 through the real API, registered by <c>AddPlans()</c>.</summary>
public class FileCabinetWorkbenchApiTests
{
    private static ApiFactory App() => new()
    {
        Plans = [], KeepRegisteredPlans = true, ReferenceData = FileCabinetWorkbenchTestKit.ReferenceData(),
    };

    [Fact]
    public async Task ST01_AC1_TheLiveListHoldsTheWorkbenchAsAReleasedPaidPlan()
    {
        using var app = App();
        var plans = await app.CreateClient().GetJson("/api/v1/plans");

        var plan = Assert.Single(plans.EnumerateArray(), p => p.Str("id") == "file-cabinet-workbench");
        Assert.Equal(1, plan.GetProperty("version").GetInt32());
        Assert.Equal("File cabinet workbench", plan.Str("name"));
        Assert.Equal("live", plan.Str("status"));
        Assert.Equal("paid", plan.Str("access"));
        Assert.Equal(1500, plan.GetProperty("priceCents").GetInt32());
        Assert.Equal("workshop", plan.Str("area"));
        Assert.True(plan.GetProperty("released").GetBoolean());
    }

    [Fact]
    public async Task ST01_AC19_TheDetailCarriesTheCommonSizesAndShowcaseInOrder()
    {
        using var app = App();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/file-cabinet-workbench");

        Assert.Equal(
            ["2 cabinets", "3 cabinets", "6 cabinets", "6 cabinets and a saw"],
            plan.Items("commonSizes").Select(s => s.Str("name")));
        Assert.Equal(["3 cabinets", "6 cabinets", "Miter saw station"], plan.Items("showcase").Select(s => s.Str("name")));
        Assert.Equal(8, plan.Items("inputs").Length);
    }

    [Fact]
    public async Task ST01_VerifiedWhen1_AnUnpaidDeviceGetsTheLockedPreview()
    {
        using var app = App();
        var configured = await app.CreateClient().PostJson("/api/v1/plans/file-cabinet-workbench/configure", "{}");

        Assert.Equal("ok", configured.Str("outcome"));
        Assert.True(configured.GetProperty("locked").GetBoolean());
    }
}

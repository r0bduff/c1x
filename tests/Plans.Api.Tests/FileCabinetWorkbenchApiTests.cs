using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.FileCabinetWorkbench;

namespace Plans.Api.Tests;

/// <summary>EP-File-Cabinet-Workbench/ST-01 and ST-02 through the real API, registered by <c>AddPlans()</c>.</summary>
public class FileCabinetWorkbenchApiTests
{
    private static ApiFactory App() => new()
    {
        Plans = [], KeepRegisteredPlans = true, ReferenceData = FileCabinetWorkbenchTestKit.ReferenceData(),
    };

    // EP-Model-Viewer/CR-20: the browser and framing tests' recording of the default workbench (MV-D8).
    // Re-record as ToteWallFixtureTests says, with --filter FileCabinetWorkbenchApiTests.
    [Fact]
    public async Task CR20_TheDefaultWorkbenchFixturesAreWhatTheEndpointReturns()
    {
        using var app = App();
        using var client = app.CreateClient();

        await ToteWallFixtureTests.CheckOrRecord("file-cabinet-workbench-plan.json",
            await client.GetJson("/api/v1/plans/file-cabinet-workbench"));
        await ToteWallFixtureTests.CheckOrRecord("file-cabinet-workbench-default.json",
            await client.PostJson("/api/v1/plans/file-cabinet-workbench/configure", "{}"));
    }

    [Fact]
    public async Task ST01_AC1_TheLiveListHoldsTheWorkbenchAsAReleasedPaidPlan()
    {
        using var app = App();
        var plans = await app.CreateClient().GetJson("/api/v1/plans");

        var plan = Assert.Single(plans.EnumerateArray(), p => p.Str("id") == "file-cabinet-workbench");
        Assert.Equal(2, plan.GetProperty("version").GetInt32());
        Assert.Equal("File cabinet workbench", plan.Str("name"));
        Assert.Equal("live", plan.Str("status"));
        Assert.Equal("paid", plan.Str("access"));
        Assert.Equal(1500, plan.GetProperty("priceCents").GetInt32());
        Assert.Equal("workshop", plan.Str("area"));
        Assert.True(plan.GetProperty("released").GetBoolean());
    }

    [Fact]
    public async Task CR04_AC1_TheListAndDetailShowTheBuiltAndTestedWorkbenchAtFullPrice()
    {
        using var app = App();
        using var client = app.CreateClient();
        var plans = await client.GetJson("/api/v1/plans");
        var listed = Assert.Single(plans.EnumerateArray(), p => p.Str("id") == "file-cabinet-workbench");
        var detail = await client.GetJson("/api/v1/plans/file-cabinet-workbench");

        foreach (var plan in new[] { listed, detail })
        {
            Assert.Equal("builtAndTested", plan.Str("build"));
            Assert.Equal(1500, plan.GetProperty("priceCents").GetInt32());
            Assert.Equal(1500, plan.GetProperty("priceNowCents").GetInt32());
        }
        Assert.Empty(detail.Items("priceNotes"));
    }

    [Fact]
    public async Task ST01_AC19_TheDetailCarriesTheCommonSizesAndShowcaseInOrder()
    {
        using var app = App();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/file-cabinet-workbench");

        Assert.Equal(
            ["2 cabinets", "3 cabinets", "6 cabinets", "6 cabinets"],
            plan.Items("commonSizes").Select(s => s.Str("name")));
        Assert.Equal(["3 cabinets", "6 cabinets", "Miter saw station"], plan.Items("showcase").Select(s => s.Str("name")));
        Assert.Equal(8, plan.Items("inputs").Length);
    }

    /// <summary>EP-Plan-Engine/CR-33 Req 9: a paid plan says what it holds and what to check before buying.</summary>
    [Fact]
    public async Task CR33_Req9_TheDetailFillsTheBuyPanel()
    {
        using var app = App();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/file-cabinet-workbench");
        var built = FileCabinetWorkbenchTestKit.ConfigureV2(new Dictionary<string, string>()).Result!;

        Assert.Equal(
            [$"{built.Parts.Count(p => p.Role == Plans.Core.Results.PartRole.Cut)}", $"{built.Steps.Count}"],
            plan.Items("includes").Select(i => i.Str("figure")));
        Assert.Equal("Check first", plan.GetProperty("caution").Str("title"));
        Assert.Equal(3, plan.GetProperty("caution").Items("items").Length);
    }

    [Fact]
    public async Task ST01_VerifiedWhen1_AnUnpaidDeviceGetsTheLockedPreview()
    {
        using var app = App();
        var configured = await app.CreateClient().PostJson("/api/v1/plans/file-cabinet-workbench/configure", "{}");

        Assert.Equal("ok", configured.Str("outcome"));
        Assert.True(configured.GetProperty("locked").GetBoolean());
    }

    [Fact]
    public async Task ST02_AC12_TheDetailAndConfigureCarryThePlansContent()
    {
        using var app = App();
        var client = app.CreateClient();
        var plan = await client.GetJson("/api/v1/plans/file-cabinet-workbench");

        Assert.Equal("workbench", plan.Str("shortName"));
        Assert.Equal(
            [
                "Circular saw and a straight guide|required", "Miter saw|helpful", "Drill and driver|required",
                "Pocket hole jig|required", "Countersink bit|required", "Router and a flush-trim bit|required",
                "J-roller|required", "Paint roller or brush|required", "Level and square|required",
                "Hammer and a nail set|required", "Wrench or socket set|required", "Clamps|helpful",
            ],
            plan.Items("tools").Select(t => $"{t.Str("name")}|{t.Str("needed")}"));
        Assert.Equal(["Ease the trim", "Seal the plywood", "Seal the bottom"], plan.Items("finishing").Select(f => f.Str("title")));
        Assert.Equal(8, plan.Items("questions").Length);

        var configured = await client.PostJson("/api/v1/plans/file-cabinet-workbench/configure", "{}");
        Assert.Equal(["people", "time", "skill"], configured.Items("glance").Select(g => g.Str("key")));
        Assert.NotEmpty(configured.Items("assembly"));
    }
}

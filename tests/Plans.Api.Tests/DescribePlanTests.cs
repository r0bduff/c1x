using System.Net;
using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>ST-08 Req 2: <c>GET /api/v1/plans/{id}</c>.</summary>
public class DescribePlanTests
{
    [Fact]
    public async Task ST08_AC2_ReturnsTheIdentityAndEveryInputWithItsTypeSpecificFields()
    {
        using var app = new ApiFactory();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/test-shelf");

        Assert.Equal("test-shelf", plan.Str("id"));
        Assert.Equal(1, plan.GetProperty("version").GetInt32());
        Assert.Equal("Test shelf", plan.Str("name"));
        Assert.Equal("live", plan.Str("status"));
        Assert.Equal("free", plan.Str("access"));
        Assert.Equal("Test", plan.Str("category"));

        var inputs = plan.Items("inputs");
        Assert.Equal(["width", "shelves", "finish", "tote", "customToteHeight", "ceilingHeight"],
            inputs.Select(i => i.Str("key")));

        var width = inputs[0];
        Assert.Equal("number", width.Str("type"));
        Assert.Equal("Width", width.Str("label"));
        Assert.Equal("Size", width.Str("group"));
        Assert.Equal(10, width.GetProperty("order").GetInt32());
        Assert.Equal(JsonValueKind.Null, width.GetProperty("help").ValueKind);
        Assert.Equal(JsonValueKind.Null, width.GetProperty("visibleWhen").ValueKind);
        Assert.Equal("in", width.Str("unit"));
        Assert.Equal(12m, width.GetProperty("min").GetDecimal());
        Assert.Equal(48m, width.GetProperty("max").GetDecimal());
        Assert.Equal(0.5m, width.GetProperty("step").GetDecimal());
        Assert.Equal(30m, width.GetProperty("default").GetDecimal());
        Assert.False(width.GetProperty("optional").GetBoolean());

        Assert.Equal("count", inputs[1].Str("unit"));

        var finish = inputs[2];
        Assert.Equal("choice", finish.Str("type"));
        Assert.Equal("natural", finish.Str("default"));
        Assert.Equal([("natural", "Natural"), ("painted", "Painted")],
            finish.Items("options").Select(o => (o.Str("value"), o.Str("label"))));

        var tote = inputs[3];
        Assert.Equal("catalog-ref", tote.Str("type"));
        Assert.Equal("totes", tote.Str("catalog"));
        Assert.True(tote.GetProperty("allowCustom").GetBoolean());
        Assert.Equal("greenmade-27", tote.Str("default"));

        var customHeight = inputs[4].GetProperty("visibleWhen");
        Assert.Equal("tote", customHeight.Str("key"));
        Assert.Equal("custom", customHeight.Str("value"));

        var ceiling = inputs[5];
        Assert.Equal(JsonValueKind.Null, ceiling.GetProperty("default").ValueKind);
        Assert.True(ceiling.GetProperty("optional").GetBoolean());
    }

    [Fact]
    public async Task ST08_AC2_ReturnsTheActiveTotesFromTheProvider()
    {
        using var app = new ApiFactory();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/test-shelf");

        var totes = plan.GetProperty("catalogs").Items("totes");

        // Active totes only: the retired one is left out (PE-D12).
        Assert.Equal(["greenmade-27", "hdx-27"], totes.Select(t => t.Str("id")));
        var greenmade = totes[0];
        var expected = InMemoryReferenceDataProvider.Greenmade27;
        Assert.Equal(
            ["id", "displayName", "brand", "store", "verified", "rimWidth", "depth", "heightWithLid", "lipHeight"],
            greenmade.EnumerateObject().Select(p => p.Name));
        Assert.Equal(expected.DisplayName, greenmade.Str("displayName"));
        Assert.Equal(expected.Brand, greenmade.Str("brand"));
        Assert.Equal(expected.Store, greenmade.Str("store"));
        Assert.True(greenmade.GetProperty("verified").GetBoolean());
        Assert.Equal(expected.RimWidth, greenmade.GetProperty("rimWidth").GetDecimal());
        Assert.Equal(expected.Depth, greenmade.GetProperty("depth").GetDecimal());
        Assert.Equal(expected.HeightWithLid, greenmade.GetProperty("heightWithLid").GetDecimal());
        Assert.Equal(expected.LipHeight, greenmade.GetProperty("lipHeight").GetDecimal());
        Assert.False(totes[1].GetProperty("verified").GetBoolean());
    }

    [Fact]
    public async Task ST08_Req2_ARetiredDefaultToteIsStillListed()
    {
        // Configure keeps accepting a plan's default tote after it is retired (ST-05), so shared
        // URLs keep working; the form must still be able to show it.
        var greenmade = InMemoryReferenceDataProvider.Greenmade27;
        using var app = new ApiFactory
        {
            ReferenceData = new InMemoryReferenceDataProvider(
                [InMemoryReferenceDataProvider.Hdx27],
                [InMemoryReferenceDataProvider.OneByTwelve],
                retiredTotes: [greenmade, InMemoryReferenceDataProvider.RetiredTote]),
        };
        var plan = await app.CreateClient().GetJson("/api/v1/plans/test-shelf");

        Assert.Equal(["hdx-27", "greenmade-27"], plan.GetProperty("catalogs").Items("totes").Select(t => t.Str("id")));
    }

    [Fact]
    public async Task CR19_AC2_TheDetailListsGroupsInFormOrderAllOpenWhenNoneIsDeclared()
    {
        using var app = new ApiFactory { Plans = [new TestShelfPlan()] };
        var plan = await app.CreateClient().GetJson("/api/v1/plans/test-shelf");

        var groups = plan.Items("groups");
        Assert.Equal(plan.Items("inputs").Select(i => i.Str("group")).Distinct(), groups.Select(g => g.Str("name")));
        Assert.All(groups, g => Assert.False(g.GetProperty("collapsed").GetBoolean()));
    }

    [Fact]
    public async Task CR19_AC4_TheToteWallDetailMarksOnlyBuildCollapsed()
    {
        using var app = new ApiFactory { Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData() };
        var plan = await app.CreateClient().GetJson("/api/v1/plans/tote-wall");

        Assert.Equal([("Size", false), ("Spacing", false), ("Tote", false), ("Build", true), ("Room", false)],
            plan.Items("groups").Select(g => (g.Str("name"), g.GetProperty("collapsed").GetBoolean())));
    }

    [Fact]
    public async Task ST08_Req2_DescribesBoolAndRepeatingGroupInputs()
    {
        using var app = new ApiFactory { Plans = [new FormPlan()], ShowUnreleased = true };
        var plan = await app.CreateClient().GetJson("/api/v1/plans/form-plan");

        Assert.Equal("coming", plan.Str("status"));
        Assert.Equal("paid", plan.Str("access"));

        var inputs = plan.Items("inputs");
        var wheels = inputs[0];
        Assert.Equal("bool", wheels.Str("type"));
        Assert.True(wheels.GetProperty("default").GetBoolean());
        Assert.Equal("Adds a caster under each corner.", wheels.Str("help"));

        var bins = inputs[1];
        Assert.Equal("repeating-group", bins.Str("type"));
        Assert.Equal(1, bins.GetProperty("minItems").GetInt32());
        Assert.Equal(4, bins.GetProperty("maxItems").GetInt32());
        Assert.Equal(2, bins.GetProperty("defaultItems").GetInt32());
        var items = bins.Items("items");
        Assert.Equal(["catalog-ref", "number"], items.Select(i => i.Str("type")));
        Assert.Equal("height", items[1].Str("key"));

        // A catalog referenced only inside a group is still served.
        Assert.Equal(2, plan.GetProperty("catalogs").Items("totes").Length);
    }

    [Fact]
    public async Task ST08_Req2_NoTotesWhenTheSchemaReferencesNoCatalog()
    {
        using var app = new ApiFactory { Plans = [new FormPlan(withTotes: false)], ShowUnreleased = true };
        var plan = await app.CreateClient().GetJson("/api/v1/plans/form-plan");

        Assert.Equal(JsonValueKind.Null, plan.GetProperty("catalogs").GetProperty("totes").ValueKind);
    }

    [Fact]
    public async Task CR10_AC1_ShowcaseListsEveryPresetInDeclaredOrderWithNameAndInputs()
    {
        using var app = new ApiFactory
        {
            Plans =
            [
                new TestShelfPlan
                {
                    Showcase =
                    [
                        new() { Name = "Tall", Inputs = new Dictionary<string, string> { ["shelves"] = "5", ["width"] = "24" } },
                        new() { Name = "Painted", Inputs = new Dictionary<string, string> { ["finish"] = "painted" } },
                    ],
                },
            ],
        };
        var plan = await app.CreateClient().GetJson("/api/v1/plans/test-shelf");

        var showcase = plan.Items("showcase");
        Assert.Equal(["Tall", "Painted"], showcase.Select(p => p.Str("name")));
        Assert.Equal([("shelves", "5"), ("width", "24")],
            showcase[0].GetProperty("inputs").EnumerateObject().Select(i => (i.Name, i.Value.GetString()!)).Order());
        Assert.Equal("painted", showcase[1].GetProperty("inputs").Str("finish"));
    }

    [Fact]
    public async Task CR10_AC2_ShowcaseIsAnEmptyListForAPlanWithNone()
    {
        // FormPlan doesn't mention Showcase at all, so this is the contract's default.
        using var app = new ApiFactory { Plans = [new FormPlan()], ShowUnreleased = true };
        var plan = await app.CreateClient().GetJson("/api/v1/plans/form-plan");

        Assert.Empty(plan.Items("showcase"));
    }

    [Fact]
    public async Task CR15_AC1_ViewsListsEveryViewInDeclaredOrder()
    {
        using var app = new ApiFactory
        {
            Plans =
            [
                new TestShelfPlan
                {
                    Views =
                    [
                        new() { Id = "front", Title = "Front elevation", Direction = ViewDirection.Front, ShowReference = true,
                            HeightMarks = new ViewHeightMarks("shelfTops", "Top") },
                        new() { Id = "right-side", Title = "Right side", Direction = ViewDirection.Right, ShowReference = false },
                    ],
                },
            ],
        };
        var plan = await app.CreateClient().GetJson("/api/v1/plans/test-shelf");

        var views = plan.Items("views");
        Assert.Equal(["front", "right-side"], views.Select(v => v.Str("id")));
        Assert.Equal(["Front elevation", "Right side"], views.Select(v => v.Str("title")));
        Assert.Equal(["front", "right"], views.Select(v => v.Str("direction")));
        Assert.Equal([true, false], views.Select(v => v.GetProperty("showReference").GetBoolean()));
        Assert.Equal("shelfTops", views[0].GetProperty("heightMarks").Str("table"));
        Assert.Equal("Top", views[0].GetProperty("heightMarks").Str("column"));
        Assert.Equal(JsonValueKind.Null, views[1].GetProperty("heightMarks").ValueKind);
    }

    [Fact]
    public async Task CR15_AC2_ViewsIsAnEmptyListForAPlanWithNone()
    {
        // FormPlan doesn't mention Views at all, so this is the contract's default.
        using var app = new ApiFactory { Plans = [new FormPlan()], ShowUnreleased = true };
        var plan = await app.CreateClient().GetJson("/api/v1/plans/form-plan");

        Assert.Empty(plan.Items("views"));
    }

    [Fact]
    public async Task ST08_AC6_UnknownPlanIdIs404ProblemDetails()
    {
        using var app = new ApiFactory();

        var response = await app.CreateClient().GetAsync("/api/v1/plans/no-such-plan");

        await Http.AssertProblem(response, HttpStatusCode.NotFound);
    }
}

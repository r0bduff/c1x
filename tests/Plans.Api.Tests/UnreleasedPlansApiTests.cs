using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Plan-Engine/CR-20 (released means live since EP-Paid-Plans/ST-01): the live site serves only released plans; UAT can be set to show the rest.</summary>
public class UnreleasedPlansApiTests
{
    private static ApiFactory Real(bool showUnreleased = false) => new()
    {
        Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(), ShowUnreleased = showUnreleased,
        Announced = [ComingSoon.Plan],
    };

    private static ApiFactory PaidShelf(bool showUnreleased) => new() { Plans = [new TestShelfPlan(paid: true, coming: true)], ShowUnreleased = showUnreleased };

    /// <summary>The body with the id swapped for a marker and the per-request trace id dropped.</summary>
    private static async Task<string> Body(HttpResponseMessage response, string id)
    {
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
        body.Remove("traceId");
        return body.ToJsonString().Replace(id, "{id}", StringComparison.Ordinal);
    }

    [Fact]
    public async Task CR20_AC1_TheLiveListHoldsOnlyReleasedPlans()
    {
        using var app = Real();
        var plans = (await app.CreateClient().GetJson("/api/v1/plans")).EnumerateArray().ToList();

        Assert.Equal(["tote-wall", "drill-battery-wall", "file-cabinet-workbench", "cold-frame"], plans.Select(p => p.Str("id")));
        Assert.All(plans, plan => Assert.True(plan.GetProperty("released").GetBoolean()));
    }

    [Theory]
    [InlineData(ComingSoon.Id)]
    public async Task CR20_AC2_AnAnnouncedPlanAnswersExactlyLikeAnUnknownIdOnTheLiveSettings(string id)
    {
        using var app = Real();
        var client = app.CreateClient();
        var unknown = new string('x', id.Length);

        var detail = await client.GetAsync($"/api/v1/plans/{id}");
        var detailUnknown = await client.GetAsync($"/api/v1/plans/{unknown}");
        var configure = await client.PostAsJsonAsync($"/api/v1/plans/{id}/configure", new { });
        var configureUnknown = await client.PostAsJsonAsync($"/api/v1/plans/{unknown}/configure", new { });

        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, configure.StatusCode);
        Assert.Equal(await Body(detailUnknown, unknown), await Body(detail, id));
        Assert.Equal(await Body(configureUnknown, unknown), await Body(configure, id));
        Assert.Equal(detailUnknown.Content.Headers.ContentType, detail.Content.Headers.ContentType);
    }

    [Fact]
    public async Task CR20_AC3_AComingPaidPlanIsNotListedAndAnswers404OnTheLiveSettings()
    {
        using var app = PaidShelf(showUnreleased: false);
        var client = app.CreateClient();

        Assert.Empty((await client.GetJson("/api/v1/plans")).EnumerateArray());
        var detail = await client.GetAsync("/api/v1/plans/test-shelf");
        var configure = await client.PostAsJsonAsync("/api/v1/plans/test-shelf/configure", new { });
        var unknown = await client.GetAsync("/api/v1/plans/no-such-plan");

        Assert.Equal(HttpStatusCode.NotFound, detail.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, configure.StatusCode);
        Assert.Equal(await Body(unknown, "no-such-plan"), await Body(detail, "test-shelf"));
    }

    [Fact]
    public async Task CR20_AC4_AComingPaidPlanIsListedAsNotReleasedAndConfiguresWhenUnreleasedPlansAreShown()
    {
        using var app = PaidShelf(showUnreleased: true);
        var client = app.CreateClient();

        var listed = Assert.Single((await client.GetJson("/api/v1/plans")).EnumerateArray());
        var detail = await client.GetJson("/api/v1/plans/test-shelf");
        var configured = await client.PostJson("/api/v1/plans/test-shelf/configure", "{}");

        Assert.Equal("test-shelf", listed.Str("id"));
        Assert.False(listed.GetProperty("released").GetBoolean());
        Assert.False(detail.GetProperty("released").GetBoolean());
        Assert.Equal("ok", configured.Str("outcome"));
    }

    [Theory]
    [InlineData(ComingSoon.Id)]
    public async Task CR20_AC5_AnnouncedPlansStayOffEvenWhenUnreleasedPlansAreShown(string id)
    {
        using var app = Real(showUnreleased: true);
        var client = app.CreateClient();

        var list = await client.GetJson("/api/v1/plans");

        Assert.DoesNotContain(id, list.EnumerateArray().Select(p => p.Str("id")));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/plans/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync($"/api/v1/plans/{id}/configure", new { })).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CR20_AC6_TheToteWallIsTheSameOnBothSettingsAndReleased(bool showUnreleased)
    {
        using var live = Real();
        using var other = Real(showUnreleased);
        var (a, b) = (live.CreateClient(), other.CreateClient());

        var detailA = await a.GetJson("/api/v1/plans/tote-wall");
        var detailB = await b.GetJson("/api/v1/plans/tote-wall");
        var configureA = await a.PostJson("/api/v1/plans/tote-wall/configure", "{}");
        var configureB = await b.PostJson("/api/v1/plans/tote-wall/configure", "{}");

        Assert.Equal(detailA.ToString(), detailB.ToString());
        Assert.Equal(configureA.ToString(), configureB.ToString());
        Assert.Equal((await a.GetJson("/api/v1/plans")).ToString(), (await b.GetJson("/api/v1/plans")).ToString());
        Assert.True(detailB.GetProperty("released").GetBoolean());
        Assert.All((await b.GetJson("/api/v1/plans")).EnumerateArray(), plan => Assert.True(plan.GetProperty("released").GetBoolean()));
    }

    [Fact]
    public async Task CR20_AC8_ConfigureWithAVersionOnAnUnreleasedPlanAnswersTheSame404()
    {
        using var app = PaidShelf(showUnreleased: false);
        var client = app.CreateClient();

        var named = await client.PostAsJsonAsync("/api/v1/plans/test-shelf/configure", new { version = 1 });
        var unknown = await client.PostAsJsonAsync("/api/v1/plans/no-such-plan/configure", new { version = 1 });

        Assert.Equal(HttpStatusCode.NotFound, named.StatusCode);
        Assert.Equal(await Body(unknown, "no-such-plan"), await Body(named, "test-shelf"));
    }
}

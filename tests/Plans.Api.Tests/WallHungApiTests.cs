using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;

namespace Plans.Api.Tests;

public class WallHungApiTests
{
    private const string Url = "/api/v1/plans/" + TestWallHungPlan.Id;

    private static ApiFactory App() => new() { Plans = [new TestWallHungPlan()] };

    [Fact]
    public async Task CR32_AC2_TooFewStudsReturnsAnErrorWithNoPartsOrSteps()
    {
        using var app = App();
        var result = await app.CreateClient().PostJson(Url + "/configure", """{ "inputs": { "width": "12" } }""");

        Assert.Equal("invalid", result.Str("outcome"));
        var error = Assert.Single(result.Items("validation"));
        Assert.Equal("error", error.Str("severity"));
        Assert.Equal("STUDS_TOO_FEW", error.Str("code"));
        Assert.Equal("This lands on 1 stud. Make it wider or move it so it crosses at least two.", error.Str("message"));
        Assert.Empty(result.Items("parts"));
        Assert.Empty(result.Items("steps"));
    }

    [Fact]
    public async Task CR32_AC5_FreeWallWarnsAndThePartsAndMarkedStepsAreReturned()
    {
        using var app = App();
        var result = await app.CreateClient().PostJson(Url + "/configure", """{ "inputs": { "freeWall": "40" } }""");

        Assert.Equal("ok", result.Str("outcome"));
        var warning = Assert.Single(result.Items("validation"));
        Assert.Equal("warning", warning.Str("severity"));
        Assert.Equal("WIDTH_EXCEEDED", warning.Str("code"));
        Assert.Single(result.Items("parts"));
        Assert.Equal([false, true], result.Items("steps").Select(step => step.GetProperty("anchor").GetBoolean()));
    }

    [Fact]
    public async Task CR32_AC8_WallHungPlanDetailCarriesTheExactNotice()
    {
        using var app = App();
        var detail = await app.CreateClient().GetJson(Url);

        Assert.True(detail.GetProperty("wallHung").GetBoolean());
        Assert.Equal("Check that your wall, studs and fasteners can hold this build and everything you put on it. C1X doesn't rate or promise how much any build holds.",
            detail.Str("wallHungNotice"));
    }
}

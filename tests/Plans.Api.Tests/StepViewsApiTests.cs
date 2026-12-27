using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

public class StepViewsApiTests
{
    [Fact]
    public async Task ST06_AC1_ToteWallCarriesItsDefaultViewAndExplodeOffsets()
    {
        using var app = new ApiFactory
        {
            Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
        };
        var inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01"));
        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure",
            JsonSerializer.Serialize(new { version = 1, inputs }));

        Assert.Equal((0.6m, 0.35m, 1m), Vector(response.GetProperty("defaultView")));
        var parts = response.Items("parts").ToArray();
        Assert.NotEmpty(parts);
        foreach (var part in parts)
        {
            decimal? z = part.Str("partNumber") switch
            {
                "R-01" => 8m,
                "X-01" => -8m,
                "B-01" => 20m,
                _ => null,
            };
            if (z is { } offset)
                Assert.Equal((0m, 0m, offset), Vector(part.GetProperty("explode")));
            else
                Assert.False(part.TryGetProperty("explode", out _));
        }
        Assert.All(response.Items("steps"), step => Assert.False(step.TryGetProperty("view", out _)));
    }

    [Fact]
    public async Task ST06_AC2_APlanWithoutADefaultViewGetsTheStandardDirection()
    {
        using var app = new ApiFactory();
        var response = await app.CreateClient().PostJson("/api/v1/plans/test-shelf/configure", "{}");

        Assert.Equal((0.6m, 0.35m, 1m), Vector(response.GetProperty("defaultView")));
    }

    [Fact]
    public async Task ST06_AC3_OnlyTheStepWithAnOverrideCarriesAView()
    {
        using var app = new ApiFactory { Plans = [new TestShelfPlan { StepTwoView = new(1, 0, 0) }] };
        var response = await app.CreateClient().PostJson("/api/v1/plans/test-shelf/configure", "{}");
        var steps = response.Items("steps").ToArray();

        Assert.Equal(2, steps.Length);
        Assert.False(steps[0].TryGetProperty("view", out _));
        Assert.Equal((1m, 0m, 0m), Vector(steps[1].GetProperty("view")));
    }

    private static (decimal X, decimal Y, decimal Z) Vector(JsonElement element) =>
        (element.GetProperty("x").GetDecimal(), element.GetProperty("y").GetDecimal(), element.GetProperty("z").GetDecimal());
}

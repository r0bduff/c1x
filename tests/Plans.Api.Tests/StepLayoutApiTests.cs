using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;

namespace Plans.Api.Tests;

/// <summary>CR-40: a step can draw its own parts, which the configure response sends as <c>layout</c>.</summary>
public class StepLayoutApiTests
{
    private static async Task<JsonElement> Configure(bool stepLayout, bool paid = false)
    {
        using var app = new ApiFactory
        {
            Plans = [new TestShelfPlan(paid: paid)
            {
                StepLayout = stepLayout, PartLetters = new Dictionary<string, string> { ["S-01"] = "A" },
            }],
        };
        return await app.CreateClient().PostJson("/api/v1/plans/test-shelf/configure", """{"inputs":{}}""");
    }

    [Fact]
    public async Task CR40_AC1_Step2HasItsTwoLayoutPartsAndStep1HasNone()
    {
        var response = await Configure(stepLayout: true);
        var steps = response.Items("steps");

        Assert.False(steps[0].TryGetProperty("layout", out _));
        var layout = steps[1].Items("layout");
        Assert.Equal(["flat-side-left", "flat-side-right"], layout.Select(p => p.Str("id")));
        Assert.Equal("A", layout[0].Str("letter"));
        var shape = response.Items("parts")[0].EnumerateObject().Select(p => p.Name).ToHashSet();
        Assert.All(layout, p =>
        {
            Assert.Equal("context", p.Str("role"));
            Assert.Subset(shape, p.EnumerateObject().Select(x => x.Name).ToHashSet());
        });
    }

    [Fact]
    public async Task CR40_AC2_AndAC4_NothingButTheStepChanges()
    {
        var with = await Configure(stepLayout: true);
        var without = await Configure(stepLayout: false);

        foreach (var property in without.EnumerateObject().Where(p => p.Name != "steps"))
            Assert.Equal(property.Value.GetRawText(), with.GetProperty(property.Name).GetRawText());
        Assert.All(without.Items("steps"), s => Assert.False(s.TryGetProperty("layout", out _)));
        Assert.Equal(without.Items("steps")[0].GetRawText(), with.Items("steps")[0].GetRawText());
    }

    [Fact]
    public async Task CR40_AC5_TheLockedPreviewSendsNoLayout()
    {
        var response = await Configure(stepLayout: true, paid: true);

        Assert.True(response.GetProperty("locked").GetBoolean());
        Assert.All(response.Items("steps"), s => Assert.False(s.TryGetProperty("layout", out _)));
    }
}

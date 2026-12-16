using System.Text.Json;
using Plans.Api.Contracts;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;

namespace Plans.Api.Tests;

/// <summary>CR-21: the configure response carries each step's phase, caption, check, caution, people and worked-on parts.</summary>
public class StepTextApiTests
{
    private const string Url = "/api/v1/plans/test-shelf/configure";

    private static async Task<JsonElement> Configure(bool stepText, string width = "30")
    {
        using var app = new ApiFactory { Plans = [new TestShelfPlan { StepText = stepText }] };
        return await app.CreateClient().PostJson(Url, $$"""{ "inputs": { "width": "{{width}}" } }""");
    }

    [Fact]
    public async Task CR21_AC1_EachStepHasItsPhaseCaptionPeopleAndWorksOnInOrder()
    {
        var steps = (await Configure(stepText: true)).Items("steps");

        Assert.Equal([1, 2, 3], steps.Select(s => s.GetProperty("number").GetInt32()));
        Assert.Equal(["Cut", "Frames", "Rails"], steps.Select(s => s.Str("phase")));
        Assert.All(steps, s => Assert.False(string.IsNullOrWhiteSpace(s.Str("caption"))));
        Assert.Equal([1, 2, 1], steps.Select(s => s.GetProperty("people").GetInt32()));
        Assert.Equal(["side-left", "side-right"], steps[0].Items("worksOn").Select(i => i.GetString()));
        Assert.Empty(steps[1].Items("worksOn"));
        Assert.Equal("Stand the sides together: the tops should line up.", steps[0].Str("check"));
        Assert.Equal("Clamp before driving screws.", steps[1].Str("caution"));

        // A step without a check or caution leaves them out.
        Assert.False(steps[2].TryGetProperty("check", out _));
        Assert.False(steps[2].TryGetProperty("caution", out _));
    }

    [Fact]
    public void CR21_AC2_TenWorkedOnPartsAreListed()
    {
        var ids = Enumerable.Range(1, 10).Select(i => $"part-{i}").ToList();
        var step = new AssemblyStep { Number = 1, TitleKey = "k", Title = "Cut", WorksOn = ids };

        Assert.Equal(ids, AssemblyStepDto.From(step).WorksOn);
    }

    [Fact]
    public async Task CR21_AC5_APlanWithoutStepTextHasNoPhaseOrCaptionAndOnePerson()
    {
        var steps = (await Configure(stepText: false)).Items("steps");

        Assert.Equal(2, steps.Length);
        Assert.All(steps, s =>
        {
            Assert.False(s.TryGetProperty("phase", out _));
            Assert.False(s.TryGetProperty("caption", out _));
            Assert.Equal(1, s.GetProperty("people").GetInt32());
            Assert.Empty(s.Items("worksOn"));
        });
    }

    [Fact]
    public async Task CR21_AC7_AnInvalidConfigureHasNoSteps()
    {
        var result = await Configure(stepText: true, width: "45");

        Assert.Equal("invalid", result.Str("outcome"));
        Assert.Empty(result.Items("steps"));
    }

    [Fact]
    public async Task CR21_AC8_TheOpenApiDocumentDescribesTheNewStepFields()
    {
        using var app = new ApiFactory { Environment = "Development" };
        var document = await app.CreateClient().GetJson("/openapi/v1.json");
        var step = document.GetProperty("components").GetProperty("schemas").GetProperty("AssemblyStepDto");
        var properties = step.GetProperty("properties");

        foreach (var name in new[] { "phase", "caption", "check", "caution", "people", "worksOn" })
            Assert.True(properties.TryGetProperty(name, out _), name);

        // phase and caption are absent for a plan that hasn't declared them, so they are not required.
        var required = step.GetProperty("required").EnumerateArray().Select(r => r.GetString()).ToList();
        Assert.DoesNotContain("phase", required);
        Assert.DoesNotContain("caption", required);
        Assert.Equal("array", properties.GetProperty("worksOn").Str("type"));
    }
}

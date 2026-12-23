using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Plan-Engine/CR-30: roles, shapes and looks on the wire and in the OpenAPI document.</summary>
public class ContextPartsApiTests
{
    [Fact]
    public async Task CR30_AC1_RolesShapesAndLooksAreInTheResponse()
    {
        using var app = new ApiFactory { Plans = [new TestContextPlan()], ReferenceData = TestContextPlan.ReferenceData() };
        var response = await app.CreateClient().PostJson($"/api/v1/plans/{TestContextPlan.Id}/configure", """{ "inputs": {} }""");

        var parts = response.Items("parts").ToDictionary(p => p.Str("id"));
        Assert.Equal(("hardware", "cylinder", "metal"),
            (parts["leaf-a"].Str("role"), parts["leaf-a"].Str("shape"), parts["leaf-a"].Str("appearance")));
        Assert.All(new[] { parts["stud-1"], parts["stud-2"] }, stud =>
        {
            Assert.Equal(("context", "box", "wall"), (stud.Str("role"), stud.Str("shape"), stud.Str("appearance")));
            Assert.Equal(System.Text.Json.JsonValueKind.Null, stud.GetProperty("step").ValueKind);
        });
        Assert.Equal("clear", parts["roof"].Str("appearance"));

        // AC3 and AC5 on the wire: the studs don't widen the build, and the drill adds no shopping line.
        Assert.Equal(48m, response.GetProperty("extent").GetProperty("size").GetProperty("x").GetDecimal());
        var lines = response.GetProperty("shopping").Items("groups").Single().Items("lines").Select(l => l.Str("id"));
        Assert.Equal(["2x4@96", "SCR-158", "poly-corrugated-8ft@96"], lines.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task CR30_AC6_EveryToteWallPartIsABox()
    {
        using var app = new ApiFactory
        {
            Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
        };
        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure", """{ "inputs": {} }""");

        Assert.All(response.Items("parts"), p => Assert.Equal("box", p.Str("shape")));
    }

    [Fact]
    public async Task CR30_AC7_OpenApiDescribesTheNewValuesAndANullableStep()
    {
        using var app = new ApiFactory { Environment = "Development" };
        var document = await app.CreateClient().GetJson("/openapi/v1.json");
        var schemas = document.GetProperty("components").GetProperty("schemas");

        string[] Values(string type) => [.. schemas.GetProperty(type).Items("enum").Select(e => e.GetString()!)];

        Assert.Equal(["cut", "reference", "hardware", "context"], Values("PartRole"));
        Assert.Equal(["box", "cylinder", "tool"], Values("PartShape"));
        Assert.Equal(["metal", "wall", "clear", "mdf", "laminate", "bright-metal"], Values("Appearance").Skip(6));
        Assert.Equal(["integer", "null"],
            schemas.GetProperty("PartDto").GetProperty("properties").GetProperty("step").Items("type").Select(t => t.GetString()).Order());
    }
}

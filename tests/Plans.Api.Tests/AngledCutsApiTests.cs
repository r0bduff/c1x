using System.Text.Json;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Results;
using Plans.Core.Tests.ToteWall;
using static Plans.Core.Results.PartDimension;

namespace Plans.Api.Tests;

/// <summary>EP-Plan-Engine/CR-29: bevels and clip angles on the wire and in the OpenAPI document.</summary>
public class AngledCutsApiTests
{
    [Fact]
    public void CR29_AC1_ABevelOnTheWire()
    {
        var part = new Part
        {
            Id = "strip",
            PartNumber = "A-01",
            Name = "Strip",
            Role = PartRole.Cut,
            Stock = "ply-3-4",
            Length = 48m,
            Width = 3.5m,
            Thickness = 0.75m,
            Min = new Vec3(0m, 0m, 0m),
            Orientation = new(Length, Thickness, Width),
            Cuts = [new Bevel(SlotEdge.VMax, Slope.FromDegrees(45m), LongFace.Front)],
            Appearance = Appearance.Sheet,
            Assemble = AssembleStyle.Grow,
            Step = 1,
        };
        var options = new JsonSerializerOptions();
        ApiJson.Configure(options);

        var cut = JsonSerializer.SerializeToElement(PartDto.From(part), options).GetProperty("cuts")[0];

        Assert.Equal(["kind", "edge", "rise", "run", "longFace", "angleText"], cut.EnumerateObject().Select(p => p.Name));
        Assert.Equal(("bevel", "v-max", "front", "45°"),
            (cut.Str("kind"), cut.Str("edge"), cut.Str("longFace"), cut.Str("angleText")));
        Assert.Equal((1m, 1m), (cut.GetProperty("rise").GetDecimal(), cut.GetProperty("run").GetDecimal()));
    }

    [Fact]
    public async Task CR29_AC12_TheToteWallsClipsGainOnlyAnAngle()
    {
        using var app = new ApiFactory
        {
            Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
        };
        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure", """{ "inputs": {} }""");

        var cuts = response.Items("parts").SelectMany(p => p.Items("cuts")).ToList();

        Assert.NotEmpty(cuts);
        Assert.All(cuts, cut =>
        {
            Assert.Equal(["kind", "corner", "du", "dv", "angleText"], cut.EnumerateObject().Select(p => p.Name));
            Assert.EndsWith("°", cut.Str("angleText"));
        });
    }

    [Fact]
    public async Task CR29_AC13_OpenApiDescribesTheBevelAndTheAngle()
    {
        using var app = new ApiFactory { Environment = "Development" };
        var document = await app.CreateClient().GetJson("/openapi/v1.json");
        var schemas = document.GetProperty("components").GetProperty("schemas");

        static string[] Required(JsonElement schema) =>
            [.. schema.GetProperty("required").EnumerateArray().Select(r => r.GetString()!).Order()];

        Assert.Equal(["angleText", "edge", "kind", "longFace", "rise", "run"], Required(schemas.GetProperty("CutDtoBevelDto")));
        Assert.Equal(["angleText", "corner", "du", "dv", "kind"], Required(schemas.GetProperty("CutDtoClipDto")));
        Assert.Equal(["front", "back"], schemas.GetProperty("LongFace").Items("enum").Select(e => e.GetString()));
    }
}

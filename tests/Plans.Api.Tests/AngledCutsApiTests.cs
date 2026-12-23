using System.Text.Json;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Results;
using Plans.Core.Tests;
using Plans.Core.Tests.ToteWall;
using static Plans.Core.Results.PartDimension;

namespace Plans.Api.Tests;

/// <summary>EP-Plan-Engine/CR-29: bevels and clip angles on the wire and in the OpenAPI document.</summary>
public class AngledCutsApiTests
{
    [Fact]
    public void CR39_AC1_AMiteredAndATaperedPartCarryTheirNotes()
    {
        var golden = GoldenCases.Load("EP-Plan-Engine").GetProperty("angledCuts").EnumerateArray()
            .ToDictionary(c => c.Str("id"));
        decimal Number(string id, string section, string name) => golden[id].GetProperty(section).GetProperty(name).GetDecimal();
        var flat = new Orientation(Length, Thickness, Width);

        Part Board(string id, params Cut[] cuts) => new()
        {
            Id = id,
            PartNumber = "A-01",
            Name = "Board",
            Role = PartRole.Cut,
            Stock = "1x6",
            Length = Number(id, "blank", "length"),
            Width = Number(id, "blank", "width"),
            Thickness = Number(id, "blank", "thickness"),
            Min = new Vec3(0m, 0m, 0m),
            Orientation = flat,
            Cuts = cuts,
            Appearance = Appearance.Lumber,
            Assemble = AssembleStyle.Grow,
            Step = 1,
        };
        var slope = Slope.FromDegrees(Number("PE-GC-59", "cut", "degrees"));
        var width = Number("PE-GC-59", "blank", "width");
        var mitered = Board("PE-GC-59",
            Clip.EndCut(ClipCorner.UMinVMax, slope, width, flat),
            Clip.EndCut(ClipCorner.UMaxVMax, slope, width, flat));
        var tapered = Board("PE-GC-61",
            new Clip(ClipCorner.UMaxVMax, Number("PE-GC-61", "cut", "du"), Number("PE-GC-61", "cut", "dv")));
        var options = new JsonSerializerOptions();
        ApiJson.Configure(options);

        Assert.All(new[] { mitered, tapered }, part =>
        {
            Assert.NotNull(CutNotes.For(part));
            Assert.Equal(CutNotes.For(part), JsonSerializer.SerializeToElement(PartDto.From(part), options).Str("cutNote"));
        });
        // Req 1: only cut parts have a note; a tool drawn with clipped corners has none.
        Assert.Null(PartDto.From(tapered with { Role = PartRole.Reference }).CutNote);
    }

    [Fact]
    public async Task CR39_AC2_OnlyTheToteWallsAngledPartsCarryANote()
    {
        using var app = new ApiFactory
        {
            Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
        };
        var inputs = JsonSerializer.Serialize(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")));
        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure", $$"""{ "inputs": {{inputs}} }""");

        var parts = response.Items("parts").ToList();

        Assert.Contains(parts, p => p.Items("cuts").Any());
        Assert.All(parts, p => Assert.Equal(
            p.Items("cuts").Any(c => c.Str("kind") is "clip" or "bevel"), p.TryGetProperty("cutNote", out _)));
    }

    [Fact]
    public async Task CR39_AC3_OpenApiDescribesTheCutNoteAsOptional()
    {
        using var app = new ApiFactory { Environment = "Development" };
        var document = await app.CreateClient().GetJson("/openapi/v1.json");
        var part = document.GetProperty("components").GetProperty("schemas").GetProperty("PartDto");

        Assert.True(part.GetProperty("properties").TryGetProperty("cutNote", out _));
        Assert.DoesNotContain("cutNote", part.GetProperty("required").EnumerateArray().Select(r => r.GetString()));
    }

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

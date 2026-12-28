using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using Plans.Data.Reference;
using static Plans.Core.Results.PartDimension;

namespace Plans.Api.Tests;

public class ToolPartsApiTests
{
    private const string Horse = "sawhorse";
    private const string Arrow = "arrow-down";
    private static readonly ToolCatalog Catalog = new(Path.GetDirectoryName(ToolCatalogApiTests.ToolFilePath(Horse))!);
    private static readonly TestToolPlan Plan = new();
    private static readonly InMemoryReferenceDataProvider Data = new(
        [], [TestContextPlan.RoofPanel, InMemoryReferenceDataProvider.TwoByFour],
        tools: [Catalog.Find(Horse)!.Spec, Catalog.Find(Arrow)!.Spec]);

    private static ConfigureResult Configure() =>
        new PlanEngine(new PlanCatalog([Plan], showUnreleased: true), Data).Configure(Plan.Identity.Id, null, RawInputs.Empty);

    [Fact]
    public void CR38_AC3_AToolTurnsItsCatalogFootprintAndPassesTheChecker()
    {
        var answer = Configure();
        var arrow = answer.Result!.Parts.Single(p => p.Id == "arrow");
        Assert.Equal(PartShape.Tool, arrow.Shape);
        Assert.Equal(Arrow, arrow.Tool);
        Assert.Equal(ToolFacing.PositiveX, arrow.Facing);
        Assert.Equal(new Vec3(10m, 0m, 2m), arrow.Min);
        Assert.Equal(new Vec3(3.4m, 5m, 0.3m), arrow.Size);
        Assert.Empty(PlanResultChecker.Check(answer.Result, answer.Reference));
    }

    [Fact]
    public void CR38_AC4_RejectsAnUnknownTool() =>
        CheckChange("arrow", p => p with { Tool = "nope" }, "unknown tool id");

    [Fact]
    public void CR38_AC4_RejectsAToolWithTheWrongBlank() =>
        CheckChange("arrow", p => p with { Length = p.Length + 1m }, "turned tool footprint");

    [Fact]
    public void CR38_AC4_RejectsACutTool() =>
        CheckChange("arrow", p => p with { Role = PartRole.Cut }, "reference role");

    [Fact]
    public void CR38_RejectsToolFieldsOnABox()
    {
        CheckChange("metal", p => p with { Tool = Arrow }, "non-tool shape");
        CheckChange("metal", p => p with { Facing = ToolFacing.PositiveX }, "non-tool shape");
    }

    [Fact]
    public void CR38_RejectsSharedPartNumbersWithDifferentToolsOrFacings()
    {
        var answer = Configure();
        var result = answer.Result!;
        var horse = result.Parts.Single(p => p.Id == "horse");
        foreach (var twin in new[] { horse with { Facing = ToolFacing.NegativeZ }, horse with { Tool = Arrow } })
        {
            var changed = result with { Parts = [.. result.Parts, twin with { Id = "duplicate" }] };
            Assert.Contains(PlanResultChecker.Check(changed, answer.Reference), error => error.Rule == CheckRule.PartNumberIdentity);
        }
    }

    [Theory]
    [InlineData(Appearance.Metal)]
    [InlineData(Appearance.BrightMetal)]
    public void CR38_AC5_MetalLooksAreForReferenceAndHardwareParts(Appearance look)
    {
        CheckChange("metal", p => p with { Appearance = look }, null);
        CheckChange("metal", p => p with { Appearance = look, Role = PartRole.Hardware }, null);
        CheckChange("mdf", p => p with { Appearance = look }, "metal look");
        CheckChange("metal", p => p with { Appearance = look, Role = PartRole.Context, Step = null }, "metal look");
    }

    [Theory]
    [InlineData(Appearance.Mdf)]
    [InlineData(Appearance.Laminate)]
    public void CR38_AC5_SheetLooksAreForCutSheetParts(Appearance look)
    {
        CheckChange("mdf", p => p with { Appearance = look }, null);
        CheckChange("mdf", p => p with { Appearance = look, Stock = "2x4" }, "cut sheet part");
        CheckChange("metal", p => p with { Appearance = look }, "cut sheet part");
    }

    private static void CheckChange(string id, Func<Part, Part> change, string? expected)
    {
        var answer = Configure();
        var result = answer.Result! with { Parts = [.. answer.Result!.Parts.Select(p => p.Id == id ? change(p) : p)] };
        var problems = PlanResultChecker.Check(result, answer.Reference).Where(p => p.Rule == CheckRule.RoleRules);
        if (expected is null)
            Assert.Empty(problems);
        else
        {
            var problem = Assert.Single(problems);
            Assert.Contains($"'{id}'", problem.Message);
            Assert.Contains(expected, problem.Message);
        }
    }

    [Fact]
    public async Task CR38_AC7_ConfigureReturnsBothToolsAndTheFourLooks()
    {
        using var app = new ApiFactory { Plans = [Plan], ReferenceData = Data };
        using var response = await app.CreateClient().PostRaw($"/api/v1/plans/{Plan.Identity.Id}/configure", "{}");
        response.EnsureSuccessStatusCode();
        var bytes = await response.Content.ReadAsByteArrayAsync();
        using var json = JsonDocument.Parse(bytes);
        var parts = json.RootElement.Items("parts");
        var tools = parts.Where(p => p.Str("shape") == "tool").ToArray();
        Assert.Equal([(Horse, "+z"), (Arrow, "+x")], tools.Select(p => (p.Str("tool"), p.Str("facing"))));
        Assert.Equal(new Vec3(15m, 29m, 23m), Vector(tools[0].GetProperty("size")));
        Assert.Equal(new Vec3(3.4m, 5m, 0.3m), Vector(tools[1].GetProperty("size")));
        Assert.Equal(new Vec3(10m, 0m, 2m), Vector(tools[1].GetProperty("min")));
        Assert.Equal(["mdf", "laminate", "metal", "bright-metal"], parts.Skip(2).Select(p => p.Str("appearance")));
        await ToolFixtures.CheckOrRecord("tools-and-looks.json", bytes);

        static Vec3 Vector(JsonElement value) => new(
            value.GetProperty("x").GetDecimal(), value.GetProperty("y").GetDecimal(), value.GetProperty("z").GetDecimal());
    }

    [Fact]
    public async Task CR38_TheLockedPreviewKeepsThePublicToolFootprint()
    {
        var paid = new TestToolPlan(PlanAccess.Paid);
        using var app = new ApiFactory { Plans = [paid], ReferenceData = Data, Released = paid.Identity.Id };
        var response = await app.CreateClient().PostJson($"/api/v1/plans/{paid.Identity.Id}/configure", "{}");
        Assert.True(response.GetProperty("locked").GetBoolean());
        var arrow = Assert.Single(response.Items("parts"), p => p.Str("id") == "arrow");

        Assert.Equal(3.4m, arrow.GetProperty("length").GetDecimal());
        var size = arrow.GetProperty("size");
        Assert.Equal(3.4m, size.GetProperty("x").GetDecimal());
        Assert.Equal(5m, size.GetProperty("y").GetDecimal());
        Assert.Equal(0.3m, size.GetProperty("z").GetDecimal());
    }

    private sealed class TestToolPlan(PlanAccess access = PlanAccess.Free) : IPlanGenerator
    {
        public PlanIdentity Identity { get; } = new TestShelfPlan().Identity with
        {
            Id = "test-tools", Name = "Test tools", Access = access,
            PriceCents = access == PlanAccess.Paid ? 1000 : null,
        };
        public InputSchema Schema { get; } = new([]);
        public IReadOnlyList<string> StockIds { get; } = [TestContextPlan.Roof, "2x4"];
        public IReadOnlyList<string> ToolIds { get; } = [Horse, Arrow];

        public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];

        public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => new()
        {
            Parts =
            [
                ToolPart.Place(reference, Horse, new(40m, 0m, 2m), "horse", "T-01", "Sawhorse", AssembleStyle.Drop, 1),
                ToolPart.Place(reference, Arrow, new(10m, 0m, 2m), "arrow", "T-02", "Arrow", AssembleStyle.Drop, 1, ToolFacing.PositiveX),
                Box("mdf", "P-01", PartRole.Cut, TestContextPlan.Roof, 12m, Appearance.Mdf, 0m),
                Box("laminate", "P-02", PartRole.Cut, TestContextPlan.Roof, 16m, Appearance.Laminate, 14m),
                Box("metal", "R-01", PartRole.Reference, "cabinet", 3m, Appearance.Metal, 32m),
                Box("bright-metal", "R-02", PartRole.Reference, "cabinet", 4m, Appearance.BrightMetal, 36m),
            ],
            Hardware = [],
            Steps = [new AssemblyStep { Number = 1, TitleKey = "place", Title = "Place the parts", PartNumbers = ["T-01", "T-02", "P-01", "P-02", "R-01", "R-02"] }],
        };

        private static Part Box(string id, string number, PartRole role, string stock, decimal length, Appearance look, decimal x) => new()
        {
            Id = id, PartNumber = number, Name = id, Role = role, Stock = stock, Length = length, Width = 8m,
            Thickness = 0.5m, Min = new(x, 0m, 0m), Orientation = new(Length, Thickness, Width),
            Appearance = look, Assemble = AssembleStyle.Grow, Step = 1,
        };
    }
}

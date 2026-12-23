using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Api.Tests;

public class MovingPartsTests
{
    [Fact]
    public async Task CR31_AC1_ConfigureReturnsTheHingeSlideAndMovingParts()
    {
        var result = await Configure();

        var pivot = Assert.Single(result.Items("pivots"));
        Assert.Equal(("lid-hinge", "x", -95m), (pivot.Str("id"), pivot.Str("axis"), pivot.GetProperty("openAngle").GetDecimal()));
        Assert.Equal((0m, 12m, 0m), Vector(pivot.GetProperty("origin")));

        var slide = Assert.Single(result.Items("slides"));
        Assert.Equal(("drawer-slide", "z", 14.5m),
            (slide.Str("id"), slide.Str("axis"), slide.GetProperty("openDistance").GetDecimal()));

        var parts = result.Items("parts");
        Assert.Equal("lid-hinge", parts.Single(p => p.Str("id") == "lid").Str("movesWith"));
        Assert.Equal("drawer-slide", parts.Single(p => p.Str("id") == "drawer").Str("movesWith"));
        Assert.False(parts.Single(p => p.Str("id") == "back").TryGetProperty("movesWith", out _));
        Assert.Empty(PlanResultChecker.Check(MovingPlan.Model));
    }

    [Theory]
    [InlineData(-181)]
    [InlineData(0)]
    [InlineData(200)]
    public void CR31_AC2_RejectsInvalidPivotAngles(int angle)
    {
        var model = MovingPlan.Model;
        AssertProblem(model with { Pivots = [model.Pivots[0] with { OpenAngle = angle }] }, "Pivot 'lid-hinge'", "open angle");
    }

    [Fact]
    public void CR31_AC2_RejectsZeroSlideDistance()
    {
        var model = MovingPlan.Model;
        AssertProblem(model with { Slides = [model.Slides[0] with { OpenDistance = 0 }] }, "Slide 'drawer-slide'", "open distance");
    }

    [Fact]
    public void CR31_AC2_RejectsInvalidWorldAxes()
    {
        var model = MovingPlan.Model;
        AssertProblem(model with { Pivots = [model.Pivots[0] with { Axis = (Axis)3 }] }, "Pivot 'lid-hinge'", "axis");
        AssertProblem(model with { Slides = [model.Slides[0] with { Axis = (Axis)3 }] }, "Slide 'drawer-slide'", "axis");
    }

    [Fact]
    public void CR31_AC2_RejectsIdsRepeatedWithinOrAcrossMovementTypes()
    {
        var model = MovingPlan.Model;
        var pivot = model.Pivots[0];
        var slide = model.Slides[0];
        AssertProblem(model with { Pivots = [pivot, pivot] }, "Pivot 'lid-hinge'", "reuses");
        AssertProblem(model with { Slides = [slide, slide] }, "Slide 'drawer-slide'", "reuses");
        AssertProblem(model with { Pivots = [pivot, pivot with { Id = slide.Id }] }, "Slide 'drawer-slide'", "reuses");
    }

    [Fact]
    public void CR31_AC2_RejectsAnUndeclaredPartMovement()
    {
        var model = MovingPlan.Model;
        var parts = model.Parts.Select(p => p.Id == "lid" ? p with { MovesWith = "missing" } : p).ToArray();
        AssertProblem(model with { Parts = parts }, "Part 'lid'", "'missing'");
    }

    [Theory]
    [InlineData(-180)]
    [InlineData(180)]
    public void CR31_AC2_AllowsPivotAngleLimitsAndNegativeSlideDistance(int angle)
    {
        var model = MovingPlan.Model;
        Assert.Empty(PlanResultChecker.Check(model with
        {
            Pivots = [model.Pivots[0] with { OpenAngle = angle }],
            Slides = [model.Slides[0] with { OpenDistance = -14.5m }],
        }));
    }

    [Fact]
    public async Task CR31_AC3_ConfigureMeasuresTheClosedPose()
    {
        var result = await Configure();

        var extent = result.GetProperty("extent");
        Assert.Equal((0m, 0m, 0m), Vector(extent.GetProperty("min")));
        Assert.Equal((24m, 13m, 16m), Vector(extent.GetProperty("size")));
        Assert.Equal(16m, Assert.Single(result.Items("summary")).GetProperty("value").GetDecimal());
    }

    private static async Task<JsonElement> Configure()
    {
        using var app = new ApiFactory { Plans = [new MovingPlan()] };
        var result = await app.CreateClient().PostJson("/api/v1/plans/moving-parts/configure", "{}");
        Assert.Equal("ok", result.Str("outcome"));
        return result;
    }

    private static (decimal X, decimal Y, decimal Z) Vector(JsonElement point) =>
        (point.GetProperty("x").GetDecimal(), point.GetProperty("y").GetDecimal(), point.GetProperty("z").GetDecimal());

    private static void AssertProblem(PlanResult result, string item, string detail)
    {
        var problem = Assert.Single(PlanResultChecker.Check(result));
        Assert.Equal(CheckRule.Movement, problem.Rule);
        Assert.Contains(item, problem.Message);
        Assert.Contains(detail, problem.Message);
    }

    private sealed class MovingPlan : IPlanGenerator
    {
        public static PlanResult Model { get; } = new()
        {
            Parts =
            [
                Panel("back", "B-01", 24, 12, new Vec3(0, 0, 0), new(PartDimension.Length, PartDimension.Width, PartDimension.Thickness)),
                Panel("lid", "L-01", 24, 16, new Vec3(0, 12, 0), Flat) with { MovesWith = "lid-hinge" },
                Panel("drawer", "D-01", 22, 15, new Vec3(1, 2, 1), Flat) with { MovesWith = "drawer-slide" },
            ],
            Steps = [new() { Number = 1, TitleKey = "assemble", Title = "Assemble", PartNumbers = ["B-01", "L-01", "D-01"] }],
            Pivots = [new("lid-hinge", Axis.X, new Vec3(0, 12, 0), -95)],
            Slides = [new("drawer-slide", Axis.Z, 14.5m)],
            Summary = [new SingleSummaryValue("depth", "Closed depth", isHeadline: true, 16, SummaryUnit.Inches)],
        };

        private static Orientation Flat => new(PartDimension.Length, PartDimension.Thickness, PartDimension.Width);

        public PlanIdentity Identity { get; } = new()
        {
            Id = "moving-parts", Version = 1, Name = "Moving parts", Status = PlanStatus.Live,
            Access = PlanAccess.Free, Build = PlanBuild.BuiltAndTested, Category = "Test", Summary = "Test plan.", Position = 1,
            Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
        };

        public InputSchema Schema { get; } = new([]);
        public IReadOnlyList<string> StockIds { get; } = [];
        public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];
        public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => Model;

        private static Part Panel(string id, string number, decimal length, decimal width, Vec3 min, Orientation orientation) => new()
        {
            Id = id, PartNumber = number, Name = id, Role = PartRole.Reference, Stock = "test-panel",
            Length = length, Width = width, Thickness = 1, Min = min, Orientation = orientation,
            Appearance = Appearance.ReferenceBody, Assemble = AssembleStyle.Drop, Step = 1,
        };
    }
}

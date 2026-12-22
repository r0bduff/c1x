using System.Text.Json;
using Plans.Core.Results;
using static Plans.Core.Results.PartDimension;

namespace Plans.Core.Tests.Results;

public class TurnGoldenTests
{
    [Theory]
    [InlineData("PE-GC-62")]
    [InlineData("PE-GC-63")]
    public void CR36_AC1_TurnedSizeMatchesTheGoldenCase(string id)
    {
        var actual = PartFrom(id).Size;
        var size = Case(id).GetProperty("expected").GetProperty("size");
        const decimal tolerance = 0.00000000000000000001m;
        Assert.InRange(Math.Abs(actual.X - size.GetProperty("x").GetDecimal()), 0, tolerance);
        Assert.InRange(Math.Abs(actual.Y - size.GetProperty("y").GetDecimal()), 0, tolerance);
        Assert.InRange(Math.Abs(actual.Z - size.GetProperty("z").GetDecimal()), 0, tolerance);
    }

    [Fact]
    public void CR36_AC2_FloorCheckMatchesTheGoldenCase()
    {
        var golden = Case("PE-GC-64");
        var stile = PartFrom(golden.GetProperty("sameTurnedPartAs").GetString()!);
        foreach (var check in golden.GetProperty("expected").GetProperty("floorCheck").EnumerateArray())
        {
            var part = stile with { Min = stile.Min with { Y = check.GetProperty("minY").GetDecimal() } };
            var problems = PlanResultChecker.Check(ResultFor(part));
            if (check.GetProperty("passes").GetBoolean())
            {
                Assert.Empty(problems);
            }
            else
            {
                var problem = Assert.Single(problems);
                Assert.Equal(CheckRule.AboveFloor, problem.Rule);
                if (check.GetProperty("namesPart").GetBoolean())
                {
                    Assert.Contains(part.Id, problem.Message);
                }
            }
        }
    }

    [Fact]
    public void CR36_AC3_AWidthTurnAllowsClipsAndRejectsHolesAndSlots()
    {
        var stile = PartFrom("PE-GC-63");
        Assert.Empty(PlanResultChecker.Check(ResultFor(stile with { Cuts = [new Clip(ClipCorner.UMinVMin, 0.5m, 1m)] })));
        foreach (var cut in new Cut[] { new Hole(0.75m, 2m, 0.5m), new Slot(SlotEdge.VMin, 0.75m, 0.5m, 2m) })
        {
            var problem = Assert.Single(PlanResultChecker.Check(ResultFor(stile with { Cuts = [cut] })));
            Assert.Equal(CheckRule.CutsWithinFace, problem.Rule);
            Assert.Contains(stile.Id, problem.Message);
        }
    }

    [Theory]
    [InlineData(Thickness)]
    [InlineData(Length)]
    [InlineData(Width)]
    public void CR36_ContainerHintsRequireAnUnturnedPart(PartDimension about)
    {
        var tote = SampleResults.Tote() with { Rotation = new(4m, 3m, about), Step = 1 };
        var problem = Assert.Single(PlanResultChecker.Check(ResultFor(tote)));
        Assert.Equal(CheckRule.ContainerHintsUpright, problem.Rule);
        Assert.Contains(tote.Id, problem.Message);
    }

    public static Part PartFrom(string id)
    {
        var golden = Case(id);
        var blank = golden.GetProperty("part");
        var axes = new PartDimension[3];
        axes[(int)Enum.Parse<Axis>(blank.GetProperty("lengthAxis").GetString()!)] = Length;
        axes[(int)Enum.Parse<Axis>(blank.GetProperty("widthAxis").GetString()!)] = Width;
        axes[(int)Enum.Parse<Axis>(blank.GetProperty("thicknessAxis").GetString()!)] = Thickness;
        var turn = golden.GetProperty("turn");
        return SampleResults.Lumber(id, id, blank.GetProperty("length").GetDecimal(),
            new Orientation(axes[0], axes[1], axes[2]), default, step: 1,
            width: blank.GetProperty("width").GetDecimal()) with
        {
            Thickness = blank.GetProperty("thickness").GetDecimal(),
            Rotation = new(turn.GetProperty("run").GetDecimal(), turn.GetProperty("rise").GetDecimal(),
                Enum.Parse<PartDimension>(turn.GetProperty("about").GetString()!, ignoreCase: true)),
        };
    }

    public static PlanResult ResultFor(params Part[] parts) => new()
    {
        Parts = parts,
        Steps = [new() { Number = 1, TitleKey = "place", Title = "Place parts", PartNumbers = [.. parts.Select(p => p.PartNumber)] }],
    };

    private static JsonElement Case(string id) => GoldenCases.Load("EP-Plan-Engine")
        .GetProperty("turns").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);
}

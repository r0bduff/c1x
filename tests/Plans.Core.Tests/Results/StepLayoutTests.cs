using Plans.Core.Results;

namespace Plans.Core.Tests.Results;

/// <summary>CR-40: the shared step check on a step's layout.</summary>
public class StepLayoutTests
{
    private static Part Piece(string id) => new()
    {
        Id = id, PartNumber = "S-01", Name = "Side", Role = PartRole.Cut, Stock = "1x12", Length = 24, Width = 11.25m,
        Thickness = 0.75m, Min = new Vec3(0, 0, 0), Orientation = new(PartDimension.Length, PartDimension.Thickness, PartDimension.Width),
        Appearance = Appearance.Lumber, Assemble = AssembleStyle.Drop, Step = 1,
    };

    private static IEnumerable<string> Problems(params Part[] layout) => PlanResultChecker.Check(new PlanResult
    {
        Steps =
        [
            new AssemblyStep { Number = 1, TitleKey = "k", Title = "Cut" },
            new AssemblyStep { Number = 2, TitleKey = "k", Title = "Cut", Layout = layout },
        ],
    }).Select(p => p.Message);

    [Fact]
    public void CR40_AC3_AnEmptyLayoutFailsNamingTheStep() =>
        Assert.Equal("Step 2: layout is empty.", Assert.Single(Problems()));

    [Fact]
    public void CR40_AC3_ARepeatedIdFailsNamingTheStep() =>
        Assert.Equal("Step 2: layout repeats part id 'a'.", Assert.Single(Problems(Piece("a"), Piece("a"))));

    [Fact]
    public void CR40_AC3_DistinctIdsPass() => Assert.Empty(Problems(Piece("a"), Piece("b")));
}

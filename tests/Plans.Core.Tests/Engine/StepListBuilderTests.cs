using Plans.Core.Engine;
using Plans.Core.Results;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Plan-Engine/CR-44: the shared step numbering and hardware totals.</summary>
public class StepListBuilderTests
{
    private static Part Board(string id, int? step = 0) => new()
    {
        Id = id, PartNumber = id.ToUpperInvariant(), Name = id, Role = PartRole.Cut, Stock = "2x4",
        Length = 12, Width = 3.5m, Thickness = 1.5m, Min = new(0, 0, 0),
        Orientation = new(PartDimension.Length, PartDimension.Thickness, PartDimension.Width),
        Appearance = Appearance.Lumber, Assemble = AssembleStyle.Drop, Step = step,
    };

    private static StepDef Step(string title, string adds) => new("Build", title, $"{title}.") { Adds = p => p.Id == adds };

    private static readonly HardwareItem Screw = new("screw", "Screw", 0, HardwareUnit.Each);

    [Fact]
    public void CR44_AC2_AStepThatDoesNotApplyIsLeftOutAndTheRestNumberFromOne()
    {
        var (steps, parts, _) = StepListBuilder.Build(
            [Board("a"), Board("c"), Board("soil", step: null)],
            [Step("First", "a"), Step("Second", "b") with { When = false }, Step("Third", "c")]);

        Assert.Equal([(1, "First"), (2, "Third")], steps.Select(s => (s.Number, s.Title)));
        Assert.Equal([("a", 1), ("c", 2), ("soil", (int?)null)], parts.Select(p => (p.Id, p.Step)));
        Assert.Equal(["C"], steps[1].PartNumbers);
    }

    [Fact]
    public void CR44_AC3_TheHardwareTotalIsWhatTheStepsCount()
    {
        var (steps, _, hardware) = StepListBuilder.Build(
            [],
            [
                new("Build", "First", "First.") { Hardware = [("screw", 4)] },
                new("Build", "Second", "Second.") { Uses = ["glue"], Hardware = [("screw", 6), ("nail", 0)] },
            ],
            Screw, new("glue", "Glue", 1, HardwareUnit.Each), new("nail", "Nail", 0, HardwareUnit.Each));

        Assert.Equal([("screw", 10), ("glue", 1)], hardware.Select(h => (h.Code, h.Quantity)));
        Assert.Equal(["glue", "screw"], steps[1].HardwareCodes);
        Assert.Equal([KeyValuePair.Create("screw", 6)], steps[1].HardwareCounts);
    }

    [Fact]
    public void CR44_Req2_APartNoStepAddsOrAnUnlistedCountIsAPlanBug()
    {
        Assert.Throws<InvalidOperationException>(() => StepListBuilder.Build([Board("a")], [Step("First", "b")]));
        Assert.Throws<InvalidOperationException>(() =>
            StepListBuilder.Build([], [new("Build", "First", "First.") { Hardware = [("screw", 1)] }]));
    }
}

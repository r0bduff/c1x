using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.ToteWall;
using Plans.Core.Results;

namespace Plans.Core.Tests.ToteWall;

/// <summary>TW-D40 and PE-D40: version 2's steps, one job each, their words and pictures right at every size.</summary>
public class ToteWallPictureStepsTests
{
    private static ConfigureResult Configure(params (string Key, string Value)[] inputs) =>
        new PlanEngine(new PlanCatalog([new ToteWallV1(), new ToteWallV2()]), ToteWallTestKit.ReferenceData())
            .Configure(ToteWallV1.Id, null, new RawInputs { Values = inputs.ToDictionary(i => i.Key, i => i.Value) });

    private static ConfigureResult Size(int bays, int rows, bool wall = false, bool rip = true, bool treated = true, params (string, string)[] more) =>
        Configure([("bays", $"{bays}"), ("rows", $"{rows}"), ("mounting", wall ? "wall" : "freestanding"),
            ("ripRails", rip ? "true" : "false"), ("treatedBottom", treated ? "true" : "false"), .. more]);

    private static AssemblyStep Step(ConfigureResult build, string key) => build.Result!.Steps.Single(s => s.TitleKey == key);

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(true, true, true)]
    public void EveryStepReadsAndDrawsRightAtEverySize(bool wall, bool rip, bool treated)
    {
        (string, string)[][] totes =
        [
            [], [("gap", "3"), ("tote", "hdx-27")],
            [("tote", "custom"), ("customRimWidth", "16"), ("customDepth", "24"), ("customHeight", "12"), ("customLipHeight", "9")],
        ];
        var built = 0;
        foreach (var tote in totes)
            for (var bays = 1; bays <= 8; bays++)
                for (var rows = 1; rows <= 6; rows++)
                {
                    var build = Size(bays, rows, wall, rip, treated, tote);
                    if (build.Result is not { } result)
                        continue;   // too wide for its boards
                    built++;
                    Assert.Empty(PlanResultChecker.Check(result, build.Reference, build.Plan));

                    // Whatever is on the page at the end of the last step is the whole build, where it belongs.
                    Assert.Empty(result.Steps[^1].Picture!.Moves);
                    Assert.All(result.Parts, p => Assert.NotNull(p.Step));
                    Assert.DoesNotContain(result.Steps, s => $"{s.Title} {s.Caption}".Contains(" 1 bays", StringComparison.Ordinal)
                        || $"{s.Title} {s.Caption}".Contains(" 1 rails", StringComparison.Ordinal));
                }

        Assert.InRange(built, 100, 144);
    }

    [Fact]
    public void ItIsTheSameRackAsVersionOne()
    {
        var one = ToteWallTestKit.Configure(new Dictionary<string, string>()).Result!;
        var two = Configure().Result!;

        static object Built(Part p) => (p.Id, p.PartNumber, p.Letter, p.Length, p.Width, p.Thickness, p.Min);
        Assert.Equal(one.Parts.OrderBy(p => p.Id).Select(Built), two.Parts.OrderBy(p => p.Id).Select(Built));
        Assert.Equal(one.Hardware, two.Hardware);
    }

    [Fact]
    public void TheDefaultBuildHasEighteenSteps()
    {
        var build = Configure();

        Assert.Equal(
            ["check-tote", "rip-rails", "cut-uprights", "cut-stringers-and-rails", "mark-rail-heights", "transfer-marks",
                "lay-out-back-frame", "screw-in-uprights", "build-front-frame", "stand-frames", "fit-first-rails", "test-fit-tote",
                "fit-rest-of-rails", "mark-braces", "cut-braces", "screw-braces", "square-and-level", "load-totes"],
            build.Result!.Steps.Select(s => s.TitleKey));
        Assert.Equal(["14 3/8\"", "30 3/8\"", "46 3/8\"", "62 3/8\"", "78 3/8\""], Step(build, "mark-rail-heights").Lines);
        Assert.Equal(["bays 1 to 3 (E)", "bays 4 and 5 (F)"], Step(Size(5, 6), "cut-braces").Lines);
        Assert.Equal("Fit the rails", Step(Size(1, 1), "fit-first-rails").Title);
    }

    [Fact]
    public void APlanNotBoughtYetGetsNoCuttingPicturesAndNoWords()
    {
        var steps = LockedPreview.Of(Configure().Result!).Steps;
        Assert.All(steps.Where(s => s.TitleKey.StartsWith("cut-", StringComparison.Ordinal)), s => Assert.Null(s.Picture));
        Assert.All(steps, s => Assert.Empty(s.Lines));
    }

    [Fact]
    public void TheFramesAreBuiltLyingOnTheFloorOneOnTopOfTheOther()
    {
        var build = Configure();
        var moves = Step(build, "build-front-frame").Picture!.Moves;

        // After the quarter turn a frame's depth is its height off the floor.
        Assert.Equal([1.75m, 5.375m], moves.Select(m => m.Shift.Y));
        Assert.All(moves, m => Assert.Equal((Axis.X, -90m), (m.Turn!.About, m.Turn.Degrees)));
        Assert.Empty(Step(build, "stand-frames").Picture!.Moves);
    }
}

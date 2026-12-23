using Plans.Core.Results;
using Plans.Core.Tests.ColdFrame;
using Plans.Core.Tests.FileCabinetWorkbench;
using static Plans.Core.Tests.Results.SampleResults;

namespace Plans.Core.Tests.Results;

/// <summary>EP-Plan-Engine/CR-43: the one check that no two cut parts take up the same space.</summary>
public class OverlapTests
{
    // CR-42's list of plans, because its own test fails when a released plan is missing from it.
    [Theory]
    [MemberData(nameof(ReleasedPlansTests.GoldenCaseIds), MemberType = typeof(ReleasedPlansTests))]
    public void CR43_AC1_EveryOkGoldenCaseOfEveryPlanPasses(string version, string caseId)
    {
        var configured = ReleasedPlansTests.Configured(version, caseId);
        if (configured.Result is not { } result)
            return; // a case meant not to build; CR-42's recordings hold every case's outcome

        Assert.Empty(PlanResultChecker.Check(
            result, configured.Reference, configured.Plan,
            version == "cold-frame@1" ? ColdFrameTestKit.MeantToOverlap : null));
    }

    private static IReadOnlyList<string> Overlaps(params Part[] parts) =>
    [
        .. PlanResultChecker.Check(new PlanResult { Parts = parts, Hardware = [], Steps = [], Summary = [] })
            .Where(p => p.Rule == CheckRule.Overlap).Select(p => p.Message),
    ];

    private static Part Box(string id, decimal x) => Lumber(id, "S-01", 10m, AlongX_FlatOnFloor, new Vec3(x, 0m, 0m), 1);

    [Theory]
    [InlineData("10", false)]      // touching on a face
    [InlineData("9.9995", false)]  // within 0.001"
    [InlineData("9.9375", true)]   // pushed 1/16" together
    public void CR43_AC2_BoxesMayTouchButNotOverlap(string x, bool overlaps)
    {
        var problems = Overlaps(Box("left", 0m), Box("right", decimal.Parse(x, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal(overlaps ? ["Parts 'left' and 'right' overlap."] : [], problems);
    }

    [Fact]
    public void CR43_AC3_TurnedPartsAreComparedTurned()
    {
        // Two 10 × 2 boards at a 3-4-5 slope; (-3, 4) is square to their length.
        var first = Brace();
        Part Second(decimal away) => first with
        {
            Id = "brace-2",
            Min = first.Min with { X = first.Min.X - 0.6m * away, Y = first.Min.Y + 0.8m * away },
        };

        // 2.5 apart across a 2 wide board: the outer boxes still overlap, the shapes don't.
        var clear = Second(2.5m);
        Assert.True(clear.Min.Y < first.Min.Y + first.Size.Y && first.Min.X < clear.Min.X + clear.Size.X);
        Assert.Empty(Overlaps(first, clear));
        Assert.Single(Overlaps(first, Second(1.5m)));
    }

    [Fact]
    public void CR43_AC4_MiteredPartsMeetAtACornerAndWithoutTheMitersDont()
    {
        var parts = FileCabinetWorkbenchTestKit.Configured("FC-GC-01").Result!.Parts;
        var front = parts.First(p => p.Id.StartsWith("u1-trim-front", StringComparison.Ordinal));
        var side = parts.Single(p => p.Id == "u1-trim-left");

        Assert.Empty(Overlaps(front, side));
        var square = Assert.Single(Overlaps(front with { Cuts = [] }, side with { Cuts = [] }));
        Assert.Contains($"'{front.Id}' and '{side.Id}'", square);
    }

    [Fact]
    public void CR43_Req2_ClippedCornersAreLeftOut()
    {
        // A block in the corner a 3 × 3 clip takes off a 10 × 3.5 board is clear of it.
        var board = Box("board", 0m) with { Cuts = [new Clip(ClipCorner.UMinVMin, 3m, 3m)] };
        var block = Box("block", 0m) with { Length = 1m, Width = 1m };

        Assert.Empty(Overlaps(board, block));
        Assert.Single(Overlaps(board with { Cuts = [] }, block));
    }

    [Fact]
    public void CR43_VerifiedWhen2_AColdFrameBoardMovedIntoItsNeighbourIsNamed()
    {
        var configured = ColdFrameTestKit.Configured("FR-GC-01");
        var moved = configured.Result!.WithPart("back-2-1", p => p with { Min = p.Min with { Y = p.Min.Y - 0.25m } });

        var problem = Assert.Single(PlanResultChecker.Check(
            moved, configured.Reference, configured.Plan, ColdFrameTestKit.MeantToOverlap));

        Assert.Equal((CheckRule.Overlap, "Parts 'back-1-1' and 'back-2-1' overlap."), (problem.Rule, problem.Message));
    }
}

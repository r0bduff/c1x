using System.Text.Json;
using Plans.Core.Plans.ToteWall;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;

namespace Plans.Core.Tests.ToteWall;

/// <summary>EP-Tote-Wall/CR-09: the build in about fifteen steps in five phases, one action each, with the words a builder reads.</summary>
public class ToteWallStepsTests
{
    private static PlanResult Build(string caseId) =>
        ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(caseId))).Result!;

    private static JsonElement Expected(string caseId) => ToteWallTestKit.Case(caseId).GetProperty("expected");

    private static string[] Titles(PlanResult result) => [.. result.Steps.Select(s => s.Title)];

    private static string[] IdsIn(PlanResult result, int step) =>
        [.. result.Parts.Where(p => p.Step == step).Select(p => p.Id).Order(StringComparer.Ordinal)];

    private static AssemblyStep Step(PlanResult result, string titleKey) => result.Steps.Single(s => s.TitleKey == titleKey);

    public static TheoryData<string> OkCases()
    {
        var data = new TheoryData<string>();
        foreach (var golden in ToteWallTestKit.Cases().Where(c => c.GetProperty("expected").GetProperty("outcome").GetString() == "ok"
                     && !c.GetProperty("expected").TryGetProperty("sameOutputAs", out _)))
            data.Add(golden.GetProperty("id").GetString()!);
        return data;
    }

    [Fact]
    public void CR09_AC1_TheDefaultBuildHasTheFifteenStepsInFivePhasesInOrder()
    {
        var configured = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")));
        var result = configured.Result!;
        var expected = Expected("TW-GC-01");

        Assert.Equal(expected.GetProperty("steps").EnumerateArray().Select(s => s.GetString()), Titles(result));
        Assert.Equal(
            ["Cut", "Cut", "Cut", "Cut", "Cut", "Frames", "Frames", "Frames", "Rails", "Rails", "Rails", "Rails", "Brace", "Totes", "Totes"],
            result.Steps.Select(s => s.Phase));
        Assert.Empty(PlanResultChecker.Check(result, configured.Reference));

        // Requirement 6: the golden case carries each step's words, and they are what the plan writes.
        var details = expected.GetProperty("stepDetails").EnumerateArray().ToList();
        Assert.Equal(result.Steps.Count, details.Count);
        foreach (var (step, detail) in result.Steps.Zip(details))
        {
            string? Text(string name) => detail.TryGetProperty(name, out var v) ? v.GetString() : null;
            Assert.Equal((Text("phase"), Text("caption"), Text("check"), Text("caution")), (step.Phase, step.Caption, step.Check, step.Caution));
            Assert.Equal(detail.TryGetProperty("people", out var people) ? people.GetInt32() : 1, step.People);
        }
    }

    [Fact]
    public void CR09_AC2_TheFirstRailsTheFirstToteTheRestOfTheRailsAndTheRestOfTheTotesAreSeparateSteps()
    {
        var result = Build("TW-GC-01");

        Assert.Equal(["rail-b1-r1-L", "rail-b1-r1-R"], IdsIn(result, 10));
        Assert.Equal(["tote-b1-r1"], IdsIn(result, 11));
        Assert.Equal(38, IdsIn(result, 12).Length);
        Assert.All(IdsIn(result, 12), id => Assert.StartsWith("rail-", id));
        Assert.DoesNotContain("rail-b1-r1-L", IdsIn(result, 12));
        Assert.Equal(19, IdsIn(result, 15).Length);
        Assert.All(IdsIn(result, 15), id => Assert.StartsWith("tote-", id));
        Assert.DoesNotContain("tote-b1-r1", IdsIn(result, 15));
    }

    [Fact]
    public void CR09_AC3_TheCutCaptionsCarryTheBuildsOwnNumbers()
    {
        var steps = Build("TW-GC-01").Steps;

        Assert.Equal("Set a stop block at 81 1/2\" and cut all 10 uprights (A) to match.", steps[2].Caption);
        Assert.Contains("14 3/8\", 30 3/8\", 46 3/8\", 62 3/8\", 78 3/8\"", steps[4].Caption);
    }

    [Fact]
    public void CR09_AC4_WithRippingOffThereIsNoRipStepAndTheStepsRunWithoutAGap()
    {
        var result = Build("TW-GC-11");

        Assert.DoesNotContain(result.Steps, s => s.Title == "Rip the rail stock");
        Assert.Equal(Enumerable.Range(1, 14), result.Steps.Select(s => s.Number));
        Assert.Equal(
            "Screw a rail (B) on edge to the inside face of each upright in bay 1, its top on your mark.",
            Step(result, "fit-first-rails").Caption);
    }

    [Fact]
    public void CR09_AC5_WallMountedHasTheAnchorStepInPlaceOfTheBraceWithTheWallScrewCount()
    {
        var result = Build("TW-GC-13");
        var step = result.Steps.Single(s => s.Number == 13);

        Assert.Equal(("Attach the rack to the wall", "Anchor"), (step.Title, step.Phase));
        Assert.Empty(step.PartNumbers);
        Assert.Empty(IdsIn(result, 13));
        var screws = Expected("TW-GC-13").GetProperty("hardware").GetProperty("wall-screw").GetInt32();
        Assert.Contains($", {screws} in all.", step.Caption);
        Assert.DoesNotContain(result.Steps, s => s.Title == "Brace the back");
    }

    [Fact]
    public void CR09_AC6_AOneByOneRackHasNoStepForTheRestOfTheRailsOrTheTotes()
    {
        var result = Build("TW-GC-02");

        Assert.DoesNotContain(result.Steps, s => s.Title is "Fit the rest of the rails" or "Load the totes");
        Assert.Equal(Enumerable.Range(1, 13), result.Steps.Select(s => s.Number));
        Assert.Empty(PlanResultChecker.Check(result));
    }

    [Fact]
    public void CR09_AC7_WithTreatedBottomsOffTheCutCaptionNamesOnlyStringers()
    {
        var caption = Step(Build("TW-GC-12"), "cut-stringers-and-rails").Caption!;

        Assert.Equal("Cut 4 stringers (C) at 91 1/2\", then 40 rails (B) at 30\" on a stop block.", caption);
        Assert.DoesNotContain("treated", caption);
        Assert.DoesNotContain("(D)", caption);
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void CR09_AC8_EveryCaseHasItsStepTitlesItsHardwareAndPassesTheChecks(string caseId)
    {
        var configured = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(caseId)));
        var result = configured.Result!;
        var expected = Expected(caseId);

        Assert.Equal(expected.GetProperty("steps").EnumerateArray().Select(s => s.GetString()), Titles(result));
        var hardware = expected.GetProperty("hardware").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32());
        Assert.Equal(hardware.OrderBy(p => p.Key), result.Hardware.ToDictionary(h => h.Code, h => h.Quantity).OrderBy(p => p.Key));
        Assert.Empty(PlanResultChecker.Check(result, configured.Reference));
    }

    [Fact]
    public void CR09_AC9_OnlyATopRailAboveReachGetsTheStepStoolCaution()
    {
        Assert.Null(Step(Build("TW-GC-03"), "load-totes").Caution);
        Assert.Equal(
            "The top row is above easy reach. Keep light things up there and use a step stool.",
            Step(Build("TW-GC-01"), "load-totes").Caution);
    }

    [Fact]
    public void CR09_Req5_BracesOfTwoLengthsAreEachNamedWithTheirLetter()
    {
        var caption = Step(Build("TW-GC-09"), "brace-back").Caption!;

        Assert.Equal(
            "Cut each brace at 119 3/8\" (E) and 107 15/16\" (F), both ends plumb, then screw each to every upright it crosses.",
            caption);
    }

    [Fact]
    public void CR09_Req1_OnlyStandingTheFramesNeedsTwoPeopleAndFourStepsCarryACheck()
    {
        var steps = Build("TW-GC-01").Steps;

        Assert.Equal(["stand-frames"], steps.Where(s => s.People == 2).Select(s => s.TitleKey));
        Assert.Equal(
            ["check-tote", "mark-rail-heights", "screw-in-uprights", "test-fit-tote"],
            steps.Where(s => s.Check is not null).Select(s => s.TitleKey));
    }
}

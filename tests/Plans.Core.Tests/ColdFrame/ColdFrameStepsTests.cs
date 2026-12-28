using System.Text.RegularExpressions;
using Plans.Core.Engine;
using Plans.Core.Plans.ColdFrame;
using Plans.Core.Results;
using static Plans.Core.Tests.ColdFrame.ColdFrameTestKit;

namespace Plans.Core.Tests.ColdFrame;

/// <summary>EP-Cold-Frame/ST-02. AC8's plan detail is in <c>ColdFrameApiTests</c>.</summary>
public class ColdFrameStepsTests
{
    public static TheoryData<string> BuildableCases => ColdFrameTests.BuildableCases;

    private static PlanResult Result(string id) => Configured(id).Result!;

    private static AssemblyStep Step(PlanResult result, string title) => result.Steps.Single(s => s.Title == title);

    /// <summary>Every input combination that builds.</summary>
    private static IEnumerable<ConfigureResult> EveryBuild() =>
        from lids in new[] { "1", "2", "3" }
        from panel in new[] { "6", "8" }
        from rise in new[] { "1", "2", "3" }
        let built = Configure(new Dictionary<string, string> { ["lids"] = lids, ["panel"] = panel, ["rise"] = rise })
        where built.Result is not null
        select built;

    private static IEnumerable<string> Words(PlanResult result) =>
        result.Steps.SelectMany(s => new[] { s.Caption, s.Check, s.Caution }).OfType<string>();

    [Fact]
    public void ST02_AC1_TheDefaultBuildsTwentyStepsHaveTheirPhasesAndPeopleAndPassTheStepCheck()
    {
        var configured = Configured("FR-GC-01");
        var steps = configured.Result!.Steps;

        Assert.Equal(Expected("FR-GC-01").GetProperty("checks").GetProperty("stepTitles").EnumerateArray().Select(t => t.GetString()),
            steps.Select(s => s.Title));
        Assert.Equal(
            ["Prepare", .. Enumerable.Repeat("Cut", 7), .. Enumerable.Repeat("Box", 7), .. Enumerable.Repeat("Lids", 4), "Finish"],
            steps.Select(s => s.Phase!));
        Assert.All(steps, s => Assert.Equal(s.Number is 11 or 14 or 19 ? 2 : 1, s.People));
        Assert.Contains("to the ends of 3 stiles (P)", steps[15].Caption);
        Assert.Equal(["K-02"], steps[19].PartNumbers);
        Assert.Contains("soil", steps[19].WorksOn);
        Assert.All(EveryBuild(), built =>
            Assert.Empty(PlanResultChecker.Check(
                built.Result!, built.Reference, new ColdFrameV1().Identity, ColdFrameTestKit.MeantToOverlap)));
    }

    [Fact]
    public void ST02_AC2_AOneLidBuildHasEighteenStepsAndNamesNoJointPartOrRafter()
    {
        var result = Result("FR-GC-02");

        Assert.Equal(18, result.Steps.Count);
        Assert.DoesNotContain(result.Steps, s => s.Title is "Cut the rafters" or "Fit the rafters");
        Assert.All(Words(result), text => Assert.DoesNotMatch(@"\b[CDM]\b[),]", text));
        Assert.Equal("The lid closes flat on the foam all round and opens freely.", Step(result, "Hang the lids").Check);
    }

    [Fact]
    public void ST02_AC3_TheDefaultBuildsPostCaption() =>
        Assert.Equal(
            "Cut 2 back corner posts (A) at 32 5/8\" and 2 front corner posts (B) at 22\" from 2x2. From 2x4, cut 1 back joint post (C) at 31 7/16\" and 1 front joint post (D) at 21\" to the long point, each with its top beveled 13.8 degrees (saw blade tilted, board flat).",
            Step(Result("FR-GC-01"), "Cut the posts").Caption);

    [Fact]
    public void ST02_AC4_OnlyTheTwelveFootBuildNamesTheSpliceAndShortBoards()
    {
        var spliced = Result("FR-GC-04");
        var walls = Step(spliced, "Cut the front and back boards").Caption!;

        Assert.Contains("joint post at 96 1/16\"", walls);
        Assert.Contains("11 short boards (L) at 48\"", walls);
        Assert.Contains("The boards stay full width, with no ripping.", walls);
        Assert.Contains("F, L)", Step(spliced, "Build the back wall").Caption);
        Assert.Contains("E, L) with the outer ends flush with the corner posts.", Step(spliced, "Build the front wall").Caption);
        Assert.All(Words(Result("FR-GC-01")), text => Assert.DoesNotMatch(@"\bL\b", text));
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST02_AC5_TheStepsHardwareAddsUpToTheGoldenLines(string id)
    {
        var result = Result(id);
        var lines = Expected(id).GetProperty("hardwareLines").EnumerateArray().Select(l => (
            l.GetProperty("code").GetString()!, l.GetProperty("qty").GetInt32(), l.GetProperty("unit").GetString()!)).ToList();

        Assert.Equal(lines, result.Hardware.Select(h => (h.Code, h.Quantity, h.Unit == HardwareUnit.Feet ? "ft" : "each")));
        Assert.Equal(
            lines.Select(l => (l.Item1, l.Item2)).Order(),
            result.Steps.SelectMany(s => s.HardwareCounts).GroupBy(h => h.Key).Select(h => (h.Key, h.Sum(x => x.Value))).Order());
        Assert.All(result.Steps, s => Assert.Equal(s.HardwareCounts.Keys.Order(), s.HardwareCodes.Order()));
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void CR01_AC2_TheFoamLineIsTheGoldenOneAndStep15SaysTheSameTotal(string id)
    {
        var result = Result(id);
        var feet = Expected(id).GetProperty("hardwareLines").EnumerateArray()
            .Single(l => l.GetProperty("code").GetString() == "foam-weatherstrip").GetProperty("qty").GetInt32();
        var rafters = Expected(id).GetProperty("summary").GetProperty("lidCount").GetInt32() > 1;
        var caption = Step(result, "Seal the top edges").Caption!;

        Assert.Equal(feet, result.Hardware.Single(h => h.Code == "foam-weatherstrip").Quantity);
        Assert.Contains($"about {feet} ft in all", caption);
        Assert.Equal(rafters, caption.Contains("and on each rafter, two strips,"));
    }

    [Fact]
    public void CR01_AC3_TheHoldsFactSaysSoil() =>
        Assert.Equal("24.1 cu ft of soil", Result("FR-GC-01").Glance.Single(f => f.Key == "holds").Value);

    [Fact]
    public void ST02_Req3_TheShoppingListCallsOutTheLidHinges()
    {
        var shopping = Configured("FR-GC-01").Shopping;
        Assert.NotNull(shopping);
        var hinges = shopping.Groups.SelectMany(g => g.Lines).Single(l => l.Id == "strap-hinge");

        Assert.Equal(("The lid hinges", 4), (hinges.Use, hinges.Quantity));
    }

    [Fact]
    public void ST02_AC6_EveryStepHasItsView()
    {
        var own = new Dictionary<int, Vec3>
        {
            [9] = new(0.35m, 0.45m, 1), [13] = new(1, 0.15m, 0.1m), [19] = new(-0.3m, 0.7m, -1), [20] = new(0.3m, 0.25m, 1),
        };

        Assert.All(Result("FR-GC-01").Steps, s =>
            Assert.Equal(own.GetValueOrDefault(s.Number, new(0.75m, 0.55m, 1)), s.View));
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST02_AC7_TheWordsArePlainAndComplete(string id)
    {
        var result = Result(id);

        Assert.All(Words(result), text =>
        {
            Assert.DoesNotContain("[", text);
            Assert.DoesNotContain("{", text);
            Assert.All(text, c => Assert.InRange(c, ' ', '~'));
            Assert.DoesNotContain("repeat for the rest", text, StringComparison.OrdinalIgnoreCase);
        });
        Assert.All(result.Steps.SelectMany(s => new[] { s.Check, s.Caution }).OfType<string>(),
            text => Assert.InRange(Regex.Matches(text, @"[.!?](\s|$)").Count, 1, 2));
    }

    [Fact]
    public void ST02_AC8_AssemblyCoversEveryLetterOfTheTwelveFootBuildOnce()
    {
        var result = Result("FR-GC-04");

        Assert.Equal(
            Expected("FR-GC-04").GetProperty("cutList").EnumerateArray().Select(p => p.GetProperty("letter").GetString()!).Order(),
            result.Assembly.SelectMany(a => a.Letters).Order());
    }

    [Fact]
    public void ST02_AC9_TheFreeSampleStepReadsTheSameForEveryBuild() =>
        Assert.Single(EveryBuild().Select(b => Step(b.Result!, "Fasten the roof panels").Caption).Distinct());

    [Fact]
    public void ST02_AC10_OneBoardAboveTheFrontCutsATaperedPairAndNoOffcut()
    {
        var caption = Step(Result("FR-GC-03"), "Cut the side boards").Caption!;

        Assert.Contains("Cut the tapered pair (H) from the cut list", caption);
        Assert.DoesNotContain("offcut", caption);
    }
}

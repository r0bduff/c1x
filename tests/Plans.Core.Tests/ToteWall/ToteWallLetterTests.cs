using Plans.Core.Plans.ToteWall;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;

namespace Plans.Core.Tests.ToteWall;

/// <summary>EP-Tote-Wall/CR-10: every cut part has the builder's letter, totes none.</summary>
public class ToteWallLetterTests
{
    private static PlanResult Build(string caseId) =>
        ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(caseId))).Result!;

    private static string[] LettersOf(PlanResult result, string partNumber) =>
        [.. result.Parts.Where(p => p.PartNumber == partNumber).Select(p => p.Letter ?? "(none)").Distinct()];

    [Fact]
    public void CR10_AC1_TheDefaultBuildLettersUprightsRailsStringersAndBracesAndTotesHaveNone()
    {
        var result = Build("TW-GC-01");

        Assert.Equal(["A"], LettersOf(result, "U-01"));
        Assert.Equal(["B"], LettersOf(result, "R-01"));
        Assert.Equal(["C"], LettersOf(result, "S-01"));
        Assert.Equal(["D"], LettersOf(result, "S-02"));
        Assert.Equal(["E"], LettersOf(result, "X-01"));
        Assert.All(result.Parts.Where(p => p.Role == PartRole.Reference), p => Assert.Null(p.Letter));
    }

    [Fact]
    public void CR10_AC2_WithRippingOffEveryRailIsR02AndStillB()
    {
        var parts = Build("TW-GC-11").Parts;

        Assert.DoesNotContain(parts, p => p.PartNumber == "R-01");
        var rails = parts.Where(p => p.PartNumber == "R-02").ToList();
        Assert.NotEmpty(rails);
        Assert.All(rails, p => Assert.Equal("B", p.Letter));
    }

    [Fact]
    public void CR10_AC3_WithTreatedBottomsOffNoPartIsDAndTheOthersKeepTheirLetters()
    {
        var result = Build("TW-GC-12");

        Assert.DoesNotContain(result.Parts, p => p.Letter == "D");
        Assert.Equal(["C"], LettersOf(result, "S-01"));
        Assert.Equal(["A"], LettersOf(result, "U-01"));
        Assert.Equal(["B"], LettersOf(result, "R-01"));
        Assert.Equal(["E"], LettersOf(result, "X-01"));
    }

    [Fact]
    public void CR10_AC4_BracesOfTwoLengthsAreEAndF()
    {
        var result = Build("TW-GC-09");

        Assert.Equal(["E"], LettersOf(result, "X-01"));
        Assert.Equal(["F"], LettersOf(result, "X-02"));
    }

    [Fact]
    public void CR10_AC5_EveryGoldenCasePassesTheSharedLetterCheck()
    {
        var builds = ToteWallTestKit.Cases()
            .Where(c => c.GetProperty("expected").GetProperty("outcome").GetString() == "ok")
            .Select(c => ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(c)).Result)
            .OfType<PlanResult>().ToList();

        Assert.NotEmpty(builds);
        Assert.Empty(LetterCheck.Problems(new ToteWallV1(), builds));
    }

    [Fact]
    public void CR10_Req1_EveryBraceNumberAnEightBayRackCanNeedHasALetter()
    {
        var letters = new ToteWallV1().PartLetters;
        var eightBays = ToteWallTestKit.Configure(
            new Dictionary<string, string> { ["bays"] = "8", ["gap"] = "1.5", ["tote"] = "greenmade-27" }).Result!;

        Assert.All(eightBays.Parts.Where(p => p.PartNumber.StartsWith("X-")), p => Assert.True(letters.ContainsKey(p.PartNumber)));
        Assert.Empty(LetterCheck.Problems(new ToteWallV1(), [eightBays]));
    }
}

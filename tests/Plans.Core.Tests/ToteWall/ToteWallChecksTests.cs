using Plans.Core.Engine;
using Plans.Core.Results;

namespace Plans.Core.Tests.ToteWall;

/// <summary>EP-Tote-Wall/CR-07: the tote wall reports its five checks every time.</summary>
public class ToteWallChecksTests
{
    private static readonly string[] FiveCodes =
        ["TOTES_SLIDE_OUT", "LID_ROOM", "REACH_HIGH", "TIP_RISK", "CEILING_EXCEEDED"];

    /// <summary>The golden cases that list their expected checks (TW-GC-01, 04, 13, 20, 21).</summary>
    public static TheoryData<string> CasesWithChecks()
    {
        var data = new TheoryData<string>();
        foreach (var id in IdsWithChecks())
            data.Add(id);
        return data;
    }

    private static List<string> IdsWithChecks() =>
        [.. ToteWallTestKit.Cases()
            .Where(c => c.GetProperty("expected").TryGetProperty("checks", out _))
            .Select(c => c.GetProperty("id").GetString()!)];

    private static ConfigureResult Configure(string caseId) =>
        ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(caseId)));

    [Fact]
    public void CR07_TheGoldenCasesWithChecksWereLoaded()
    {
        Assert.Equal(["TW-GC-01", "TW-GC-04", "TW-GC-13", "TW-GC-20", "TW-GC-21"], IdsWithChecks());
    }

    [Theory]
    [MemberData(nameof(CasesWithChecks))]
    public void CR07_AC1_AC2_AC4_TheChecksMatchTheGoldenCase(string id)
    {
        var expected = ToteWallTestKit.Case(id).GetProperty("expected").GetProperty("checks").EnumerateArray()
            .Select(c => (c.GetProperty("code").GetString()!, c.GetProperty("status").GetString()!,
                c.GetProperty("title").GetString()!, c.GetProperty("detail").GetString()!));

        var result = Configure(id);

        Assert.Equal(expected, result.Checks.Select(c => (c.Code, c.Status.ToString().ToLowerInvariant(), c.Title!, c.Detail!)));
    }

    [Fact]
    public void CR07_AC1_TheDefaultBuildListsFiveChecksInOrder_OnlyTheReachIsAWatchOut()
    {
        var result = Configure("TW-GC-01");

        Assert.Equal(FiveCodes, result.Checks.Select(c => c.Code));
        Assert.Equal([CheckStatus.Ok, CheckStatus.Ok, CheckStatus.Warn, CheckStatus.Ok, CheckStatus.Ok], result.Checks.Select(c => c.Status));
        Assert.Equal("No max height set", result.Checks[^1].Detail);
        Assert.All(result.Checks, c => Assert.Null(c.View));
    }

    [Fact]
    public void CR07_AC2_AWallMountedRackPassesTheTipCheckBecauseItIsAnchored()
    {
        var tip = Configure("TW-GC-13").Checks.Single(c => c.Code == "TIP_RISK");

        Assert.Equal(CheckStatus.Ok, tip.Status);
        Assert.Equal("Anchored to the wall", tip.Detail);
    }

    [Fact]
    public void CR07_AC3_TheFiveByFiveFreeStandingTallRackWarnsAboutTipping_AsValidationDoesToo()
    {
        var result = Configure("TW-GC-09");

        var tip = result.Checks.Single(c => c.Code == "TIP_RISK");
        Assert.Equal(CheckStatus.Warn, tip.Status);
        Assert.Contains(tip, result.Validation);
    }

    [Theory]
    [InlineData("TW-GC-20", ValidationSeverity.Warning, CheckStatus.Fail)]
    [InlineData("TW-GC-21", ValidationSeverity.Pass, CheckStatus.Ok)]
    [InlineData("TW-GC-04", ValidationSeverity.Warning, CheckStatus.Fail)]
    public void CR07_AC4_AnOverTheCeilingRackIsAWarningThatNeverBlocks(string id, ValidationSeverity severity, CheckStatus status)
    {
        var result = Configure(id);

        var ceiling = result.Checks.Single(c => c.Code == "CEILING_EXCEEDED");
        Assert.Equal((severity, status), (ceiling.Severity, ceiling.Status));
        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.NotNull(result.Result);
        Assert.DoesNotContain(result.Validation, m => m.Severity == ValidationSeverity.Error);
    }

    [Fact]
    public void CR07_AC5_ACustomToteWithATooNarrowRimReturnsThatOneFailAndNothingAfter()
    {
        // TW-GC-18: a custom tote whose rim sticks out too little to hang on the rails.
        var result = Configure("TW-GC-18");

        var only = Assert.Single(result.Checks);
        Assert.Equal(("TOTE_RIM_TOO_NARROW", CheckStatus.Fail), (only.Code, only.Status));
        Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);
    }
}

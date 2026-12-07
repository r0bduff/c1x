using Plans.Core.Results;
using Plans.Core.Rules;

namespace Plans.Core.Tests.Rules;

/// <summary>
/// EP-Plan-Engine/ST-06: the shared ceiling, reach and tip-over rules.
/// Codes and value keys are written out as literals here on purpose: they are a contract
/// with the front end, so a renamed constant must fail a test, not silently follow along.
/// </summary>
public class SharedRulesTests
{
    // ── AC1: ceiling ────────────────────────────────────────────────────────────

    [Fact]
    public void ST06_AC1_NoCeilingGivesNoMessage()
    {
        Assert.Null(SharedRules.CheckCeiling(76m, null, "ceilingHeight"));
    }

    [Fact]
    public void ST06_AC1_TallerThanCeilingIsAnErrorNamingBothHeights()
    {
        var message = SharedRules.CheckCeiling(76m, 72m, "ceilingHeight");

        Assert.NotNull(message);
        Assert.Equal(ValidationSeverity.Error, message.Severity);
        Assert.Equal("CEILING_EXCEEDED", message.Code);
        Assert.Equal("ceilingHeight", message.InputKey);
        Assert.Equal("76\" tall, but your ceiling is 72\": 4\" too tall.", message.Message);
        Assert.Equal(
            new Dictionary<string, decimal> { ["overallHeight"] = 76m, ["ceilingHeight"] = 72m },
            message.Values);
    }

    [Fact]
    public void ST06_AC1_ExactlyAtCeilingIsNotAViolation()
    {
        Assert.Null(SharedRules.CheckCeiling(76m, 76m, "ceilingHeight"));
    }

    [Fact]
    public void ST06_Req1_FormatsFractionsInTheMessage()
    {
        // TW-D9 default 5 × 5 height (84 1/2") under an 80 1/4" ceiling.
        var message = SharedRules.CheckCeiling(84.5m, 80.25m, "ceilingHeight");

        Assert.Equal("84 1/2\" tall, but your ceiling is 80 1/4\": 4 1/4\" too tall.", message!.Message);
    }

    [Fact]
    public void ST06_Req1_OverByLessThanASixteenthStillSaysSo()
    {
        // The difference rounds to 0" at display precision; "0\" too tall" would contradict the error.
        var message = SharedRules.CheckCeiling(72.01m, 72m, "ceilingHeight");

        Assert.Equal("72\" tall, but your ceiling is 72\": less than 1/16\" too tall.", message!.Message);
    }

    // ── AC2: reach ──────────────────────────────────────────────────────────────

    [Fact]
    public void ST06_AC2_AboveReachIsAWarningShowingTheHeight()
    {
        var message = SharedRules.CheckReach(74.375m, 72m, "Top row rail", "rows");

        Assert.NotNull(message);
        Assert.Equal(ValidationSeverity.Warning, message.Severity);
        Assert.Equal("REACH_HIGH", message.Code);
        Assert.Equal("rows", message.InputKey);
        Assert.Contains("74 3/8\"", message.Message);
        Assert.Equal(
            "Top row rail is at 74 3/8\", above 72\": lifting things down from there will be awkward.",
            message.Message);
        Assert.Equal(
            new Dictionary<string, decimal> { ["height"] = 74.375m, ["threshold"] = 72m },
            message.Values);
    }

    [Fact]
    public void ST06_AC2_ExactlyAtReachIsNotAViolation()
    {
        Assert.Null(SharedRules.CheckReach(72m, 72m, "Top row rail", "rows"));
    }

    // ── AC3: tip-over ───────────────────────────────────────────────────────────

    [Fact]
    public void ST06_AC3_TallShallowUnanchoredUnitIsATipRisk()
    {
        // 76 / 15 = 5.07 > 4
        var message = SharedRules.CheckTipOver(76m, 15m, 4m, isAnchored: false, "rows");

        Assert.NotNull(message);
        Assert.Equal(ValidationSeverity.Warning, message.Severity);
        Assert.Equal("TIP_RISK", message.Code);
        Assert.Equal("rows", message.InputKey);
        Assert.Equal("At 76\" tall on a 15\" deep base, anchor it to the wall.", message.Message);
        Assert.Equal(
            new Dictionary<string, decimal> { ["height"] = 76m, ["baseDepth"] = 15m, ["maxRatio"] = 4m },
            message.Values);
    }

    [Fact]
    public void ST06_AC3_AnchoredUnitIsNeverATipRisk()
    {
        Assert.Null(SharedRules.CheckTipOver(76m, 15m, 4m, isAnchored: true, "rows"));
    }

    [Fact]
    public void ST06_AC3_RatioExactlyAtMaxIsNotAViolation()
    {
        // 60 / 15 = 4 exactly
        Assert.Null(SharedRules.CheckTipOver(60m, 15m, 4m, isAnchored: false, "rows"));
    }

    [Theory]
    // TW-D14 (5): 5 × 6 (100 1/2 on a 30" base, ratio 3.35) warns; 5 × 5 (84 1/2, 2.82) doesn't.
    [InlineData(100.5, 30, 3, true)]
    [InlineData(84.5, 30, 3, false)]
    [InlineData(90, 30, 3, false)]           // exactly 3
    [InlineData(90.0625, 30, 3, true)]       // a sixteenth over
    // Shallow bases (< 1") take a different code path in the rule; same answers.
    [InlineData(2, 0.5, 4, false)]           // exactly 4
    [InlineData(2.0625, 0.5, 4, true)]
    public void ST06_Req3_ComparesRatioAgainstMax(double height, double baseDepth, double maxRatio, bool expectRisk)
    {
        // InlineData can't hold decimals; every value here is exact in binary.
        var message = SharedRules.CheckTipOver((decimal)height, (decimal)baseDepth, (decimal)maxRatio, false, "rows");

        Assert.Equal(expectRisk, message is not null);
    }

    // ── AC4: never throws; zero base depth ─────────────────────────────────────

    [Fact]
    public void ST06_AC4_ZeroBaseDepthIsATipRisk()
    {
        var message = SharedRules.CheckTipOver(76m, 0m, 4m, isAnchored: false, "rows");

        Assert.NotNull(message);
        Assert.Equal("TIP_RISK", message.Code);
        Assert.Equal("At 76\" tall on a 0\" deep base, anchor it to the wall.", message.Message);
    }

    [Fact]
    public void ST06_AC4_ZeroBaseDepthIsATipRiskWhateverTheHeight()
    {
        // Req 3 reads "(or baseDepth = 0)" with no condition on height, so even 0 / 0 warns.
        // Without its own guard this case would fall to 0 > 4 × 0, which is false.
        Assert.Equal("TIP_RISK", SharedRules.CheckTipOver(0m, 0m, 4m, isAnchored: false, "rows")!.Code);
    }

    [Fact]
    public void ST06_AC4_ZeroBaseDepthAnchoredIsFine()
    {
        Assert.Null(SharedRules.CheckTipOver(76m, 0m, 4m, isAnchored: true, "rows"));
    }

    public static TheoryData<decimal> Extremes => new()
    {
        0m, 0.0000000000000000000000000001m, 1m, 15m, 72m, 76m, 1_000_000m, decimal.MaxValue,
    };

    [Theory]
    [MemberData(nameof(Extremes))]
    public void ST06_AC4_NoRuleThrowsForNonNegativeInput(decimal value)
    {
        // Every argument position takes the value in turn, paired with ordinary and extreme partners.
        foreach (var other in new[] { 0m, 0.0000000000000000000000000001m, 15m, 76m, decimal.MaxValue })
        {
            SharedRules.CheckCeiling(value, other, "k");
            SharedRules.CheckCeiling(other, value, "k");
            SharedRules.CheckCeiling(value, null, null);
            SharedRules.CheckReach(value, other, "Top", "k");
            SharedRules.CheckReach(other, value, "Top", null);
            foreach (var anchored in new[] { false, true })
            {
                SharedRules.CheckTipOver(value, other, other, anchored, "k");
                SharedRules.CheckTipOver(other, value, other, anchored, "k");
                SharedRules.CheckTipOver(other, other, value, anchored, null);
            }
        }
    }

    [Fact]
    public void ST06_AC4_HugeHeightOnTinyBaseIsATipRiskNotAnOverflow()
    {
        // decimal.MaxValue / 1e-28 would overflow; the rule must still answer.
        var message = SharedRules.CheckTipOver(decimal.MaxValue, 0.0000000000000000000000000001m, 4m, false, "rows");

        Assert.Equal("TIP_RISK", message!.Code);
    }

    // ── Negative input (decided by the build agent; see Implementation notes) ──

    [Fact]
    public void ST06_Negative_NoRuleThrowsForNegativeInput()
    {
        var values = new[] { decimal.MinValue, -76m, -1m, 0m, 1m, 76m, decimal.MaxValue };
        foreach (var a in values)
        foreach (var b in values)
        foreach (var c in values)
        {
            SharedRules.CheckCeiling(a, b, "k");
            SharedRules.CheckReach(a, b, "Top", "k");
            SharedRules.CheckTipOver(a, b, c, false, "k");
        }
    }

    [Fact]
    public void ST06_Negative_NegativeBaseDepthIsTreatedLikeNoBase()
    {
        var message = SharedRules.CheckTipOver(76m, -15m, 4m, isAnchored: false, "rows");

        Assert.Equal("TIP_RISK", message!.Code);
    }

    [Fact]
    public void ST06_Negative_OtherwiseThePlainComparisonApplies()
    {
        Assert.Null(SharedRules.CheckCeiling(-5m, 72m, "k"));
        Assert.Equal("CEILING_EXCEEDED", SharedRules.CheckCeiling(5m, -72m, "k")!.Code);
        Assert.Null(SharedRules.CheckReach(-80m, 72m, "Top", "k"));
        Assert.Null(SharedRules.CheckTipOver(-76m, 15m, 4m, false, "k"));
    }

    [Fact]
    public void ST06_Negative_HugeOppositeSignsDoNotOverflowTheCeilingMessage()
    {
        // overallHeight − ceilingHeight would exceed decimal.MaxValue.
        var message = SharedRules.CheckCeiling(decimal.MaxValue, decimal.MinValue, "k");

        Assert.Equal("CEILING_EXCEEDED", message!.Code);
        // The true excess can't be held, so the message says "more than" rather than a wrong number (code review).
        Assert.EndsWith(": more than 79228162514264337593543950335\" too tall.", message.Message);
    }

    // ── Req 4: codes in one place ───────────────────────────────────────────────

    [Fact]
    public void ST06_Req4_CodesAreTheStableStrings()
    {
        Assert.Equal("CEILING_EXCEEDED", RuleCodes.CeilingExceeded);
        Assert.Equal("REACH_HIGH", RuleCodes.ReachHigh);
        Assert.Equal("TIP_RISK", RuleCodes.TipRisk);
    }

    [Fact]
    public void ST06_Req_InputKeyIsPassedThroughIncludingNull()
    {
        Assert.Null(SharedRules.CheckCeiling(76m, 72m, null)!.InputKey);
        Assert.Equal("anything", SharedRules.CheckReach(80m, 72m, "Top", "anything")!.InputKey);
    }
}

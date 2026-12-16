using Plans.Core.Results;
using Plans.Core.Rules;

namespace Plans.Core.Tests.Rules;

/// <summary>
/// EP-Plan-Engine/ST-06, as changed by CR-16: the shared size-limit, reach and tip-over rules, which
/// answer every time (a pass when all is well).
/// Codes and value keys are written out as literals here on purpose: they are a contract
/// with the front end, so a renamed constant must fail a test, not silently follow along.
/// </summary>
public class SharedRulesTests
{
    private static ValidationMessage Ceiling(decimal height, decimal? ceiling, string? inputKey = "ceilingHeight") =>
        SharedRules.CheckSizeLimit(height, ceiling, Axis.Y, "Max height", inputKey);

    private static void AssertPass(ValidationMessage message, string code)
    {
        Assert.Equal(ValidationSeverity.Pass, message.Severity);
        Assert.Equal(CheckStatus.Ok, message.Status);
        Assert.Equal(code, message.Code);
    }

    // ── CR-16 AC4 / AC5a: the size-limit rule ───────────────────────────────────

    [Fact]
    public void CR16_AC4_SizeLimitIsOkBelowTheLimitAndFailsAtOrOverItAsAWarning()
    {
        var checks = new[] { Ceiling(90m, 100m), Ceiling(99.75m, 100m), Ceiling(100m, 100m), Ceiling(100.25m, 100m), Ceiling(90m, null) };

        Assert.Equal([CheckStatus.Ok, CheckStatus.Ok, CheckStatus.Fail, CheckStatus.Fail, CheckStatus.Ok], checks.Select(c => c.Status));
        Assert.Equal(["10\" to spare", "1/4\" to spare", "Right at the limit", "1/4\" over", "No max height set"], checks.Select(c => c.Detail));
        Assert.Equal(
            [ValidationSeverity.Pass, ValidationSeverity.Pass, ValidationSeverity.Warning, ValidationSeverity.Warning, ValidationSeverity.Pass],
            checks.Select(c => c.Severity));
        Assert.All(checks, c => Assert.Equal("CEILING_EXCEEDED", c.Code));
        Assert.DoesNotContain(checks, c => c.Severity == ValidationSeverity.Error);
        Assert.Equal(
            ["Fits under your ceiling", "Fits under your ceiling", "Too tall for your ceiling", "Too tall for your ceiling", "No max height set"],
            checks.Select(c => c.Title));
        Assert.Equal("100\" tall: right at your ceiling of 100\".", checks[2].Message);
        Assert.Equal("No max height set.", checks[4].Message);
    }

    [Fact]
    public void CR16_AC4_WidthUsesItsOwnCodeAndWords()
    {
        // CR-08 Req 2's example: the default tote wall (91 1/2" wide) in a 72" space.
        var over = SharedRules.CheckSizeLimit(91.5m, 72m, Axis.X, "Max width", "maxWidth");
        var unset = SharedRules.CheckSizeLimit(91.5m, null, Axis.X, "Max width", "maxWidth");

        Assert.Equal((ValidationSeverity.Warning, CheckStatus.Fail, "WIDTH_EXCEEDED", "maxWidth"),
            (over.Severity, over.Status, over.Code, over.InputKey));
        Assert.Equal("91 1/2\" wide, but your space is 72\": 19 1/2\" too wide.", over.Message);
        Assert.Equal(("Too wide for your space", "19 1/2\" over"), (over.Title, over.Detail));
        Assert.Equal(new Dictionary<string, decimal> { ["overallWidth"] = 91.5m, ["maxWidth"] = 72m }, over.Values);
        AssertPass(unset, "WIDTH_EXCEEDED");
        Assert.Equal(("No max width set", "No max width set"), (unset.Title, unset.Detail));
    }

    [Fact]
    public void DF003_AC1_AtTheLimitSaysSoPlainlyForHeightAndWidth()
    {
        var wide = SharedRules.CheckSizeLimit(91.5m, 91.5m, Axis.X, "Max width", "maxWidth");

        Assert.Equal(("Too wide for your space", "Right at the limit", CheckStatus.Fail), (wide.Title, wide.Detail, wide.Status));
        Assert.Equal("91 1/2\" wide: right at your max width of 91 1/2\".", wide.Message);
    }

    [Fact]
    public void DF003_AC4_MessagesWithTheSameFieldsAndStatusAreEqual()
    {
        var values = new Dictionary<string, decimal>();
        var fromSeverity = new ValidationMessage { Severity = ValidationSeverity.Error, Code = "X", Message = "m", Values = values };
        var set = fromSeverity with { Status = CheckStatus.Fail };

        Assert.Equal(fromSeverity.Status, set.Status);
        Assert.True(fromSeverity.Equals(set));
        Assert.Equal(fromSeverity.GetHashCode(), set.GetHashCode());
        Assert.False(fromSeverity.Equals(set with { Status = CheckStatus.Warn }));
    }

    [Fact]
    public void CR16_AC5a_TheLimitIsCarriedWhetherTheCheckPassesOrFails()
    {
        foreach (var height in new[] { 90m, 100m, 110m })
            Assert.Equal(new CheckLimit(Axis.Y, 100m, "100\"", "Max height"), Ceiling(height, 100m).Limit);
        Assert.Null(Ceiling(90m, null).Limit);

        Assert.Equal(new CheckLimit(Axis.X, 100m, "100\"", "Max width"),
            SharedRules.CheckSizeLimit(90m, 100m, Axis.X, "Max width", "maxWidth").Limit);
        Assert.Equal(new CheckLimit(Axis.X, 100m, "100\"", "Max width"),
            SharedRules.CheckSizeLimit(120m, 100m, Axis.X, "Max width", "maxWidth").Limit);
    }

    [Fact]
    public void CR16_Req1_TheLimitTextIsWrittenByTheInchFormatter() =>
        Assert.Equal("84 1/2\"", Ceiling(80m, 84.5m).Limit!.ValueText);

    [Fact]
    public void CR16_SizeLimitOnDepthIsAProgrammingError() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SharedRules.CheckSizeLimit(1m, 2m, Axis.Z, "Max depth", null));

    // ── ST-06 AC1: ceiling (now the size-limit rule on Y) ───────────────────────

    [Fact]
    public void ST06_AC1_NoCeilingPasses()
    {
        var message = Ceiling(76m, null);

        AssertPass(message, "CEILING_EXCEEDED");
        Assert.Equal(new Dictionary<string, decimal> { ["overallHeight"] = 76m }, message.Values);
    }

    [Fact]
    public void ST06_AC1_TallerThanCeilingIsAWarningNamingBothHeights()
    {
        var message = Ceiling(76m, 72m);

        Assert.Equal(ValidationSeverity.Warning, message.Severity);
        Assert.Equal(CheckStatus.Fail, message.Status);
        Assert.Equal("CEILING_EXCEEDED", message.Code);
        Assert.Equal("ceilingHeight", message.InputKey);
        Assert.Equal("76\" tall, but your ceiling is 72\": 4\" too tall.", message.Message);
        Assert.Equal(
            new Dictionary<string, decimal> { ["overallHeight"] = 76m, ["ceilingHeight"] = 72m },
            message.Values);
    }

    [Fact]
    public void ST06_Req1_FormatsFractionsInTheMessage()
    {
        // TW-D9 default 5 × 5 height (84 1/2") under an 80 1/4" ceiling.
        Assert.Equal("84 1/2\" tall, but your ceiling is 80 1/4\": 4 1/4\" too tall.", Ceiling(84.5m, 80.25m).Message);
    }

    [Fact]
    public void ST06_Req1_OverByLessThanASixteenthStillSaysSo()
    {
        // The difference rounds to 0" at display precision; "0\" too tall" would read as exactly at it.
        var message = Ceiling(72.01m, 72m);

        Assert.Equal("72\" tall, but your ceiling is 72\": less than 1/16\" too tall.", message.Message);
        Assert.Equal("less than 1/16\" over", message.Detail);
        Assert.Equal("less than 1/16\" to spare", Ceiling(71.99m, 72m).Detail);
    }

    // ── ST-06 AC2 / CR-16 AC5: reach ────────────────────────────────────────────

    [Fact]
    public void ST06_AC2_AboveReachIsAWarningShowingTheHeight()
    {
        var message = SharedRules.CheckReach(74.375m, 72m, "Top row rail", "rows");

        Assert.Equal(ValidationSeverity.Warning, message.Severity);
        Assert.Equal(CheckStatus.Warn, message.Status);
        Assert.Equal("REACH_HIGH", message.Code);
        Assert.Equal("rows", message.InputKey);
        Assert.Equal(
            "Top row rail is at 74 3/8\", above 72\": lifting things down from there will be awkward.",
            message.Message);
        Assert.Equal(("Top row rail needs a step stool", "At 74 3/8\", above 72\""), (message.Title, message.Detail));
        Assert.Equal(
            new Dictionary<string, decimal> { ["height"] = 74.375m, ["threshold"] = 72m },
            message.Values);
    }

    [Fact]
    public void CR16_AC5_ReachWarnsOnlyJustOver72AndPassesAtIt()
    {
        var at = SharedRules.CheckReach(72m, 72m, "Top row rail", "rows");
        var over = SharedRules.CheckReach(72.0625m, 72m, "Top row rail", "rows");

        AssertPass(at, "REACH_HIGH");
        Assert.Equal(("Top row rail in easy reach", "At 72\", within 72\"", "rows"), (at.Title, at.Detail, at.InputKey));
        Assert.Equal((ValidationSeverity.Warning, CheckStatus.Warn), (over.Severity, over.Status));
    }

    // ── ST-06 AC3 / CR-16 AC5: tip-over ─────────────────────────────────────────

    [Fact]
    public void ST06_AC3_TallShallowUnanchoredUnitIsATipRisk()
    {
        // 76 / 15 = 5.07 > 4
        var message = SharedRules.CheckTipOver(76m, 15m, 4m, isAnchored: false, "rows");

        Assert.Equal(ValidationSeverity.Warning, message.Severity);
        Assert.Equal(CheckStatus.Warn, message.Status);
        Assert.Equal("TIP_RISK", message.Code);
        Assert.Equal("rows", message.InputKey);
        Assert.Equal("At 76\" tall on a 15\" deep base, anchor it to the wall.", message.Message);
        Assert.Equal(
            new Dictionary<string, decimal> { ["height"] = 76m, ["baseDepth"] = 15m, ["maxRatio"] = 4m },
            message.Values);
    }

    [Fact]
    public void CR16_AC5_AnchoredUnitPassesWithANoteThatItIsAnchored()
    {
        var message = SharedRules.CheckTipOver(76m, 15m, 4m, isAnchored: true, "rows");

        AssertPass(message, "TIP_RISK");
        Assert.Equal(("Won't tip", "Anchored to the wall"), (message.Title, message.Detail));
    }

    [Fact]
    public void CR16_AC5_FreeStandingWarnsOnlyWhereItDidBefore()
    {
        // TW-D14 (5): 5 × 6 (100 1/2 on a 30" base, ratio 3.35) warns; 5 × 5 (84 1/2, 2.82) passes.
        Assert.Equal(CheckStatus.Warn, SharedRules.CheckTipOver(100.5m, 30m, 3m, isAnchored: false, "rows").Status);
        var fine = SharedRules.CheckTipOver(84.5m, 30m, 3m, isAnchored: false, "rows");
        AssertPass(fine, "TIP_RISK");
        Assert.Equal("84 1/2\" tall on a 30\" deep base", fine.Detail);
    }

    [Fact]
    public void ST06_AC3_RatioExactlyAtMaxPasses()
    {
        // 60 / 15 = 4 exactly
        AssertPass(SharedRules.CheckTipOver(60m, 15m, 4m, isAnchored: false, "rows"), "TIP_RISK");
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

        Assert.Equal(expectRisk, message.Severity == ValidationSeverity.Warning);
    }

    // ── AC4: never throws; zero base depth ─────────────────────────────────────

    [Fact]
    public void ST06_AC4_ZeroBaseDepthIsATipRisk()
    {
        var message = SharedRules.CheckTipOver(76m, 0m, 4m, isAnchored: false, "rows");

        Assert.Equal((ValidationSeverity.Warning, "TIP_RISK"), (message.Severity, message.Code));
        Assert.Equal("At 76\" tall on a 0\" deep base, anchor it to the wall.", message.Message);
    }

    [Fact]
    public void ST06_AC4_ZeroBaseDepthIsATipRiskWhateverTheHeight()
    {
        // Req 3 reads "(or baseDepth = 0)" with no condition on height, so even 0 / 0 warns.
        // Without its own guard this case would fall to 0 > 4 × 0, which is false.
        Assert.Equal(ValidationSeverity.Warning, SharedRules.CheckTipOver(0m, 0m, 4m, isAnchored: false, "rows").Severity);
    }

    [Fact]
    public void ST06_AC4_ZeroBaseDepthAnchoredIsFine()
    {
        AssertPass(SharedRules.CheckTipOver(76m, 0m, 4m, isAnchored: true, "rows"), "TIP_RISK");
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
            foreach (var axis in new[] { Axis.Y, Axis.X })
            {
                SharedRules.CheckSizeLimit(value, other, axis, "Max", "k");
                SharedRules.CheckSizeLimit(other, value, axis, "Max", "k");
                SharedRules.CheckSizeLimit(value, null, axis, "Max", null);
            }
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

        Assert.Equal((ValidationSeverity.Warning, "TIP_RISK"), (message.Severity, message.Code));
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
            SharedRules.CheckSizeLimit(a, b, Axis.Y, "Max height", "k");
            SharedRules.CheckSizeLimit(a, b, Axis.X, "Max width", "k");
            SharedRules.CheckReach(a, b, "Top", "k");
            SharedRules.CheckTipOver(a, b, c, false, "k");
        }
    }

    [Fact]
    public void ST06_Negative_NegativeBaseDepthIsTreatedLikeNoBase()
    {
        Assert.Equal(ValidationSeverity.Warning, SharedRules.CheckTipOver(76m, -15m, 4m, isAnchored: false, "rows").Severity);
    }

    [Fact]
    public void ST06_Negative_OtherwiseThePlainComparisonApplies()
    {
        AssertPass(Ceiling(-5m, 72m, "k"), "CEILING_EXCEEDED");
        Assert.Equal(ValidationSeverity.Warning, Ceiling(5m, -72m, "k").Severity);
        AssertPass(SharedRules.CheckReach(-80m, 72m, "Top", "k"), "REACH_HIGH");
        AssertPass(SharedRules.CheckTipOver(-76m, 15m, 4m, false, "k"), "TIP_RISK");
    }

    [Fact]
    public void ST06_Negative_HugeOppositeSignsDoNotOverflowTheMessages()
    {
        // size − limit (and limit − size) would exceed decimal.MaxValue.
        var over = Ceiling(decimal.MaxValue, decimal.MinValue, "k");
        var under = Ceiling(decimal.MinValue, decimal.MaxValue, "k");

        Assert.Equal("CEILING_EXCEEDED", over.Code);
        // The true difference can't be held, so the message says "more than" rather than a wrong number (code review).
        Assert.EndsWith(": more than 79228162514264337593543950335\" too tall.", over.Message);
        Assert.Equal("more than 79228162514264337593543950335\" to spare", under.Detail);
    }

    // ── Req 4: codes in one place ───────────────────────────────────────────────

    [Fact]
    public void ST06_Req4_CodesAreTheStableStrings()
    {
        Assert.Equal("CEILING_EXCEEDED", RuleCodes.CeilingExceeded);
        Assert.Equal("WIDTH_EXCEEDED", RuleCodes.WidthExceeded);
        Assert.Equal("REACH_HIGH", RuleCodes.ReachHigh);
        Assert.Equal("TIP_RISK", RuleCodes.TipRisk);
    }

    [Fact]
    public void ST06_Req_InputKeyIsPassedThroughIncludingNull()
    {
        Assert.Null(Ceiling(76m, 72m, null).InputKey);
        Assert.Null(Ceiling(76m, null, null).InputKey);
        Assert.Equal("anything", SharedRules.CheckReach(80m, 72m, "Top", "anything").InputKey);
        Assert.Equal("anything", SharedRules.CheckReach(60m, 72m, "Top", "anything").InputKey);
    }
}

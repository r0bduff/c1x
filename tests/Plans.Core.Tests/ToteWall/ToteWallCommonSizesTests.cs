using System.Text.RegularExpressions;
using Plans.Core.Engine;
using Plans.Core.Plans.ToteWall;
using Plans.Core.Results;

namespace Plans.Core.Tests.ToteWall;

/// <summary>EP-Plan-Engine/CR-26: the tote wall's common sizes and the one-tap fixes on its checks.</summary>
public class ToteWallCommonSizesTests
{
    private static IReadOnlyList<CommonSize> Sizes => new ToteWallV1().CommonSizes;

    private static ConfigureResult Configure(IReadOnlyDictionary<string, string> inputs) => ToteWallTestKit.Configure(inputs);

    private static ConfigureResult ConfigureCase(string id) => Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(id)));

    private static ValidationMessage Check(ConfigureResult result, string code) => result.Checks.Single(c => c.Code == code);

    /// <summary>The same inputs with the fix's values set over them.</summary>
    private static ConfigureResult ConfigureWithFix(IReadOnlyDictionary<string, string> inputs, CheckFix fix) =>
        Configure(inputs.Concat(fix.Inputs).GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.Last().Value));

    [Fact]
    public void CR26_AC1_TheFourSizesAreInOrderWithTheirInputsAndLabels()
    {
        Assert.Equal(
            [("Closet", "3 x 4, 12 totes", "3", "4"), ("Default", "4 x 5, 20 totes", "4", "5"),
                ("Garage", "5 x 4, 20 totes", "5", "4"), ("Basement", "5 x 5, 25 totes", "5", "5")],
            Sizes.Select(s => (s.Name, s.Label, s.Inputs["bays"], s.Inputs["rows"])));
        Assert.All(Sizes, s => Assert.Equal(["bays", "rows"], s.Inputs.Keys.Order()));
    }

    [Fact]
    public void CR26_Req2_EachLabelIsPlainAsciiAndItsToteCountIsBaysTimesRows()
    {
        Assert.All(Sizes, s =>
        {
            Assert.All(s.Label, c => Assert.True(c < 128, s.Label));
            var count = int.Parse(Regex.Match(s.Label, @"(\d+) totes$").Groups[1].Value);
            Assert.Equal(int.Parse(s.Inputs["bays"]) * int.Parse(s.Inputs["rows"]), count);
        });
    }

    [Fact]
    public void CR26_AC2_EveryCommonSizeBuildsWithTheDefaultsForEverythingElse()
    {
        Assert.All(Sizes, s =>
        {
            var result = Configure(s.Inputs);

            Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
            Assert.Empty(result.Notices);
        });
    }

    [Fact]
    public void CR26_AC3_TheCeilingWarningsFixSetsRows_AndTheFixedBuildHasNoCeilingWarning()
    {
        // TW-GC-25: the default 5 rows (84 1/2") under an 84" ceiling; TW-GC-26: the same with the fix's rows.
        var over = ConfigureCase("TW-GC-25");
        var fix = Assert.IsType<CheckFix>(Check(over, "CEILING_EXCEEDED").Fix);

        var expected = ToteWallTestKit.Case("TW-GC-25").GetProperty("expected").GetProperty("fixes")[0];
        Assert.Equal(expected.GetProperty("inputs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!), fix.Inputs);
        Assert.Equal(expected.GetProperty("label").GetString(), fix.Label);
        Assert.Equal("Drop to 4 rows to clear your 84\" ceiling.", fix.Text);

        var fixedInputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-26"));
        Assert.Equal(fix.Inputs["rows"], fixedInputs["rows"]);
        var fixedResult = ConfigureCase("TW-GC-26");
        Assert.Equal(ConfigureOutcome.Ok, fixedResult.Outcome);
        Assert.DoesNotContain(fixedResult.Validation, m => m.Code == "CEILING_EXCEEDED");
        Assert.Null(Check(fixedResult, "CEILING_EXCEEDED").Fix);
    }

    [Fact]
    public void CR26_AC3_AFixThatDropsSeveralRowsSaysSoInItsLabelAndText()
    {
        var inputs = new Dictionary<string, string> { ["rows"] = "6", ["ceilingHeight"] = "60" };

        var fix = Assert.IsType<CheckFix>(Check(Configure(inputs), "CEILING_EXCEEDED").Fix);

        Assert.Equal(("Drop 3 rows", "Drop to 3 rows to clear your 60\" ceiling.", "3"), (fix.Label, fix.Text, fix.Inputs["rows"]));
        Assert.DoesNotContain(ConfigureWithFix(inputs, fix).Validation, m => m.Code == "CEILING_EXCEEDED");
    }

    [Fact]
    public void CR26_AC3_ARackRightAtTheCeilingAlsoGetsAFix()
    {
        // TW-GC-20: 84 1/2" under a limit of exactly 84 1/2" still warns (CR-07).
        var result = ConfigureCase("TW-GC-20");

        var fix = Assert.IsType<CheckFix>(Check(result, "CEILING_EXCEEDED").Fix);
        Assert.Equal("4", fix.Inputs["rows"]);
    }

    [Fact]
    public void CR26_AC4_TheWidthWarningsFixSetsBays_AndConfiguringWithItClearsTheWarning()
    {
        // TW-GC-22: 91 1/2" wide under a max width of 72".
        var inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-22"));
        var fix = Assert.IsType<CheckFix>(Check(ConfigureCase("TW-GC-22"), "WIDTH_EXCEEDED").Fix);

        Assert.Equal(["bays"], fix.Inputs.Keys);
        Assert.Equal(("Drop a bay", "Drop to 3 bays to fit your 72\" space."), (fix.Label, fix.Text));
        var fixedResult = ConfigureWithFix(inputs, fix);
        Assert.Equal(ConfigureOutcome.Ok, fixedResult.Outcome);
        Assert.DoesNotContain(fixedResult.Validation, m => m.Code == "WIDTH_EXCEEDED");
    }

    [Fact]
    public void CR26_Req3_NoFixWhenNoInputChangeWouldClearTheCheck()
    {
        // One bay is 24" wide, which still reaches a 24" limit.
        var result = Configure(new Dictionary<string, string> { ["maxWidth"] = "24" });

        var width = Check(result, "WIDTH_EXCEEDED");
        Assert.Equal(CheckStatus.Fail, width.Status);
        Assert.Null(width.Fix);
    }

    [Fact]
    public void CR26_Req4_ATooWideRacksStringerErrorFixesBays_AndTheFixedRackBuilds()
    {
        // TW-GC-08: a custom 24" tote, 8 bays: 211 1/2" wide, longer than any stringer board.
        var inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-08"));
        var result = Configure(inputs);
        var error = Check(result, "STRINGER_TOO_LONG");
        Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);

        var fix = Assert.IsType<CheckFix>(error.Fix);

        Assert.Equal(["bays"], fix.Inputs.Keys);
        Assert.EndsWith("so the stringers fit the longest board.", fix.Text);
        var fixedResult = ConfigureWithFix(inputs, fix);
        Assert.Equal(ConfigureOutcome.Ok, fixedResult.Outcome);
        Assert.DoesNotContain(fixedResult.Checks, c => c.Code == "STRINGER_TOO_LONG" && c.Status != CheckStatus.Ok);
    }

    [Fact]
    public void CR26_Req4_AWidthFixOnARackTooWideToBuildAlsoLeavesItBuildable()
    {
        // TW-GC-08 (211 1/2" wide, no board is that long) with a max width of 200": the width warning's fix must
        // fit the stringer board too, not only the 200".
        var inputs = new Dictionary<string, string>(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-08"))) { ["maxWidth"] = "200" };

        var fix = Assert.IsType<CheckFix>(Check(Configure(inputs), "WIDTH_EXCEEDED").Fix);

        Assert.Equal(ConfigureOutcome.Ok, ConfigureWithFix(inputs, fix).Outcome);
    }

    [Theory]
    [InlineData("TW-GC-10")]   // custom tote, lip not below its height: TOTE_LIP_INVALID
    [InlineData("TW-GC-18")]   // custom tote, rim too narrow: TOTE_RIM_TOO_NARROW
    public void CR26_AC5_ACustomToteErrorHasNoFix(string id)
    {
        var result = ConfigureCase(id);

        var error = Assert.Single(result.Checks);
        Assert.Equal(CheckStatus.Fail, error.Status);
        Assert.Null(error.Fix);
    }

    [Fact]
    public void CR26_AC6_NoPassingCheckInAnyGoldenCaseHasAFix()
    {
        var checks = ToteWallTestKit.Cases()
            .SelectMany(c => ConfigureCase(c.GetProperty("id").GetString()!).Checks)
            .Where(c => c.Status == CheckStatus.Ok)
            .ToList();

        Assert.NotEmpty(checks);
        Assert.All(checks, c => Assert.Null(c.Fix));
    }
}

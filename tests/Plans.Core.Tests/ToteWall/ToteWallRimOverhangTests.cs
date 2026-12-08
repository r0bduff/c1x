using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.ToteWall;
using Plans.Core.Results;

namespace Plans.Core.Tests.ToteWall;

/// <summary>
/// EP-Tote-Wall/ST-03: the rail spacing comes from the tote's rim overhang, so a custom tote
/// can't bind between the rails or be too wide to slide in. Golden cases are loaded, never copied.
/// </summary>
public class ToteWallRimOverhangTests
{
    private const decimal T = 1.5m;

    // ---- ST-03.AC1 --------------------------------------------------------------------------------

    [Fact]
    public void ST03_AC1_TheSchemaAsksForTheRimOverhangUnderTheCustomToteMeasurements()
    {
        var plan = new ToteWallV1();
        var inputs = plan.Schema.Inputs;

        var overhang = Assert.IsType<NumberInput>(inputs.Single(i => i.Key == "customRimOverhang"));

        Assert.Equal(("Tote", "Rim overhang", 0.5m, 2m, 0.0625m, (decimal?)1.25m),
            (overhang.Group, overhang.Label, overhang.Min, overhang.Max, overhang.Step, overhang.Default));
        Assert.Equal("How far the lip sticks out past the side of the tote, measured just below the lip.", overhang.Help);
        Assert.Equal(new VisibleWhen("tote", "custom"), overhang.VisibleWhen);
        Assert.Equal(NumberUnit.Inches, overhang.Unit);
        Assert.False(overhang.Optional);
        // After customLipHeight, before the build choices.
        var keys = inputs.Select(i => i.Key).ToList();
        Assert.Equal(keys.IndexOf("customLipHeight") + 1, keys.IndexOf("customRimOverhang"));
        // The same self-check the catalog runs when it registers the plan.
        Assert.Empty(plan.Schema.Check());
        Assert.Same(plan, new PlanCatalog([plan]).Get("tote-wall"));
    }

    // ---- ST-03.AC2 --------------------------------------------------------------------------------

    [Fact]
    public void ST03_AC2_TheExistingGoldenCasesStillComeOutExactlyAsBefore()
    {
        var existing = ToteWallTestKit.Cases().Where(c => string.CompareOrdinal(c.GetProperty("id").GetString(), "TW-GC-18") < 0).ToList();
        Assert.Equal(17, existing.Count);

        foreach (var golden in existing)
        {
            var id = golden.GetProperty("id").GetString()!;
            var expected = golden.GetProperty("expected");
            var configured = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(golden));

            // TW-GC-07 only says "same output as TW-GC-01"; every other case has its own sizes.
            if (expected.TryGetProperty("sameOutputAs", out var other))
                expected = ToteWallTestKit.Case(other.GetString()!).GetProperty("expected");

            Assert.Equal(expected.GetProperty("outcome").GetString() == "ok" ? ConfigureOutcome.Ok : ConfigureOutcome.Invalid,
                configured.Outcome);
            if (configured.Result is not { } result)
                continue;

            Assert.True(expected.GetProperty("overallWidth").GetDecimal() == Single(result, "overallWidth"), id);
            Assert.True(expected.GetProperty("overallHeight").GetDecimal() == Single(result, "overallHeight"), id);
            Assert.True(expected.GetProperty("overallDepth").GetDecimal() == Single(result, "overallDepth"), id);
        }
    }

    [Fact]
    public void ST03_AC2_TheGreenmadeOpeningIsStill21Inches()
    {
        // ov 1 1/4: r + 3/4 = 21 and bw + 1/4 + 2T = 17 3/4 + 1/4 + 3 = 21, where both minimums meet.
        var (inputs, reference) = ToteWallTestKit.Prepare(new Dictionary<string, string>());

        Assert.Equal(21m, ToteWallGeometry.From(inputs, reference).BayOpening);
    }

    // ---- ST-03.AC3 --------------------------------------------------------------------------------

    [Fact]
    public void ST03_AC3_ATotesWithAThreeQuarterInchOverhangIsBlockedWithTheRimTooNarrowError()
    {
        var configured = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-18")));

        Assert.Equal(ConfigureOutcome.Invalid, configured.Outcome);
        Assert.Null(configured.Result);
        var error = Assert.Single(configured.Validation);
        Assert.Equal((ValidationSeverity.Error, "TOTE_RIM_TOO_NARROW", "customRimOverhang"),
            (error.Severity, error.Code, error.InputKey));
        Assert.Equal("This tote's rim is too narrow to hang safely on the rails.", error.Message);
    }

    [Theory]
    [InlineData("0.875", true)]    // overlap 3/4: just enough
    [InlineData("0.8125", false)]  // overlap 11/16: just under
    [InlineData("0.5", false)]     // the input's minimum
    [InlineData("2", true)]        // the input's maximum
    public void ST03_AC3_TheErrorFiresWhenTheLipOverlapIsUnderThreeQuartersOfAnInch(string overhang, bool fits)
    {
        var raw = Custom(("customRimOverhang", overhang));

        var configured = ToteWallTestKit.Configure(raw);

        Assert.Equal(!fits, configured.Validation.Any(m => m.Code == "TOTE_RIM_TOO_NARROW"));
        Assert.Equal(fits ? ConfigureOutcome.Ok : ConfigureOutcome.Invalid, configured.Outcome);
    }

    [Fact]
    public void ST03_AC3_TheErrorStopsTheOtherChecksAndComesAfterABadLip()
    {
        // A narrow rim, a lip as high as the tote, and a ceiling the rack can't fit.
        var raw = Custom(("customRimOverhang", "0.5"), ("customLipHeight", "14.5"), ("ceilingHeight", "48"));

        var configured = ToteWallTestKit.Configure(raw);

        Assert.Equal(["TOTE_LIP_INVALID", "TOTE_RIM_TOO_NARROW"], configured.Validation.Select(m => m.Code));
        Assert.Equal(["customLipHeight", "customRimOverhang"], configured.Validation.Select(m => m.InputKey));
    }

    // ---- ST-03.AC4 --------------------------------------------------------------------------------

    [Fact]
    public void ST03_AC4_TheOverhangOfOneInchGivesTheGoldenRack()
    {
        var golden = ToteWallTestKit.Case("TW-GC-19");
        var expected = golden.GetProperty("expected");

        var configured = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(golden));

        Assert.Equal(ConfigureOutcome.Ok, configured.Outcome);
        var result = configured.Result!;
        Assert.Equal(expected.GetProperty("railTops").EnumerateArray().Select(v => v.GetDecimal()),
            ((TableSummaryValue)result.Summary.Single(s => s.Key == "railHeights")).Rows.Select(r => ((NumberCell)r[1]).Value));
        Assert.Equal(expected.GetProperty("overallWidth").GetDecimal(), Single(result, "overallWidth"));
        Assert.Equal(expected.GetProperty("overallHeight").GetDecimal(), Single(result, "overallHeight"));
        Assert.Equal(expected.GetProperty("overallDepth").GetDecimal(), Single(result, "overallDepth"));
        Assert.Equal(expected.GetProperty("toteCount").GetDecimal(), Single(result, "toteCount"));
        Assert.Equal(expected.GetProperty("boardLengthFeet").GetDecimal(), Single(result, "boardLength"));

        var cuts = result.Parts.Where(p => p.Role == PartRole.Cut).GroupBy(p => p.PartNumber)
            .Select(g => (g.Key, g.First().Stock, g.Count(), g.First().Length, g.First().Width, g.First().Thickness))
            .OrderBy(x => x.Key, StringComparer.Ordinal);
        Assert.Equal(
            expected.GetProperty("cutList").EnumerateArray().Select(c => (c.GetProperty("partNumber").GetString()!,
                c.GetProperty("stock").GetString()!, c.GetProperty("qty").GetInt32(), c.GetProperty("length").GetDecimal(),
                c.GetProperty("width").GetDecimal(), c.GetProperty("thickness").GetDecimal())).OrderBy(x => x.Item1, StringComparer.Ordinal),
            cuts);

        Assert.Equal(expected.GetProperty("hardware").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32()),
            result.Hardware.ToDictionary(h => h.Code, h => h.Quantity));
        Assert.Equal(expected.GetProperty("steps").EnumerateArray().Select(s => s.GetString()), result.Steps.Select(s => s.Title));
        Assert.Equal(
            expected.GetProperty("validation").EnumerateArray().Select(m => (m.GetProperty("code").GetString()!, m.GetProperty("inputKey").GetString())),
            configured.Validation.Select(m => (m.Code, m.InputKey)));

        var braces = result.Parts.Where(p => p.Id.StartsWith("brace-", StringComparison.Ordinal)).OrderBy(p => p.Id, StringComparer.Ordinal);
        Assert.Equal(
            expected.GetProperty("braces").EnumerateArray().Select(b => (b.GetProperty("id").GetString()!,
                b.GetProperty("partNumber").GetString()!, b.GetProperty("length").GetDecimal())),
            braces.Select(b => (b.Id, b.PartNumber, b.Length)));
    }

    // ---- ST-03.AC5 --------------------------------------------------------------------------------

    [Fact]
    public void ST03_AC5_EveryToteBodyClearsItsRailsAndItsRimClearsTheUprights()
    {
        var golden = ToteWallTestKit.Case("TW-GC-19");
        var inputs = ToteWallTestKit.InputsOf(golden);
        var rimWidth = decimal.Parse(inputs["customRimWidth"], System.Globalization.CultureInfo.InvariantCulture);
        var overhang = decimal.Parse(inputs["customRimOverhang"], System.Globalization.CultureInfo.InvariantCulture);
        var result = ToteWallTestKit.Configure(inputs).Result!;
        var totes = result.Parts.Where(p => p.PartNumber == "B-01").ToList();
        Assert.Equal(20, totes.Count);

        foreach (var tote in totes)
        {
            var bay = tote.Id.Split('-')[1];   // tote-b{b}-r{n}
            var row = tote.Id.Split('-')[2];
            var left = result.Parts.Single(p => p.Id == $"rail-{bay}-{row}-L");
            var right = result.Parts.Single(p => p.Id == $"rail-{bay}-{row}-R");
            var bayIndex = int.Parse(bay[1..]) - 1;
            var uprights = result.Parts.Where(p => p.Id.EndsWith("-back", StringComparison.Ordinal) && p.PartNumber == "U-01")
                .OrderBy(p => p.Min.X).ToList();
            var leftUpright = uprights[bayIndex];
            var rightUpright = uprights[bayIndex + 1];

            var bodyLeft = tote.Min.X + overhang;
            var bodyRight = tote.Min.X + tote.Size.X - overhang;
            Assert.Equal(rimWidth - 2 * overhang, bodyRight - bodyLeft);

            // Body to rail: at least 1/8" each side. Rim to upright: at least 3/8" each side.
            Assert.True(bodyLeft - (left.Min.X + left.Size.X) >= 0.125m, $"{tote.Id} body binds on its left rail");
            Assert.True(right.Min.X - bodyRight >= 0.125m, $"{tote.Id} body binds on its right rail");
            Assert.True(tote.Min.X - (leftUpright.Min.X + leftUpright.Size.X) >= 0.375m, $"{tote.Id} rim is tight to its left upright");
            Assert.True(rightUpright.Min.X - (tote.Min.X + tote.Size.X) >= 0.375m, $"{tote.Id} rim is tight to its right upright");

            // The lip rests on each rail by the part of the rail under the rim's overhang: 7/8".
            Assert.Equal(0.875m, left.Min.X + left.Size.X - tote.Min.X);
            Assert.Equal(0.875m, tote.Min.X + tote.Size.X - right.Min.X);
        }
    }

    [Theory]
    [InlineData("0.875")]
    [InlineData("1")]
    [InlineData("1.25")]
    [InlineData("1.5")]
    [InlineData("2")]
    public void ST03_AC5_TheOpeningKeepsTheClearancesForEveryAllowedOverhang(string overhang)
    {
        var (inputs, reference) = ToteWallTestKit.Prepare(Custom(("customRimOverhang", overhang)));
        var geometry = ToteWallGeometry.From(inputs, reference);
        var tote = geometry.Tote;
        var body = tote.RimWidth - 2 * tote.RimThickness;

        Assert.True(geometry.BayOpening - 2 * T - body >= 2 * 0.125m);      // body to rails
        Assert.True(geometry.BayOpening - tote.RimWidth >= 2 * 0.375m);     // rim to uprights
        Assert.True(ToteWallGeometry.LipOverlapFor(tote, T) >= 0.75m);
    }

    // ---- ST-03.AC6 --------------------------------------------------------------------------------

    [Fact]
    public void ST03_AC6_ACatalogToteIgnoresAnOverhangInTheRequest()
    {
        var baseline = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")));
        var raw = new Dictionary<string, string>(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01")))
        {
            ["customRimOverhang"] = "0.5",
        };

        var configured = ToteWallTestKit.Configure(raw);

        Assert.DoesNotContain("customRimOverhang", configured.Inputs.Keys);
        Assert.Equal(ConfigureOutcome.Ok, configured.Outcome);
        Assert.Equal(baseline.Validation.Select(m => m.Code), configured.Validation.Select(m => m.Code));
        Assert.Contains("\"Min\":{\"X\":", Fingerprint(baseline.Result!), StringComparison.Ordinal);   // the fingerprint sees positions
        Assert.Equal(Fingerprint(baseline.Result!), Fingerprint(configured.Result!));
    }

    // ---- ST-03.AC7 --------------------------------------------------------------------------------

    [Fact]
    public void ST03_AC7_TheTotesContainerHintCarriesTheOverhangNotTheOldFixedRim()
    {
        var result = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-19"))).Result!;

        var totes = result.Parts.Where(p => p.PartNumber == "B-01").ToList();
        Assert.All(totes, t => Assert.Equal(1m, Assert.IsType<ContainerHints>(t.ContainerHints).Rim));
    }

    [Fact]
    public void ST03_AC7_ADefaultCustomToteHasTheOldRimOf1AndAQuarter()
    {
        var result = ToteWallTestKit.Configure(Custom()).Result!;

        Assert.All(result.Parts.Where(p => p.PartNumber == "B-01"),
            t => Assert.Equal(1.25m, Assert.IsType<ContainerHints>(t.ContainerHints).Rim));
    }

    // ---- helpers ----------------------------------------------------------------------------------

    /// <summary>A custom tote with the Greenmade's measurements, so only the overrides differ.</summary>
    private static Dictionary<string, string> Custom(params (string Key, string Value)[] overrides)
    {
        var raw = new Dictionary<string, string>
        {
            ["bays"] = "2", ["rows"] = "2", ["gap"] = "1.5", ["tote"] = "custom",
            ["customRimWidth"] = "20.25", ["customDepth"] = "30", ["customHeight"] = "14.5", ["customLipHeight"] = "12.875",
        };
        foreach (var (key, value) in overrides)
            raw[key] = value;
        return raw;
    }

    private static decimal Single(PlanResult result, string key) =>
        Assert.IsType<SingleSummaryValue>(result.Summary.Single(s => s.Key == key)).Value;

    /// <summary>
    /// Everything about a result that would show if two racks differed. Anonymous objects, not
    /// value tuples: System.Text.Json skips fields, so a tuple would serialize as <c>{}</c>.
    /// </summary>
    private static string Fingerprint(PlanResult result) =>
        JsonSerializer.Serialize(new
        {
            Parts = result.Parts.Select(p => new { p.Id, p.PartNumber, p.Stock, p.Length, p.Width, p.Thickness, p.Min, p.ContainerHints }),
            Hardware = result.Hardware.Select(h => new { h.Code, h.Quantity }),
            Steps = result.Steps.Select(s => s.Title),
        });
}

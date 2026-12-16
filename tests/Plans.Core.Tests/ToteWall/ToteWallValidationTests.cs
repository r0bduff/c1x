using System.Globalization;
using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.ToteWall;
using Plans.Core.Results;
using Plans.Core.Rules;
using Plans.Core.Tests.Engine;

namespace Plans.Core.Tests.ToteWall;

/// <summary>EP-Tote-Wall/ST-01: the tote wall's identity, inputs and safety checks.</summary>
public class ToteWallValidationTests
{
    private static readonly Dictionary<string, string> Default = new()
    {
        ["tote"] = "greenmade-27", ["bays"] = "4", ["rows"] = "5", ["gap"] = "1.5",
    };

    public static TheoryData<string> GoldenCaseIds()
    {
        var data = new TheoryData<string>();
        foreach (var c in ToteWallTestKit.Cases())
            data.Add(c.GetProperty("id").GetString()!);
        return data;
    }

    [Fact]
    public void ST01_AC3_TheGoldenCasesWereLoaded()
    {
        // Guards against the file silently failing to copy (an empty theory passes).
        Assert.Equal(27, ToteWallTestKit.CaseCount);
        Assert.Equal(27, ToteWallTestKit.Cases().Count());
    }

    [Theory]
    [MemberData(nameof(GoldenCaseIds))]
    public void ST01_AC3_ConfigureReturnsTheExpectedOutcomeAndMessages(string id)
    {
        var expected = ToteWallTestKit.Case(id).GetProperty("expected");

        var result = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(id)));

        Assert.Equal(expected.GetProperty("outcome").GetString() == "ok" ? ConfigureOutcome.Ok : ConfigureOutcome.Invalid,
            result.Outcome);
        Assert.Equal(
            expected.GetProperty("validation").EnumerateArray().Select(m => (
                m.GetProperty("severity").GetString()!, m.GetProperty("code").GetString()!, m.GetProperty("inputKey").GetString())),
            result.Validation.Select(m => (m.Severity.ToString().ToLowerInvariant(), m.Code, m.InputKey)));
    }

    [Theory]
    [MemberData(nameof(GoldenCaseIds))]
    public void ST01_AC3_ConfigureReturnsTheExpectedNotices(string id)
    {
        var expected = ToteWallTestKit.Case(id).GetProperty("expected").GetProperty("notices");

        var result = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(id)));

        Assert.Equal(
            expected.EnumerateArray().Select(n => (n.GetProperty("inputKey").GetString()!, n.GetProperty("kind").GetString()!,
                n.GetProperty("usedValue").GetDecimal())),
            result.Notices.Select(n => (n.InputKey, n.Kind.ToString().ToLowerInvariant(), decimal.Parse(n.UsedValue!, CultureInfo.InvariantCulture))));
    }

    [Fact]
    public void ST01_AC3_TheTwoInvalidCasesAreBlocked()
    {
        // TW-GC-04 used to be here: since CR-07 a rack over the ceiling builds, with a warning.
        foreach (var id in new[] { "TW-GC-08", "TW-GC-10" })
        {
            var result = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(id)));

            Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);
            Assert.Null(result.Result);
        }
    }

    [Fact]
    public void ST01_AC4_AGapOfOnePointSixSnapsToOneAndAHalfWithANotice()
    {
        var result = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-07")));

        var notice = Assert.Single(result.Notices);
        Assert.Equal("gap", notice.InputKey);
        Assert.Equal(InputNoticeKind.Snapped, notice.Kind);
        Assert.Equal("1.5", notice.UsedValue);
        Assert.Equal("1.5", result.Inputs["gap"]);
    }

    [Fact]
    public void ST01_AC5_ACatalogToteIgnoresCustomMeasurementsInTheRequest()
    {
        var raw = new Dictionary<string, string>(Default)
        {
            ["customRimWidth"] = "24", ["customDepth"] = "20", ["customHeight"] = "10", ["customLipHeight"] = "8",
        };

        var result = ToteWallTestKit.Configure(raw);

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.DoesNotContain(result.Inputs.Keys, key => key.StartsWith("custom", StringComparison.Ordinal));
        // The rack is sized by the Greenmade (91 1/2" wide), not the ignored 24" measurement.
        var (inputs, reference) = ToteWallTestKit.Prepare(raw);
        Assert.Equal(91.5m, ToteWallGeometry.From(inputs, reference).OverallWidth);
    }

    [Fact]
    public void ST01_AC6_TheSchemaPassesTheSelfCheckAndTheCatalogAcceptsThePlan()
    {
        var plan = new ToteWallV1();

        Assert.Empty(plan.Schema.Check());
        var catalog = new PlanCatalog([plan]);   // registration runs the same check at startup
        Assert.Same(plan, catalog.Get("tote-wall"));
    }

    [Fact]
    public void ST01_AC7_BuildChoicesDefaultToRippedTreatedAndFreeStanding()
    {
        var result = ToteWallTestKit.Configure(new Dictionary<string, string>());

        Assert.Equal("true", result.Inputs["ripRails"]);
        Assert.Equal("true", result.Inputs["treatedBottom"]);
        Assert.Equal("freestanding", result.Inputs["mounting"]);
        // ...and the rest of the defaults are the 4 x 5 Greenmade rack.
        Assert.Equal("4", result.Inputs["bays"]);
        Assert.Equal("5", result.Inputs["rows"]);
        Assert.Equal("1.5", result.Inputs["gap"]);
        Assert.Equal("greenmade-27", result.Inputs["tote"]);
        Assert.DoesNotContain("ceilingHeight", result.Inputs.Keys);
    }

    [Fact]
    public void ST01_AC8_TheSameTallRackIsOnlyATipRiskWhenFreeStanding()
    {
        var wall = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-14")));
        var free = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-09")));

        Assert.DoesNotContain(wall.Validation, m => m.Code == RuleCodes.TipRisk);
        Assert.Contains(wall.Validation, m => m.Code == RuleCodes.ReachHigh);
        Assert.Contains(free.Validation, m => m.Code == RuleCodes.TipRisk);
        Assert.Contains("wall", free.Validation.Single(m => m.Code == RuleCodes.TipRisk).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ST01_Req2_TheIdentityIsTheFreeLiveStoragePlan()
    {
        var identity = new ToteWallV1().Identity;

        Assert.Equal("tote-wall@1", identity.ToString());
        Assert.Equal("Tote storage wall", identity.Name);
        Assert.Equal(PlanStatus.Live, identity.Status);
        Assert.Equal(PlanAccess.Free, identity.Access);
        Assert.Equal("Storage", identity.Category);
        Assert.Equal(["2x4", "2x4-treated"], new ToteWallV1().StockIds);
    }

    [Fact]
    public void ST01_Req4_TheSchemaHasEveryInputWithItsLimitsAndLabels()
    {
        var inputs = new ToteWallV1().Schema.Inputs;

        Assert.Equal(
            ["bays", "rows", "gap", "tote", "customRimWidth", "customDepth", "customHeight", "customLipHeight",
                "customRimOverhang", "ripRails", "treatedBottom", "mounting", "ceilingHeight", "maxWidth"],
            inputs.Select(i => i.Key));

        // (group, label, min, max, step, default) for each number: TW-D12, TW-D13.
        AssertNumber(inputs, "bays", "Size", "Bays", 1, 8, 1, 4);
        AssertNumber(inputs, "rows", "Size", "Rows", 1, 6, 1, 5);
        AssertNumber(inputs, "gap", "Spacing", "Gap", 0.5m, 4, 0.25m, 1.5m);
        AssertNumber(inputs, "customRimWidth", "Tote", "Rim width", 14, 28, 0.0625m, 20.25m);
        AssertNumber(inputs, "customDepth", "Tote", "Depth", 18, 36, 0.0625m, 30);
        AssertNumber(inputs, "customHeight", "Tote", "Height with lid", 8, 24, 0.0625m, 14.5m);
        AssertNumber(inputs, "customLipHeight", "Tote", "Bottom to underside of lip", 6, 22, 0.0625m, 12.875m);

        var ceiling = Assert.IsType<NumberInput>(inputs.Single(i => i.Key == "ceilingHeight"));
        Assert.True(ceiling.Optional);
        Assert.Null(ceiling.Default);
        Assert.Equal((48m, 144m, 0.5m), (ceiling.Min, ceiling.Max, ceiling.Step));

        var maxWidth = Assert.IsType<NumberInput>(inputs.Single(i => i.Key == "maxWidth"));
        Assert.True(maxWidth.Optional);
        Assert.Null(maxWidth.Default);
        Assert.Equal(("Room", 24m, 240m, 0.5m), (maxWidth.Group, maxWidth.Min, maxWidth.Max, maxWidth.Step));

        // Only the four custom measurements and the rim overhang wait for tote = custom.
        Assert.Equal(["customRimWidth", "customDepth", "customHeight", "customLipHeight", "customRimOverhang"],
            inputs.Where(i => i.VisibleWhen is not null).Select(i => i.Key));
        Assert.All(inputs.Where(i => i.VisibleWhen is not null), i => Assert.Equal(new VisibleWhen("tote", "custom"), i.VisibleWhen));

        var tote = Assert.IsType<CatalogRefInput>(inputs.Single(i => i.Key == "tote"));
        Assert.True(tote.AllowCustom);
        Assert.Equal("greenmade-27", tote.Default);

        Assert.True(Assert.IsType<BoolInput>(inputs.Single(i => i.Key == "ripRails")).Default);
        Assert.True(Assert.IsType<BoolInput>(inputs.Single(i => i.Key == "treatedBottom")).Default);

        var mounting = Assert.IsType<ChoiceInput>(inputs.Single(i => i.Key == "mounting"));
        Assert.Equal([("freestanding", "Free-standing, braced"), ("wall", "Screwed to the wall")],
            mounting.Options.Select(o => (o.Value, o.Label)));
        Assert.Equal("freestanding", mounting.Default);
    }

    [Fact]
    public void ST01_Req4_TheHelpTextIsTheWordingTheStoryGives()
    {
        var inputs = new ToteWallV1().Schema.Inputs.ToDictionary(i => i.Key);

        Assert.Equal("Clear space above the bottom stringer, between totes and under the top stringer.", inputs["gap"].Help);
        Assert.Equal("Rip rails on a table saw", inputs["ripRails"].Label);
        Assert.Equal("Turn off if you don't have a table saw: each rail is a whole 2x4 on edge instead. Uses twice the rail lumber.",
            inputs["ripRails"].Help);
        Assert.Equal("Pressure-treated bottom stringers", inputs["treatedBottom"].Label);
        Assert.Equal("Recommended for garage and basement floors, where concrete holds moisture.", inputs["treatedBottom"].Help);
        Assert.Equal("Mounting", inputs["mounting"].Label);
        Assert.Equal("Free-standing racks get a diagonal brace across the back. Screw the rack to the wall instead if it's tall, or you'd rather not brace it.",
            inputs["mounting"].Help);
        Assert.Equal("Max height", inputs["ceilingHeight"].Label);
        Assert.Equal("Max width", inputs["maxWidth"].Label);
        Assert.All(["customRimWidth", "customDepth", "customHeight", "customLipHeight"],
            key => Assert.Equal("Measure your own tote.", inputs[key].Help));
    }

    [Fact]
    public void ST01_Req5_ACustomToteIsBuiltFromTheFourMeasurements()
    {
        var raw = new Dictionary<string, string>(Default)
        {
            ["tote"] = "custom", ["customRimWidth"] = "19.625", ["customDepth"] = "28.5",
            ["customHeight"] = "15.25", ["customLipHeight"] = "13.25",
        };
        var (inputs, reference) = ToteWallTestKit.Prepare(raw);

        var tote = ToteWallGeometry.ResolveTote(inputs, reference);

        Assert.Equal((19.625m, 28.5m, 15.25m, 13.25m), (tote.RimWidth, tote.Depth, tote.HeightWithLid, tote.LipHeight));
        Assert.Equal(1.25m, tote.RimThickness);   // the rim overhang's default (TW-D13, ST-03)
        Assert.Equal("custom", tote.Id);
    }

    [Fact]
    public void ST01_Req6_ABadLipStopsEveryOtherCheck()
    {
        // TW-GC-10's tote, plus a ceiling the rack could never fit: only the tote error is reported.
        var raw = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-10")).ToDictionary(p => p.Key, p => p.Value);
        raw["ceilingHeight"] = "48";

        var result = ToteWallTestKit.Configure(raw);

        var message = Assert.Single(result.Validation);
        Assert.Equal((ValidationSeverity.Error, "TOTE_LIP_INVALID", "customLipHeight"), (message.Severity, message.Code, message.InputKey));
    }

    [Fact]
    public void ST01_Req6_AllTheMessagesThatApplyComeBackInTheStoryOrder()
    {
        // 8 bays x 6 rows free-standing under a low ceiling: too wide, too tall, too high to reach, tip risk.
        var raw = new Dictionary<string, string>(Default) { ["bays"] = "8", ["rows"] = "6", ["ceilingHeight"] = "60", ["tote"] = "custom",
            ["customRimWidth"] = "24", ["customDepth"] = "18" };

        var result = ToteWallTestKit.Configure(raw);

        // The ceiling is a warning now (CR-07), so it follows the order of the checks: reach, tip, ceiling.
        Assert.Equal(["STRINGER_TOO_LONG", "REACH_HIGH", "TIP_RISK", "CEILING_EXCEEDED"], result.Validation.Select(m => m.Code));
        Assert.Equal(["bays", "rows", "rows", "ceilingHeight"], result.Validation.Select(m => m.InputKey));
    }

    [Fact]
    public void ST01_Req6_TheTreatedStockLimitsTheStringerLengthOnlyWhenTheBottomIsTreated()
    {
        // 5 bays is 114" wide. If treated boards are only sold up to 8 ft, a treated bottom can't be built.
        var shortTreated = ToteWallTestKit.TwoByFourTreated with { LengthsAvailable = [96m] };
        var data = ToteWallTestKit.ReferenceData(shortTreated);
        var raw = new Dictionary<string, string>(Default) { ["bays"] = "5" };

        var treated = ToteWallTestKit.Configure(raw, data);
        var untreated = ToteWallTestKit.Configure(new Dictionary<string, string>(raw) { ["treatedBottom"] = "false" }, data);

        var error = Assert.Single(treated.Validation, m => m.Code == "STRINGER_TOO_LONG");
        Assert.Equal(96m, error.Values["longestBoard"]);
        Assert.Contains("longest board (8')", error.Message, StringComparison.Ordinal); // DF003_AC3
        Assert.DoesNotContain(untreated.Validation, m => m.Code == "STRINGER_TOO_LONG");
    }

    [Fact]
    public void ST01_Req6_ARackExactlyAsWideAsTheLongestBoardIsFine()
    {
        // 8 bays of a 21" opening is 181 1/2". With boards sold exactly that long it fits; 1/16" shorter, it doesn't.
        var raw = new Dictionary<string, string>(Default) { ["bays"] = "8" };
        var exact = BoardsUpTo(181.5m);
        var tooShort = BoardsUpTo(181.4375m);

        var (inputs, reference) = ToteWallTestKit.Prepare(raw, exact);
        Assert.Equal(181.5m, ToteWallGeometry.From(inputs, reference).OverallWidth);
        Assert.DoesNotContain(ToteWallTestKit.Configure(raw, exact).Validation, m => m.Code == "STRINGER_TOO_LONG");
        Assert.Contains(ToteWallTestKit.Configure(raw, tooShort).Validation, m => m.Code == "STRINGER_TOO_LONG");

        static InMemoryReferenceDataProvider BoardsUpTo(decimal longest) => new(
            [InMemoryReferenceDataProvider.Greenmade27],
            [InMemoryReferenceDataProvider.TwoByFour with { LengthsAvailable = [96m, longest], Offers = InMemoryReferenceDataProvider.PricedAt(96m, longest) },
                ToteWallTestKit.TwoByFourTreated with { LengthsAvailable = [96m, longest], Offers = InMemoryReferenceDataProvider.PricedAt(96m, longest) }]);
    }

    private static void AssertNumber(IReadOnlyList<InputDefinition> inputs, string key, string group, string label,
        decimal min, decimal max, decimal step, decimal @default)
    {
        var input = Assert.IsType<NumberInput>(inputs.Single(i => i.Key == key));
        Assert.Equal((group, label, min, max, step, (decimal?)@default), (input.Group, input.Label, input.Min, input.Max, input.Step, input.Default));
    }
}

using Plans.Core.Inputs;
using static Plans.Core.Tests.Inputs.SampleSchema;

namespace Plans.Core.Tests.Inputs;

/// <summary>EP-Plan-Engine/ST-04 Req 4 and AC2–AC4, AC8, AC9, AC11: normalizing raw values.</summary>
public class InputNormalizerTests
{
    private static RawInputs WithDrawers(params Dictionary<string, string>[] items) =>
        new() { Groups = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> { ["drawers"] = Items(items) } };

    [Fact]
    public void ST04_AC2_EmptyRawGivesEveryVisibleInputItsDefaultAndNoNotices()
    {
        var (inputs, notices) = Normalize(RawInputs.Empty);

        Assert.Empty(notices);
        Assert.Equal(5m, inputs.GetNumber("bays"));
        Assert.Equal(5, inputs.GetCount("bays"));
        Assert.Equal(0.75m, inputs.GetNumber("gap"));
        Assert.Equal("greenmade-27", inputs.GetCatalogRef("tote"));
        Assert.True(inputs.GetBool("ripRails"));
        Assert.Equal("natural", inputs.GetChoice("finish"));
        Assert.Null(inputs.GetNumber("ceilingHeight"));

        var drawers = inputs.GetGroup("drawers");
        Assert.Equal(2, drawers.Count);
        Assert.All(drawers, d =>
        {
            Assert.Equal(4m, d.GetNumber("height"));
            Assert.False(d.GetBool("divided"));
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ST04_Req4_2_EmptyValueIsTreatedAsMissing(string empty)
    {
        var (inputs, notices) = Normalize(("gap", empty), ("finish", empty), ("ceilingHeight", empty));

        Assert.Empty(notices);
        Assert.Equal(0.75m, inputs.GetNumber("gap"));
        Assert.Equal("natural", inputs.GetChoice("finish"));
        Assert.Null(inputs.GetNumber("ceilingHeight"));
    }

    [Fact]
    public void ST04_AC3_QuarterStepInputSnapsWithOneNotice()
    {
        var (inputs, notices) = Normalize(("gap", "0.8"));

        Assert.Equal(0.75m, inputs.GetNumber("gap"));
        var notice = Assert.Single(notices);
        Assert.Equal(("gap", InputNoticeKind.Snapped, "0.8", "0.75"),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
        Assert.Contains("3/4\"", notice.Message);
    }

    [Theory]
    [InlineData("9", "8")]
    [InlineData("0", "1")]
    [InlineData("-3", "1")]
    public void ST04_Req4_4_OutOfRangeNumberIsClampedWithANotice(string raw, string used)
    {
        var (inputs, notices) = Normalize(("bays", raw));

        Assert.Equal(decimal.Parse(used), inputs.GetNumber("bays"));
        var notice = Assert.Single(notices);
        Assert.Equal(("bays", InputNoticeKind.Clamped, raw, used),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
    }

    [Theory]
    [InlineData("0.75")]
    [InlineData("0.750")]
    [InlineData(".75")]
    [InlineData(" 0.75 ")]
    public void ST04_Req4_4_ValueAlreadyOnTheGridGivesNoNotice(string raw)
    {
        var (inputs, notices) = Normalize(("gap", raw));

        Assert.Empty(notices);
        Assert.Equal(0.75m, inputs.GetNumber("gap"));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1,5")]      // invariant culture: comma isn't a decimal point
    [InlineData("1e2")]
    [InlineData("5 bays")]
    public void ST04_AC4_UnparseableNumberUsesTheDefaultWithAnInvalidNotice(string raw)
    {
        var (inputs, notices) = Normalize(("bays", raw));

        Assert.Equal(5, inputs.GetCount("bays"));
        var notice = Assert.Single(notices);
        Assert.Equal(("bays", InputNoticeKind.Invalid, raw, "5"),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
    }

    [Fact]
    public void ST04_Req4_3_UnparseableOptionalNumberIsLeftUnsetWithAnInvalidNotice()
    {
        var (inputs, notices) = Normalize(("ceilingHeight", "tall"));

        Assert.Null(inputs.GetNumber("ceilingHeight"));
        var notice = Assert.Single(notices);
        Assert.Equal(("ceilingHeight", InputNoticeKind.Invalid, "tall", (string?)null),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
    }

    [Fact]
    public void ST04_Req4_4_OptionalNumberThatIsSentIsSnapped()
    {
        var (inputs, notices) = Normalize(("ceilingHeight", "96.3"));

        Assert.Equal(96.5m, inputs.GetNumber("ceilingHeight"));
        Assert.Equal(InputNoticeKind.Snapped, Assert.Single(notices).Kind);
    }

    [Fact]
    public void ST04_Req4_3_UnknownChoiceUsesTheDefaultWithAnInvalidNotice()
    {
        var (inputs, notices) = Normalize(("finish", "Painted"));   // values are case-sensitive

        Assert.Equal("natural", inputs.GetChoice("finish"));
        var notice = Assert.Single(notices);
        Assert.Equal(("finish", InputNoticeKind.Invalid, "Painted", "natural"),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
    }

    [Fact]
    public void ST04_Req4_ValidChoiceIsUsed()
    {
        var (inputs, notices) = Normalize(("finish", "painted"));

        Assert.Empty(notices);
        Assert.Equal("painted", inputs.GetChoice("finish"));
    }

    [Theory]
    [InlineData("false", false)]
    [InlineData("False", false)]
    [InlineData("TRUE", true)]
    public void ST04_Req4_BoolsParseTrueAndFalseIgnoringCase(string raw, bool expected)
    {
        var (inputs, notices) = Normalize(("ripRails", raw));

        Assert.Empty(notices);
        Assert.Equal(expected, inputs.GetBool("ripRails"));
    }

    [Theory]
    [InlineData("yes")]
    [InlineData("1")]
    public void ST04_Req4_3_UnparseableBoolUsesTheDefaultWithAnInvalidNotice(string raw)
    {
        var (inputs, notices) = Normalize(("ripRails", raw));

        Assert.True(inputs.GetBool("ripRails"));
        var notice = Assert.Single(notices);
        Assert.Equal(("ripRails", InputNoticeKind.Invalid, raw, "true"),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
    }

    [Fact]
    public void ST04_AC8_UnknownKeyIsIgnoredWithANotice()
    {
        var (inputs, notices) = Normalize(("foo", "1"));

        var notice = Assert.Single(notices);
        Assert.Equal(("foo", InputNoticeKind.Ignored, "1", (string?)null),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
        Assert.DoesNotContain("foo", inputs.ToCanonical().Keys);
        Assert.Throws<ArgumentException>(() => inputs.GetNumber("foo"));
    }

    [Fact]
    public void ST04_AC8_UnknownGroupIsIgnoredWithANotice()
    {
        var raw = new RawInputs
        {
            Groups = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> { ["bins"] = Items([]) },
        };

        var notice = Assert.Single(Normalize(raw).Notices);
        Assert.Equal(("bins", InputNoticeKind.Ignored), (notice.InputKey, notice.Kind));
    }

    [Fact]
    public void ST04_AC11_CatalogIdNotOfferedUsesTheDefaultWithAnInvalidNotice()
    {
        var (inputs, notices) = Normalize(("tote", "sterilite-27"));

        Assert.Equal("greenmade-27", inputs.GetCatalogRef("tote"));
        var notice = Assert.Single(notices);
        Assert.Equal(("tote", InputNoticeKind.Invalid, "sterilite-27", "greenmade-27"),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
    }

    [Fact]
    public void ST04_Req4_OfferedCatalogIdIsUsed()
    {
        var (inputs, notices) = Normalize(("tote", "hdx-27"));

        Assert.Empty(notices);
        Assert.Equal("hdx-27", inputs.GetCatalogRef("tote"));
    }

    [Fact]
    public void ST04_Req4_3_CustomWithoutAllowCustomIsInvalid()
    {
        var tote = SampleSchema.Tote with { AllowCustom = false };
        var schema = new InputSchema([tote]);

        var (inputs, notices) = InputNormalizer.Normalize(schema, Raw(("tote", "custom")), Catalogs);

        Assert.Equal("greenmade-27", inputs.GetCatalogRef("tote"));
        Assert.Equal(InputNoticeKind.Invalid, Assert.Single(notices).Kind);
    }

    [Fact]
    public void ST04_Req4_MissingCatalogOptionsIsAProgrammingError()
    {
        Assert.Throws<ArgumentException>(() => InputNormalizer.Normalize(Create(), RawInputs.Empty, CatalogOptions.Empty));
    }

    [Fact]
    public void ST04_Req4_SchemaThatFailsTheSelfCheckIsAProgrammingError()
    {
        var broken = new InputSchema([SampleSchema.Bays, SampleSchema.Bays]);

        Assert.Throws<InvalidOperationException>(() => InputNormalizer.Normalize(broken, RawInputs.Empty, Catalogs));
    }

    // ---- hidden inputs (PE-D10) ----

    [Fact]
    public void ST04_AC5_HiddenInputsAreDroppedWithNoNotices()
    {
        var (inputs, notices) = Normalize(("tote", "greenmade-27"), ("customDepth", "28"), ("customHeight", "junk"));

        Assert.Empty(notices);
        Assert.DoesNotContain(inputs.ToCanonical().Keys, k => k.StartsWith("custom", StringComparison.Ordinal));
        Assert.Throws<InvalidOperationException>(() => inputs.GetNumber("customDepth"));
        Assert.Throws<InvalidOperationException>(() => inputs.GetNumber("customHeight"));
    }

    [Fact]
    public void ST04_AC5_InputsHiddenByAnInvalidReferenceAreDroppedToo()
    {
        // tote falls back to its default (a preset), so the custom inputs stay hidden.
        var (inputs, notices) = Normalize(("tote", "nope"), ("customDepth", "28"));

        Assert.Equal("tote", Assert.Single(notices).InputKey);
        Assert.Throws<InvalidOperationException>(() => inputs.GetNumber("customDepth"));
    }

    [Fact]
    public void ST04_AC6_CustomToteRevealsTheCustomInputsWithDefaults()
    {
        var (inputs, notices) = Normalize(("tote", "custom"), ("customDepth", "28.1"));

        Assert.Equal("custom", inputs.GetCatalogRef("tote"));
        Assert.Equal(28m, inputs.GetNumber("customDepth"));
        Assert.Equal(14.5m, inputs.GetNumber("customHeight"));
        var notice = Assert.Single(notices);
        Assert.Equal(("customDepth", InputNoticeKind.Snapped), (notice.InputKey, notice.Kind));
    }

    [Fact]
    public void ST04_CRD_InputHiddenBehindAHiddenInputIsHidden()
    {
        var mode = new ChoiceInput
        {
            Key = "mode", Label = "Mode", Group = "G", Order = 1,
            Options = [new("simple", "Simple"), new("advanced", "Advanced")], Default = "simple",
        };
        var level = new ChoiceInput
        {
            Key = "level", Label = "Level", Group = "G", Order = 2, VisibleWhen = new("mode", "advanced"),
            Options = [new("one", "One"), new("two", "Two")], Default = "two",
        };
        var detail = new BoolInput { Key = "detail", Label = "Detail", Group = "G", Order = 3, VisibleWhen = new("level", "two"), Default = true };
        var schema = new InputSchema([mode, level, detail]);

        var (inputs, notices) = InputNormalizer.Normalize(schema, Raw(("level", "one"), ("detail", "false")), CatalogOptions.Empty);

        Assert.Empty(notices);
        Assert.Equal(["mode"], inputs.ToCanonical().Keys);
    }

    // ---- repeating groups (PE-D11) ----

    [Fact]
    public void ST04_AC9_ExtraItemsAreTruncatedWithAClampedNotice()
    {
        var raw = WithDrawers(new Dictionary<string, string> { ["height"] = "3" }, new() { ["height"] = "4" }, new() { ["height"] = "5" }, new() { ["height"] = "6" });

        var (inputs, notices) = Normalize(raw);

        Assert.Equal([3m, 4m, 5m], inputs.GetGroup("drawers").Select(d => d.GetNumber("height")));
        var notice = Assert.Single(notices);
        Assert.Equal(("drawers", InputNoticeKind.Clamped, "4", "3"),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
    }

    [Fact]
    public void ST04_AC9_BadItemFieldIsNoticedWithItsItemKey()
    {
        var raw = WithDrawers(new Dictionary<string, string> { ["height"] = "3" }, new() { ["height"] = "3", ["divided"] = "true" }, new() { ["height"] = "tall" });

        var (inputs, notices) = Normalize(raw);

        var notice = Assert.Single(notices);
        Assert.Equal(("drawers[2].height", InputNoticeKind.Invalid, "tall", "4"),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
        var drawers = inputs.GetGroup("drawers");
        Assert.Equal(4m, drawers[2].GetNumber("height"));
        Assert.Equal(2, drawers[1].GetCount("dividers"));                                // visible: default
        Assert.Throws<InvalidOperationException>(() => drawers[0].GetCount("dividers"));  // hidden
    }

    [Fact]
    public void ST04_Req4_6_ItemFieldsSnapAndUnknownItemFieldsAreIgnored()
    {
        var raw = WithDrawers(new Dictionary<string, string> { ["height"] = "3.1", ["colour"] = "red" });

        var notices = Normalize(raw).Notices;

        Assert.Equal(
            [("drawers[0].height", InputNoticeKind.Snapped), ("drawers[0].colour", InputNoticeKind.Ignored)],
            notices.Select(n => (n.InputKey, n.Kind)));
    }

    [Fact]
    public void ST04_Req4_6_HiddenItemFieldsAreDroppedWithNoNotices()
    {
        var raw = WithDrawers(new Dictionary<string, string> { ["divided"] = "false", ["dividers"] = "junk" });

        var (inputs, notices) = Normalize(raw);

        Assert.Empty(notices);
        Assert.DoesNotContain("drawers[0].dividers", inputs.ToCanonical().Keys);
    }

    [Fact]
    public void ST04_Req4_6_MissingItemsArePaddedFromDefaultsWithAClampedNotice()
    {
        var schema = new InputSchema([SampleSchema.Drawers with { MinItems = 3, DefaultItems = 3 }]);
        var raw = WithDrawers(new Dictionary<string, string> { ["height"] = "6" });

        var (inputs, notices) = InputNormalizer.Normalize(schema, raw, CatalogOptions.Empty);

        Assert.Equal([6m, 4m, 4m], inputs.GetGroup("drawers").Select(d => d.GetNumber("height")));
        var notice = Assert.Single(notices);
        Assert.Equal(("drawers", InputNoticeKind.Clamped, "1", "3"),
            (notice.InputKey, notice.Kind, notice.RawValue, notice.UsedValue));
    }

    [Fact]
    public void ST04_Req4_2_EmptyItemListIsTreatedAsMissing()
    {
        var (inputs, notices) = Normalize(WithDrawers());

        Assert.Empty(notices);
        Assert.Equal(2, inputs.GetGroup("drawers").Count);
    }

    [Fact]
    public void ST04_Req4_GroupSentAsASingleValueIsInvalid()
    {
        var (inputs, notices) = Normalize(("drawers", "3"));

        var notice = Assert.Single(notices);
        Assert.Equal(("drawers", InputNoticeKind.Invalid, "3"), (notice.InputKey, notice.Kind, notice.RawValue));
        Assert.Equal(2, inputs.GetGroup("drawers").Count);
    }

    [Fact]
    public void ST04_Req4_SingleValueSentAsAListIsInvalid()
    {
        var raw = new RawInputs
        {
            Values = new Dictionary<string, string> { ["gap"] = "0.5" },
            Groups = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> { ["gap"] = Items([]) },
        };

        var (inputs, notices) = Normalize(raw);

        Assert.Equal(0.5m, inputs.GetNumber("gap"));
        var notice = Assert.Single(notices);
        Assert.Equal(("gap", InputNoticeKind.Invalid), (notice.InputKey, notice.Kind));
    }

    [Fact]
    public void ST04_Req4_HiddenGroupIsDroppedWithNoNotices()
    {
        var drawers = SampleSchema.Drawers with { VisibleWhen = new("ripRails", "false") };
        var schema = new InputSchema([SampleSchema.RipRails, drawers]);
        var raw = WithDrawers(new Dictionary<string, string> { ["height"] = "junk" }, new(), new(), new());

        var (inputs, notices) = InputNormalizer.Normalize(schema, raw, CatalogOptions.Empty);

        Assert.Empty(notices);
        Assert.Throws<InvalidOperationException>(() => inputs.GetGroup("drawers"));
    }

    [Fact]
    public void ST04_CRD_VisibleWhenComparesCanonicalStringsOrdinally()
    {
        var flag = new BoolInput { Key = "flag", Label = "Flag", Group = "G", Order = 1, Default = false };
        var extra = new BoolInput { Key = "extra", Label = "Extra", Group = "G", Order = 2, VisibleWhen = new("flag", "true"), Default = true };
        var schema = new InputSchema([flag, extra]);

        // "TRUE" normalizes to true, whose canonical text "true" matches.
        var inputs = InputNormalizer.Normalize(schema, Raw(("flag", "TRUE")), CatalogOptions.Empty).Inputs;

        Assert.True(inputs.GetBool("extra"));
    }

    // Code review: an empty value under a group's key is "missing", not a shape mismatch.
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void ST04_Req4_2_EmptyValueForAGroupIsMissingWithNoNotice(string empty)
    {
        var (inputs, notices) = Normalize(("drawers", empty));

        Assert.Empty(notices);
        Assert.Equal(2, inputs.GetGroup("drawers").Count);
    }

    // Code review: a step that isn't a whole number of sixteenths can't be shown as a tape-measure fraction.
    [Fact]
    public void ST04_Req4_4_NoticeShowsDecimalsWhenTheStepIsNotInSixteenths()
    {
        var tenths = new NumberInput
        {
            Key = "t", Label = "T", Group = "G", Order = 1, Unit = NumberUnit.Inches, Min = 0, Max = 1, Step = 0.1m, Default = 0,
        };

        var notice = Assert.Single(InputNormalizer.Normalize(new InputSchema([tenths]), Raw(("t", "0.33")), CatalogOptions.Empty).Notices);

        Assert.Equal("T: 0.33 was moved to the nearest 0.1\" step: 0.3\".", notice.Message);
    }

    // ---- notice order ----

    [Fact]
    public void ST04_Req4_NoticesComeInSchemaOrderThenUnknownKeysSorted()
    {
        var raw = new RawInputs
        {
            Values = new Dictionary<string, string>
            {
                ["zeta"] = "1", ["finish"] = "x", ["alpha"] = "1", ["gap"] = "0.8", ["bays"] = "abc",
            },
            Groups = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>
            {
                ["drawers"] = Items(new Dictionary<string, string> { ["height"] = "1" }),
            },
        };

        var keys = Normalize(raw).Notices.Select(n => n.InputKey);

        Assert.Equal(["bays", "gap", "finish", "drawers[0].height", "alpha", "zeta"], keys);
    }

    // ---- absurd raw values never crash ----

    [Theory]
    [InlineData("79228162514264337593543950335")]
    [InlineData("-79228162514264337593543950335")]
    [InlineData("99999999999999999999999999999999")]   // too big for decimal: unparseable
    public void ST04_Req4_AbsurdNumbersAreClampedOrInvalidNotThrown(string raw)
    {
        var notice = Assert.Single(Normalize(("gap", raw)).Notices);

        Assert.Contains(notice.Kind, new[] { InputNoticeKind.Clamped, InputNoticeKind.Invalid });
    }
}

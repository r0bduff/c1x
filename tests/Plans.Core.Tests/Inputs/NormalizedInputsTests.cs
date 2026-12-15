using Plans.Core.Inputs;
using static Plans.Core.Tests.Inputs.SampleSchema;

namespace Plans.Core.Tests.Inputs;

/// <summary>EP-Plan-Engine/ST-04 Req 5, Req 6 and AC5, AC7, AC10: typed access and canonical form.</summary>
public class NormalizedInputsTests
{
    [Fact]
    public void ST04_AC7_UnsetOptionalNumberIsNullAndOmittedFromCanonical()
    {
        var inputs = Normalize(RawInputs.Empty).Inputs;

        Assert.Null(inputs.GetNumber("ceilingHeight"));
        Assert.DoesNotContain("ceilingHeight", inputs.ToCanonical().Keys);
    }

    [Fact]
    public void ST04_AC7_SetOptionalNumberAppearsInCanonical()
    {
        var inputs = Normalize(("ceilingHeight", "96")).Inputs;

        Assert.Equal("96", inputs.ToCanonical()["ceilingHeight"]);
    }

    [Fact]
    public void ST04_AC5_HiddenInputsAreOmittedFromCanonical()
    {
        var canonical = Normalize(("tote", "greenmade-27"), ("customDepth", "28"), ("customHeight", "14")).Inputs.ToCanonical();

        Assert.DoesNotContain("customDepth", canonical.Keys);
        Assert.DoesNotContain("customHeight", canonical.Keys);
    }

    [Fact]
    public void ST04_Req6_CanonicalFormOfTheDefaults()
    {
        var canonical = Normalize(RawInputs.Empty).Inputs.ToCanonical();

        Assert.Equal(
        [
            new("bays", "5"),
            new("drawers[0].divided", "false"),
            new("drawers[0].height", "4"),
            new("drawers[1].divided", "false"),
            new("drawers[1].height", "4"),
            new("finish", "natural"),
            new("gap", "0.75"),
            new("ripRails", "true"),
            new("tote", "greenmade-27"),
        ], canonical.ToList());
    }

    [Fact]
    public void PlanPageST03_AC3_InchInputsAlsoReadAsATapeMeasureDoes()
    {
        // Inch numbers only (group fields too), through the one formatter; counts, choices, bools and unset optionals
        // have no text. The canonical form is unchanged.
        var inputs = Normalize(("gap", "1.5"), ("tote", "custom"), ("customDepth", "28.25")).Inputs;

        Assert.Equal(
        [
            new("customDepth", "28 1/4"),
            new("customHeight", "14 1/2"),
            new("drawers[0].height", "4"),
            new("drawers[1].height", "4"),
            new("gap", "1 1/2"),
        ], inputs.ToInchText().ToList());
        Assert.Equal("1.5", inputs.ToCanonical()["gap"]);
    }

    [Fact]
    public void ST04_Req6_KeysAreSortedOrdinally()
    {
        // Ordinal puts upper case before lower case: "customDepth" < "customHeight" < "drawers…"
        var canonical = Normalize(("tote", "custom")).Inputs.ToCanonical();

        Assert.Equal(canonical.Keys.Order(StringComparer.Ordinal), canonical.Keys);
        Assert.Equal("30", canonical["customDepth"]);
        Assert.Equal("14.5", canonical["customHeight"]);
    }

    [Fact]
    public void ST04_Req6_GroupFieldsAreFlattenedWithZeroBasedIndexes()
    {
        var raw = new RawInputs
        {
            Groups = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>
            {
                ["drawers"] = Items(new Dictionary<string, string> { ["height"] = "3.50" }, new() { ["height"] = "5", ["divided"] = "TRUE", ["dividers"] = "3" }),
            },
        };

        var canonical = Normalize(raw).Inputs.ToCanonical();

        Assert.Equal("3.5", canonical["drawers[0].height"]);
        Assert.Equal("false", canonical["drawers[0].divided"]);
        Assert.DoesNotContain("drawers[0].dividers", canonical.Keys);
        Assert.Equal("true", canonical["drawers[1].divided"]);
        Assert.Equal("3", canonical["drawers[1].dividers"]);
    }

    [Fact]
    public void ST04_AC10_KeyOrderAndNumberSpellingDoNotChangeTheCanonicalForm()
    {
        var first = new RawInputs
        {
            Values = new Dictionary<string, string> { ["gap"] = "0.750", ["bays"] = "6", ["ripRails"] = "false", ["ceilingHeight"] = "96.0" },
        };
        var second = new RawInputs
        {
            Values = new Dictionary<string, string> { ["ceilingHeight"] = "96", ["ripRails"] = "False", ["bays"] = "6.00", ["gap"] = ".75" },
        };

        var a = Normalize(first);
        var b = Normalize(second);

        Assert.Empty(a.Notices);
        Assert.Empty(b.Notices);
        Assert.Equal(a.Inputs.ToCanonical().ToList(), b.Inputs.ToCanonical().ToList());
        Assert.Equal("0.75", a.Inputs.ToCanonical()["gap"]);
        Assert.Equal("6", a.Inputs.ToCanonical()["bays"]);
    }

    [Fact]
    public void ST04_AC10_SnappedValuesHaveNoTrailingZeros()
    {
        // 0.8 snaps to Min + 3 × 0.25; whatever scale the arithmetic leaves, canonical is "0.75".
        Assert.Equal("0.75", Normalize(("gap", "0.80")).Inputs.ToCanonical()["gap"]);
        Assert.Equal("0", Normalize(("gap", "-0.0")).Inputs.ToCanonical()["gap"]);
    }

    [Fact]
    public void ST04_Req6_CanonicalIsReadOnly()
    {
        var canonical = Normalize(RawInputs.Empty).Inputs.ToCanonical();

        Assert.False(canonical is IDictionary<string, string> { IsReadOnly: false });
    }

    [Fact]
    public void ST04_Req6_CanonicalFormRoundTrips()
    {
        // Without the group: turning "drawers[0].height" back into items is HTTP binding (ST-08).
        var schema = new InputSchema([Gap, Bays, Tote, CustomDepth, CustomHeight, RipRails, Finish, CeilingHeight]);
        var once = InputNormalizer.Normalize(schema, Raw(("tote", "custom"), ("gap", "1.3"), ("customDepth", "20.1")), Catalogs)
            .Inputs.ToCanonical();

        var twice = InputNormalizer.Normalize(schema, new RawInputs { Values = once.ToDictionary() }, Catalogs);

        Assert.Empty(twice.Notices);
        Assert.Equal(once.ToList(), twice.Inputs.ToCanonical().ToList());
    }

    // ---- typed access (Req 5) ----

    [Fact]
    public void ST04_Req5_AskingForAnUndeclaredKeyIsAProgrammingError()
    {
        var inputs = Normalize(RawInputs.Empty).Inputs;

        Assert.Throws<ArgumentException>(() => inputs.GetNumber("nope"));
        Assert.Throws<ArgumentException>(() => inputs.GetCount("nope"));
        Assert.Throws<ArgumentException>(() => inputs.GetChoice("nope"));
        Assert.Throws<ArgumentException>(() => inputs.GetBool("nope"));
        Assert.Throws<ArgumentException>(() => inputs.GetCatalogRef("nope"));
        Assert.Throws<ArgumentException>(() => inputs.GetGroup("nope"));
    }

    [Fact]
    public void ST04_Req5_AskingForAHiddenKeyIsAProgrammingError()
    {
        var inputs = Normalize(RawInputs.Empty).Inputs;

        Assert.Throws<InvalidOperationException>(() => inputs.GetNumber("customDepth"));
    }

    [Fact]
    public void ST04_Req5_AskingForTheWrongTypeIsAProgrammingError()
    {
        var inputs = Normalize(RawInputs.Empty).Inputs;

        Assert.Throws<InvalidOperationException>(() => inputs.GetNumber("finish"));
        Assert.Throws<InvalidOperationException>(() => inputs.GetChoice("tote"));
        Assert.Throws<InvalidOperationException>(() => inputs.GetCatalogRef("finish"));
        Assert.Throws<InvalidOperationException>(() => inputs.GetBool("bays"));
        Assert.Throws<InvalidOperationException>(() => inputs.GetGroup("bays"));
        Assert.Throws<InvalidOperationException>(() => inputs.GetCount("gap"));   // inches, not a count
    }

    [Fact]
    public void ST04_Req5_GetCountOnAnUnsetOptionalCountIsAProgrammingError()
    {
        var shelves = new NumberInput
        {
            Key = "shelves", Label = "Shelves", Group = "G", Order = 1,
            Unit = NumberUnit.Count, Min = 1, Max = 5, Step = 1, Optional = true,
        };
        var inputs = InputNormalizer.Normalize(new InputSchema([shelves]), RawInputs.Empty, CatalogOptions.Empty).Inputs;

        Assert.Null(inputs.GetNumber("shelves"));
        Assert.Throws<InvalidOperationException>(() => inputs.GetCount("shelves"));
    }
}

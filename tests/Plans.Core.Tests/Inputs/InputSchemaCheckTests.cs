using Plans.Core.Inputs;

namespace Plans.Core.Tests.Inputs;

/// <summary>EP-Plan-Engine/ST-04 Req 2 and AC1: the schema self-check.</summary>
public class InputSchemaCheckTests
{
    private static NumberInput Number(string key, int order, decimal min = 0, decimal max = 10, decimal step = 0.25m,
        decimal? @default = 1, NumberUnit unit = NumberUnit.Inches) => new()
    {
        Key = key, Label = key, Group = "G", Order = order,
        Unit = unit, Min = min, Max = max, Step = step, Default = @default,
    };

    private static ChoiceInput Choice(string key, int order, string @default = "a") => new()
    {
        Key = key, Label = key, Group = "G", Order = order,
        Options = [new("a", "A"), new("b", "B")], Default = @default,
    };

    private static RepeatingGroupInput Group(string key, int order, int min, int max, int @default,
        params InputDefinition[] items) => new()
    {
        Key = key, Label = key, Group = "G", Order = order,
        MinItems = min, MaxItems = max, DefaultItems = @default,
        Items = items.Length > 0 ? items : [Number("height", 1)],
    };

    private static IReadOnlyList<SchemaProblem> Check(params InputDefinition[] inputs) => new InputSchema(inputs).Check();

    private static void AssertOnlyProblem(IReadOnlyList<SchemaProblem> problems, string key, SchemaProblemKind kind)
    {
        var problem = Assert.Single(problems);
        Assert.Equal(key, problem.InputKey);
        Assert.Equal(kind, problem.Kind);
        Assert.False(string.IsNullOrWhiteSpace(problem.Message));
    }

    [Fact]
    public void ST04_AC1_ValidSchemaReportsNoProblems()
    {
        Assert.Empty(SampleSchema.Create().Check());
    }

    [Fact]
    public void ST04_AC1_SchemaWithEveryProblemReportsEach()
    {
        var schema = new InputSchema(
        [
            Number("dup", 1),
            Number("dup", 2),
            Number("seeMissing", 3) with { VisibleWhen = new("nowhere", "1") },
            Choice("pick", 4),
            Number("seeImpossible", 5) with { VisibleWhen = new("pick", "zebra") },
            Number("seeLater", 6) with { VisibleWhen = new("later", "a") },
            Choice("later", 7),
            Number("offGridDefault", 8, @default: 1.1m),
            Number("offGridMax", 9, max: 10.1m),
            Number("minAboveMax", 10, min: 5, max: 4, @default: 4),
            Number("defaultTooHigh", 11, @default: 11),
            Choice("badChoice", 12, @default: "c"),
            Group("tooFewMax", 13, min: 3, max: 2, @default: 2),
        ]);

        var problems = schema.Check().Select(p => (p.InputKey, p.Kind)).ToList();

        Assert.Equal(
        [
            ("dup", SchemaProblemKind.DuplicateKey),
            ("seeMissing", SchemaProblemKind.VisibleWhenMissingKey),
            ("seeImpossible", SchemaProblemKind.VisibleWhenImpossibleValue),
            ("seeLater", SchemaProblemKind.VisibleWhenNotEarlier),
            ("offGridDefault", SchemaProblemKind.OffStepGrid),
            ("offGridMax", SchemaProblemKind.OffStepGrid),
            ("minAboveMax", SchemaProblemKind.MinGreaterThanMax),
            ("defaultTooHigh", SchemaProblemKind.DefaultOutOfRange),
            ("badChoice", SchemaProblemKind.ChoiceDefaultNotAnOption),
            ("tooFewMax", SchemaProblemKind.MinItemsGreaterThanMaxItems),
        ], problems);
    }

    // ---- each Req 2 item on its own ----

    [Fact]
    public void ST04_Req2_DuplicateKey()
    {
        AssertOnlyProblem(Check(Number("a", 1), Choice("a", 2)), "a", SchemaProblemKind.DuplicateKey);
    }

    [Fact]
    public void ST04_Req2_VisibleWhenNamesMissingKey()
    {
        AssertOnlyProblem(Check(Number("a", 1) with { VisibleWhen = new("b", "1") }),
            "a", SchemaProblemKind.VisibleWhenMissingKey);
    }

    [Theory]
    [InlineData("zebra")]          // not an option
    [InlineData("A")]              // labels aren't values; values are case-sensitive
    public void ST04_Req2_VisibleWhenImpossibleChoiceValue(string value)
    {
        AssertOnlyProblem(Check(Choice("c", 1), Number("a", 2) with { VisibleWhen = new("c", value) }),
            "a", SchemaProblemKind.VisibleWhenImpossibleValue);
    }

    // Compared ordinally with the canonical form, so "True" can never match "true" (CR-D, pending PE-G1).
    [Theory]
    [InlineData("yes")]
    [InlineData("1")]
    [InlineData("True")]
    public void ST04_Req2_VisibleWhenImpossibleBoolValue(string value)
    {
        var flag = new BoolInput { Key = "flag", Label = "Flag", Group = "G", Order = 1, Default = false };

        AssertOnlyProblem(Check(flag, Number("a", 2) with { VisibleWhen = new("flag", value) }),
            "a", SchemaProblemKind.VisibleWhenImpossibleValue);
    }

    // CR-D (pending PE-G1): VisibleWhen may depend only on a Choice, Bool or CatalogRef input.
    [Fact]
    public void ST04_CRD_VisibleWhenOnANumberIsNotSupported()
    {
        AssertOnlyProblem(Check(Number("n", 1), Number("a", 2) with { VisibleWhen = new("n", "2") }),
            "a", SchemaProblemKind.VisibleWhenUnsupportedType);
    }

    [Fact]
    public void ST04_Req2_VisibleWhenCustomWithoutAllowCustomIsImpossible()
    {
        var tote = new CatalogRefInput { Key = "tote", Label = "Tote", Group = "G", Order = 1, Catalog = "totes", Default = "x" };

        AssertOnlyProblem(Check(tote, Number("a", 2) with { VisibleWhen = new("tote", CatalogRefInput.Custom) }),
            "a", SchemaProblemKind.VisibleWhenImpossibleValue);
    }

    [Fact]
    public void ST04_CRD_VisibleWhenOnARepeatingGroupIsNotSupported()
    {
        AssertOnlyProblem(Check(Group("g", 1, 0, 2, 1), Number("a", 2) with { VisibleWhen = new("g", "1") }),
            "a", SchemaProblemKind.VisibleWhenUnsupportedType);
    }

    [Theory]
    [InlineData(2)]    // same Order: not earlier
    [InlineData(3)]    // later
    public void ST04_Req2_VisibleWhenMustReferenceAnEarlierInput(int referencedOrder)
    {
        AssertOnlyProblem(Check(Number("a", 2) with { VisibleWhen = new("b", "a") }, Choice("b", referencedOrder)),
            "a", SchemaProblemKind.VisibleWhenNotEarlier);
    }

    [Fact]
    public void ST04_Req2_VisibleWhenOnItselfIsNotEarlier()
    {
        AssertOnlyProblem(Check(Choice("a", 1) with { VisibleWhen = new("a", "a") }),
            "a", SchemaProblemKind.VisibleWhenNotEarlier);
    }

    [Fact]
    public void ST04_Req2_DefaultOffGridAnchoredAtMin()
    {
        // Grid 0.1, 0.35, 0.6, … : 1 is a quarter but not on this grid.
        AssertOnlyProblem(Check(Number("a", 1, min: 0.1m, max: 5.1m, @default: 1)), "a", SchemaProblemKind.OffStepGrid);
        Assert.Empty(Check(Number("a", 1, min: 0.1m, max: 5.1m, @default: 1.1m)));
    }

    [Fact]
    public void ST04_Req2_MaxOffGridIsReportedNotThrown()
    {
        // StepRange throws for this; the self-check must report it instead.
        AssertOnlyProblem(Check(Number("a", 1, max: 10.1m)), "a", SchemaProblemKind.OffStepGrid);
    }

    [Fact]
    public void ST04_Req2_MinGreaterThanMax()
    {
        AssertOnlyProblem(Check(Number("a", 1, min: 5, max: 4, @default: 5)), "a", SchemaProblemKind.MinGreaterThanMax);
    }

    [Theory]
    [InlineData(-0.25)]
    [InlineData(10.25)]
    public void ST04_Req2_DefaultOutOfRange(double @default)
    {
        AssertOnlyProblem(Check(Number("a", 1, @default: (decimal)@default)), "a", SchemaProblemKind.DefaultOutOfRange);
    }

    [Fact]
    public void ST04_Req2_ChoiceDefaultNotAnOption()
    {
        AssertOnlyProblem(Check(Choice("a", 1, @default: "z")), "a", SchemaProblemKind.ChoiceDefaultNotAnOption);
    }

    [Fact]
    public void ST04_Req2_MinItemsGreaterThanMaxItems()
    {
        AssertOnlyProblem(Check(Group("g", 1, min: 3, max: 2, @default: 2)), "g", SchemaProblemKind.MinItemsGreaterThanMaxItems);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void ST04_Req2_DefaultItemsOutOfRange(int defaultItems)
    {
        AssertOnlyProblem(Check(Group("g", 1, min: 1, max: 3, @default: defaultItems)), "g", SchemaProblemKind.DefaultOutOfRange);
    }

    // ---- item fields are checked with the same rules ----

    [Fact]
    public void ST04_Req2_GroupItemProblemsAreReportedWithTheItemPath()
    {
        var problems = Check(Group("drawers", 1, 0, 3, 1,
            Number("height", 1, @default: 1.1m),
            Number("height", 2),
            new BoolInput { Key = "divided", Label = "Divided", Group = "G", Order = 3, Default = false },
            Number("depth", 4) with { VisibleWhen = new("divided", "yes") }));

        Assert.Equal(
        [
            ("drawers[].height", SchemaProblemKind.OffStepGrid),
            ("drawers[].height", SchemaProblemKind.DuplicateKey),
            ("drawers[].depth", SchemaProblemKind.VisibleWhenImpossibleValue),
        ], problems.Select(p => (p.InputKey, p.Kind)));
    }

    [Fact]
    public void ST04_Req2_GroupItemVisibleWhenMayNotReferenceTopLevelInputs()
    {
        // An item field's VisibleWhen names another field of the same item.
        var problems = Check(Choice("finish", 1),
            Group("drawers", 2, 0, 3, 1, Number("height", 1) with { VisibleWhen = new("finish", "a") }));

        AssertOnlyProblem(problems, "drawers[].height", SchemaProblemKind.VisibleWhenMissingKey);
    }

    // ---- things the ACs don't list that would still break normalization ----

    [Theory]
    [InlineData("Bays")]
    [InlineData("bay-count")]
    [InlineData("bays[0]")]
    [InlineData("2bays")]
    [InlineData("")]
    public void ST04_Req1_KeyMustBeCamelCase(string key)
    {
        AssertOnlyProblem(Check(Number(key, 1)), key, SchemaProblemKind.InvalidKey);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.25)]
    public void ST04_Req1_StepMustBePositive(double step)
    {
        AssertOnlyProblem(Check(Number("a", 1, step: (decimal)step)), "a", SchemaProblemKind.InvalidDefinition);
    }

    [Fact]
    public void ST04_Req1_RequiredNumberNeedsADefault()
    {
        AssertOnlyProblem(Check(Number("a", 1, @default: null)), "a", SchemaProblemKind.InvalidDefinition);
        Assert.Empty(Check(Number("a", 1, @default: null) with { Optional = true }));
    }

    [Theory]
    [InlineData(0.5, 4.5, 1, 1.5)]   // non-whole min (grid 0.5, 1.5, …)
    [InlineData(1, 5, 0.5, 1)]       // non-whole step
    public void ST04_Req1_CountsAreWhole(double min, double max, double step, double @default)
    {
        AssertOnlyProblem(Check(Number("a", 1, min: (decimal)min, max: (decimal)max, step: (decimal)step,
                @default: (decimal)@default, unit: NumberUnit.Count)),
            "a", SchemaProblemKind.InvalidDefinition);
    }

    [Fact]
    public void ST04_Req1_RangeTooLargeForDecimalIsReportedNotThrown()
    {
        AssertOnlyProblem(Check(Number("a", 1, min: decimal.MinValue, max: decimal.MaxValue, step: 1, @default: 0)),
            "a", SchemaProblemKind.InvalidDefinition);
    }

    [Fact]
    public void ST04_Req1_ChoiceNeedsUniqueOptions()
    {
        var empty = Choice("a", 1) with { Options = [] };
        var duplicate = Choice("b", 2) with { Options = [new("a", "A"), new("a", "Again")] };

        Assert.Equal(
            [("a", SchemaProblemKind.InvalidDefinition), ("b", SchemaProblemKind.InvalidDefinition)],
            Check(empty, duplicate).Select(p => (p.InputKey, p.Kind)));
    }

    // Code review: an empty value is "missing" to the normalizer, so such an option could never be chosen.
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ST04_Req1_ChoiceOptionValuesAreNotEmpty(string value)
    {
        var choice = Choice("a", 1) with { Options = [new(value, "None"), new("a", "A")] };

        AssertOnlyProblem(Check(choice), "a", SchemaProblemKind.InvalidDefinition);
    }

    // Code review: a huge default on a sensible range is out of range, not "range too large".
    [Fact]
    public void ST04_Req2_HugeDefaultIsOutOfRangeNotOverflow()
    {
        AssertOnlyProblem(Check(Number("a", 1, min: -1, max: 10, step: 1, @default: decimal.MaxValue)),
            "a", SchemaProblemKind.DefaultOutOfRange);
    }

    [Fact]
    public void ST04_Req1_CatalogRefDefaultCustomNeedsAllowCustom()
    {
        var tote = new CatalogRefInput { Key = "tote", Label = "Tote", Group = "G", Order = 1, Catalog = "totes", Default = CatalogRefInput.Custom };

        AssertOnlyProblem(Check(tote), "tote", SchemaProblemKind.InvalidDefinition);
        Assert.Empty(Check(tote with { AllowCustom = true }));
    }

    [Fact]
    public void ST04_Req1_GroupsCannotNest()
    {
        var nested = Group("drawers", 1, 0, 3, 1, Group("bins", 1, 0, 2, 1));

        AssertOnlyProblem(Check(nested), "drawers[].bins", SchemaProblemKind.InvalidDefinition);
    }

    [Fact]
    public void ST04_Req1_GroupNeedsItems()
    {
        var empty = Group("drawers", 1, 0, 3, 1) with { Items = [] };

        AssertOnlyProblem(Check(empty), "drawers", SchemaProblemKind.InvalidDefinition);
    }

    // ---- immutability ----

    [Fact]
    public void ST04_Req1_DefinitionsCopyTheirLists()
    {
        var options = new List<ChoiceOption> { new("a", "A") };
        var choice = Choice("c", 1) with { Options = options };

        options.Add(new("b", "B"));

        Assert.Single(choice.Options);
    }

    [Fact]
    public void ST04_Req1_SchemaSortsInputsByOrderKeepingDeclarationOrderForTies()
    {
        var schema = new InputSchema([Number("c", 2), Number("a", 1), Number("b", 2)]);

        Assert.Equal(["a", "c", "b"], schema.Inputs.Select(i => i.Key));
    }
}

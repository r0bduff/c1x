using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;

namespace Plans.Core.Tests.Engine;

/// <summary>CR-22: part letters, declared by the plan, stamped by the engine, checked by <see cref="LetterCheck"/>.</summary>
public class PartLetterTests
{
    private static readonly Dictionary<string, string> ShelfLetters = new() { ["S-01"] = "A", ["S-02"] = "B", ["H-01"] = "C" };

    private static PlanResult Build(IPlanGenerator plan, params (string Key, string Value)[] inputs)
    {
        var engine = new PlanEngine(new PlanCatalog([plan]), InMemoryReferenceDataProvider.Default());
        var raw = new RawInputs { Values = inputs.ToDictionary(i => i.Key, i => i.Value) };
        return engine.Configure(plan.Identity.Id, null, raw).Result!;
    }

    // A plan with whichever cut part numbers it is given, plus one reference part (a tote).
    // ownLetter: a letter Generate puts on every part itself, which the engine must overwrite.
    private sealed class LetterPlan(IReadOnlyDictionary<string, string> letters, string[] cutNumbers,
        IReadOnlyList<ExclusivePartPair>? exclusive = null, string? ownLetter = null) : IPlanGenerator
    {
        public PlanIdentity Identity { get; } = new()
        {
            Id = "letter-plan", Version = 1, Name = "Letter plan", Status = PlanStatus.Live,
            Access = PlanAccess.Free, Build = PlanBuild.BuiltAndTested, Category = "Test", Summary = "Test plan.", Position = 1,
            Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
        };

        public InputSchema Schema { get; } = new([]);
        public IReadOnlyList<string> StockIds { get; } = [];
        public IReadOnlyDictionary<string, string> PartLetters { get; } = letters;
        public IReadOnlyList<ExclusivePartPair> ExclusivePartNumbers { get; } = exclusive ?? [];

        public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];

        public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference) => new()
        {
            Parts = [.. cutNumbers.Select(n => Part(n, PartRole.Cut)), Part("T-01", PartRole.Reference)],
        };

        private Part Part(string number, PartRole role) => new()
        {
            Id = $"part-{number}", PartNumber = number, Name = number, Letter = ownLetter, Role = role, Stock = "2x4",
            Length = 10, Width = 3.5m, Thickness = 1.5m, Min = new Vec3(0, 0, 0),
            Orientation = new Orientation(PartDimension.Length, PartDimension.Thickness, PartDimension.Width),
            Appearance = Appearance.Lumber, Assemble = AssembleStyle.Grow, Step = 1,
        };
    }

    [Fact]
    public void CR22_AC1_EveryCutPartHasItsDeclaredLetterAndReferencePartsNone()
    {
        var plan = new LetterPlan(new Dictionary<string, string> { ["U-01"] = "A", ["R-01"] = "B" }, ["U-01", "U-01", "R-01"]);

        var parts = Build(plan).Parts;

        Assert.All(parts.Where(p => p.PartNumber == "U-01"), p => Assert.Equal("A", p.Letter));
        Assert.Equal("B", parts.Single(p => p.PartNumber == "R-01").Letter);
        Assert.Null(parts.Single(p => p.Role == PartRole.Reference).Letter);
        Assert.Empty(LetterCheck.Problems(plan, [Build(plan)]));
    }

    [Fact]
    public void CR22_AC1_APlanThatDeclaresNoLettersGetsNoLettersAndIsNotChecked()
    {
        var plan = new TestShelfPlan();

        var result = Build(plan);

        Assert.All(result.Parts, p => Assert.Null(p.Letter));
        Assert.Empty(LetterCheck.Problems(plan, [result]));
    }

    [Fact]
    public void CR22_Req3_ALetterThePlanSetsItselfIsReplacedByTheDeclaredOneOrNone()
    {
        var undeclared = new LetterPlan(new Dictionary<string, string>(), ["U-01"], ownLetter: "Z");
        Assert.All(Build(undeclared).Parts, p => Assert.Null(p.Letter));

        var declared = new LetterPlan(new Dictionary<string, string> { ["U-01"] = "A" }, ["U-01", "R-01"], ownLetter: "Z");
        var parts = Build(declared).Parts;
        Assert.Equal("A", parts.Single(p => p.PartNumber == "U-01").Letter);
        Assert.Null(parts.Single(p => p.PartNumber == "R-01").Letter);
        Assert.Null(parts.Single(p => p.Role == PartRole.Reference).Letter);
    }

    [Fact]
    public void CR22_AC2_NoPartsLetterChangesBetweenTheSmallestAndLargestSizes()
    {
        var plan = new TestShelfPlan { PartLetters = ShelfLetters };

        var small = Build(plan, ("width", "12"), ("shelves", "1"));
        var large = Build(plan, ("width", "44"), ("shelves", "5"));

        Assert.NotEqual(small.Parts.Count, large.Parts.Count);
        Assert.Equal(
            small.Parts.Select(p => (p.PartNumber, p.Letter)).Distinct().Order(),
            large.Parts.Select(p => (p.PartNumber, p.Letter)).Distinct().Order());
        Assert.All(large.Parts.Where(p => p.PartNumber == "H-01"), p => Assert.Equal("C", p.Letter));
        Assert.Empty(LetterCheck.Problems(plan, [small, large]));
    }

    [Theory]
    [InlineData("I")]
    [InlineData("O")]
    public void CR22_AC3_ALetterIOrOFailsTheCheckNamingTheLetter(string letter)
    {
        var plan = new TestShelfPlan { PartLetters = new Dictionary<string, string>(ShelfLetters) { ["S-02"] = letter } };

        var problems = LetterCheck.Problems(plan, [Build(plan)]);

        Assert.Contains(problems, p => p.Contains($"letter \"{letter}\""));
    }

    [Fact]
    public void CR22_AC3_AMultiLetterOrLowercaseLetterIsChecked()
    {
        Assert.True(PartLetters.IsValid("AA"));
        Assert.True(PartLetters.IsValid("Z"));
        Assert.All(new[] { "", "a", "AAA", "1", "AI", "OA", "A B" }, bad => Assert.False(PartLetters.IsValid(bad)));
        Assert.False(PartLetters.IsValid(null));
    }

    [Fact]
    public void CR22_AC4_ACutPartWhoseNumberHasNoLetterFailsTheCheckNamingThePartNumber()
    {
        var plan = new TestShelfPlan { PartLetters = new Dictionary<string, string> { ["S-01"] = "A", ["S-02"] = "B" } };

        var problems = LetterCheck.Problems(plan, [Build(plan)]);

        var problem = Assert.Single(problems);
        Assert.Contains("part number H-01 has no letter", problem);
    }

    [Fact]
    public void CR22_AC5_TwoNumbersSharingALetterFailUnlessDeclaredExclusive()
    {
        var shared = new Dictionary<string, string> { ["R-01"] = "B", ["R-02"] = "B" };

        var undeclared = new LetterPlan(shared, ["R-01"]);
        Assert.Contains(LetterCheck.Problems(undeclared, [Build(undeclared)]), p => p.Contains("share letter \"B\""));

        var declared = new LetterPlan(shared, ["R-01"], [new ExclusivePartPair("R-02", "R-01")]);
        Assert.Empty(LetterCheck.Problems(declared, [Build(declared)]));
    }

    [Fact]
    public void CR22_AC5_ABuildWhereBothExclusiveNumbersAppearFails()
    {
        var plan = new LetterPlan(new Dictionary<string, string> { ["R-01"] = "B", ["R-02"] = "B" },
            ["R-01", "R-02"], [new ExclusivePartPair("R-01", "R-02")]);

        var problems = LetterCheck.Problems(plan, [Build(plan)]);

        Assert.Contains(problems, p => p.Contains("R-01 and R-02 are declared exclusive but both appear"));
    }

    [Fact]
    public void CR22_AC5_AReferencePartWithALetterAndAWrongLetterFail()
    {
        var plan = new TestShelfPlan { PartLetters = ShelfLetters };
        var good = Build(plan);
        var wrong = good with { Parts = [.. good.Parts.Select(p => p.PartNumber == "S-01" ? p with { Letter = "Z" } : p)] };

        Assert.Contains(LetterCheck.Problems(plan, [wrong]), p => p.Contains("S-01 is lettered \"Z\", not its declared \"A\""));

        var letterPlan = new LetterPlan(new Dictionary<string, string> { ["U-01"] = "A" }, ["U-01"]);
        var built = Build(letterPlan);
        var lettered = built with { Parts = [.. built.Parts.Select(p => p.Role == PartRole.Reference ? p with { Letter = "A" } : p)] };

        Assert.Contains(LetterCheck.Problems(letterPlan, [lettered]), p => p.Contains("reference part T-01 has letter \"A\""));
    }

    [Theory]
    [InlineData(0, "A")]
    [InlineData(7, "H")]
    [InlineData(8, "J")]      // no I
    [InlineData(12, "N")]
    [InlineData(13, "P")]     // no O
    [InlineData(23, "Z")]
    [InlineData(24, "AA")]    // the 25th letter
    [InlineData(25, "AB")]
    [InlineData(47, "AZ")]
    [InlineData(48, "BA")]
    public void CR22_AC6_TheTwentyFifthDistinctLetterIsAA(int index, string expected)
    {
        Assert.Equal(expected, PartLetters.At(index));
        Assert.True(PartLetters.IsValid(expected));
    }

    [Fact]
    public void CR22_AC6_NoGeneratedLetterEverContainsIOrO()
    {
        var all = Enumerable.Range(0, 600).Select(PartLetters.At).ToList();

        Assert.Equal(600, all.Distinct().Count());
        Assert.DoesNotContain(all, l => l.Contains('I') || l.Contains('O'));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartLetters.At(600));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartLetters.At(-1));
    }
}

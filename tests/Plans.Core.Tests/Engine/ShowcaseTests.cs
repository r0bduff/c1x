using Plans.Core.Engine;
using Plans.Core.Inputs;

namespace Plans.Core.Tests.Engine;

/// <summary>CR-10: a plan's showcase presets, checked at registration and by the preset test.</summary>
public class ShowcaseTests
{
    private static ShowcasePreset Preset(string name, params (string Key, string Value)[] inputs) => new()
    {
        Name = name,
        Inputs = inputs.ToDictionary(i => i.Key, i => i.Value),
    };

    private static string RegistrationError(params ShowcasePreset[] presets) =>
        Assert.Throws<InvalidOperationException>(() => new PlanCatalog([new TestShelfPlan { Showcase = presets }])).Message;

    [Fact]
    public void CR10_Req1_APlanHasNoPresetsUnlessItSaysSo()
    {
        IPlanGenerator plan = new StubPlan("stub", 1);

        Assert.Empty(plan.Showcase);
    }

    [Fact]
    public void CR10_AC3_FourPresetsWithA40CharacterNameRegister()
    {
        var catalog = new PlanCatalog([new TestShelfPlan
        {
            Showcase = [Preset(new string('a', 40)), Preset("B"), Preset("C"), Preset("D", ("width", "24"))],
        }]);

        Assert.Equal(4, catalog.Get("test-shelf")!.Showcase.Count);
    }

    [Fact]
    public void CR10_AC3_FivePresetsFailNamingThePlanAndProblem()
    {
        var message = RegistrationError(Preset("A"), Preset("B"), Preset("C"), Preset("D"), Preset("E"));

        Assert.Contains("test-shelf@1: Showcase has 5 presets; the most is 4.", message);
    }

    [Theory]
    [InlineData("Small", "Small")]
    [InlineData("Small", "small")]
    [InlineData("Small", "Small ")]
    public void CR10_AC3_ADuplicateNameFailsNamingThePlanAndProblem(string first, string second)
    {
        var message = RegistrationError(Preset(first), Preset(second));

        Assert.Contains($"test-shelf@1: showcase preset name \"{first}\" is used more than once.", message);
    }

    [Fact]
    public void CR10_AC3_AnUnknownInputKeyFailsNamingThePlanPresetAndKey()
    {
        var message = RegistrationError(Preset("Wide", ("depth", "12")));

        Assert.Contains("test-shelf@1: showcase preset \"Wide\" sets \"depth\", which isn't an input of this plan.", message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("aaaaaaaaaabbbbbbbbbbccccccccccddddddddddE")]
    public void CR10_Req1_ANameOutside1To40CharactersFailsRegistration(string? name)
    {
        var message = RegistrationError(Preset(name!));

        Assert.Contains("test-shelf@1: showcase preset 1 needs a name of 1 to 40 characters", message);
    }

    [Theory]
    [InlineData("  Small")]
    [InlineData("Small ")]
    public void CR10_Req1_ANameWithOuterSpacesFailsRegistration(string name)
    {
        var message = RegistrationError(Preset(name));

        Assert.Contains($"test-shelf@1: showcase preset 1 has spaces at the start or end of its name (\"{name}\").", message);
    }

    [Fact]
    public void CR10_Req2_MissingListsPresetsAndValuesFailRegistration()
    {
        Assert.Contains("test-shelf@1: Showcase is null.",
            Assert.Throws<InvalidOperationException>(() => new PlanCatalog([new TestShelfPlan { Showcase = null! }])).Message);
        Assert.Contains("test-shelf@1: showcase preset 1 is null.", RegistrationError([null!]));
        Assert.Contains("test-shelf@1: showcase preset \"A\" has no inputs (use an empty set for the defaults).",
            RegistrationError(new ShowcasePreset { Name = "A", Inputs = null! }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void CR10_Req2_ABlankValueFailsRegistration(string? value)
    {
        var message = RegistrationError(Preset("A", ("width", value!)));

        Assert.Contains("test-shelf@1: showcase preset \"A\" gives \"width\" no value", message);
    }

    [Fact]
    public void CR10_Req2_PresettingARepeatingGroupFailsRegistration()
    {
        var group = new RepeatingGroupInput
        {
            Key = "drawers", Label = "Drawers", Group = "Size", Order = 1, MinItems = 1, MaxItems = 2, DefaultItems = 1,
            Items = [new BoolInput { Key = "lid", Label = "Lid", Group = "Size", Order = 1, Default = true }],
        };
        var plan = new StubPlan("stub", 1, new InputSchema([group])) { Showcase = [Preset("A", ("drawers", "3"))] };

        var message = Assert.Throws<InvalidOperationException>(() => new PlanCatalog([plan])).Message;

        Assert.Contains("stub@1: showcase preset \"A\" sets \"drawers\", a repeating group, which can't be preset.", message);
    }

    [Fact]
    public void CR10_AC4_PresetsThatAreExactPassEvenWithAWarning()
    {
        // Width 40 is a warning (SHELF_SAG), which is allowed.
        var problems = ShowcaseCheck.Problems(
            [new TestShelfPlan { Showcase = [Preset("Defaults"), Preset("Wide", ("width", "40"))] }],
            InMemoryReferenceDataProvider.Default());

        Assert.Empty(problems);
    }

    [Fact]
    public void CR10_AC4_APresetWithAnErrorFailsNamingThePlanAndPreset()
    {
        var problems = ShowcaseCheck.Problems(
            [new TestShelfPlan { Showcase = [Preset("Too wide", ("width", "46"))] }],
            InMemoryReferenceDataProvider.Default());

        Assert.StartsWith("test-shelf@1 preset \"Too wide\": error SHELF_TOO_WIDE", Assert.Single(problems));
    }

    [Theory]
    [InlineData("width", "30.3")]
    [InlineData("width", "99")]
    [InlineData("finish", "chrome")]
    [InlineData("tote", "no-such-tote")]
    public void CR10_AC4_APresetWithANoticeFailsNamingThePlanAndPreset(string key, string value)
    {
        var problems = ShowcaseCheck.Problems(
            [new TestShelfPlan { Showcase = [Preset("Inexact", (key, value))] }],
            InMemoryReferenceDataProvider.Default());

        Assert.Contains(problems, p => p.StartsWith($"test-shelf@1 preset \"Inexact\": notice on \"{key}\"", StringComparison.Ordinal));
    }

    [Fact]
    public void CR10_AC4_APresetThatMakesConfigureThrowFailsNamingThePlanAndPresetAndChecksTheRest()
    {
        // No 1x12 in the reference data: the engine throws for the plan's declared stock.
        var noShelfBoard = new InMemoryReferenceDataProvider(
            [InMemoryReferenceDataProvider.Greenmade27], [InMemoryReferenceDataProvider.TwoByFour]);

        var problems = ShowcaseCheck.Problems(
            [new TestShelfPlan { Showcase = [Preset("First"), Preset("Second", ("width", "24"))] }],
            noShelfBoard);

        Assert.Collection(problems,
            p => Assert.StartsWith("test-shelf@1 preset \"First\": configure threw: test-shelf@1: declared stock \"1x12\"", p),
            p => Assert.StartsWith("test-shelf@1 preset \"Second\": configure threw:", p));
    }

    [Fact]
    public void CR10_Req3_APresetValueTheBuildIgnoresFailsNamingThePlanAndPreset()
    {
        // customToteHeight shows only for tote=custom; the default tote hides it, with no notice.
        var problems = ShowcaseCheck.Problems(
            [new TestShelfPlan { Showcase = [Preset("Hidden", ("customToteHeight", "16"))] }],
            InMemoryReferenceDataProvider.Default());

        Assert.Equal("test-shelf@1 preset \"Hidden\": \"customToteHeight\" is hidden by another input, so the build ignores it.",
            Assert.Single(problems));
    }

    [Theory]
    [InlineData("24.0", "24")]
    [InlineData(" 24", "24")]
    public void CR10_Req3_APresetValueNotWrittenCanonicallyFailsNamingThePlanAndPreset(string value, string canonical)
    {
        var problems = ShowcaseCheck.Problems(
            [new TestShelfPlan { Showcase = [Preset("Untidy", ("width", value))] }],
            InMemoryReferenceDataProvider.Default());

        Assert.Equal($"test-shelf@1 preset \"Untidy\": \"width\" is \"{value}\"; write it \"{canonical}\".", Assert.Single(problems));
    }
}

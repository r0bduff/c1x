using Plans.Core.Engine;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Plan-Engine/CR-17 and CR-24: summaries, card facts and the live-only list.</summary>
public class PlanListTests
{
    /// <summary>A registered plan listed as live, whatever else the test changes about it.</summary>
    private static StubPlan Live(string id, int position, Func<PlanIdentity, PlanIdentity>? change = null)
    {
        var identity = new StubPlan(id, 1).Identity with { Status = PlanStatus.Live, Position = position };
        return new StubPlan(id, 1) { Identity = change?.Invoke(identity) ?? identity };
    }

    private static StubPlan Paid(Func<PlanIdentity, PlanIdentity> change) =>
        Live("alpha-bin", 2, i => change(i with { Access = PlanAccess.Paid, PriceCents = 1000 }));

    private static string Startup(params IPlanGenerator[] plans) =>
        Assert.Throws<InvalidOperationException>(() => new PlanCatalog(plans)).Message;

    [Fact]
    public void CR24_AC1_ListedHoldsLivePlansByPosition()
    {
        // Registered out of order on purpose: position decides, not registration order.
        var catalog = new PlanCatalog([Live("zebra-rack", 3), Live("alpha-bin", 2)]);

        Assert.Equal(["alpha-bin", "zebra-rack"], catalog.Listed().Select(p => p.Id));
        Assert.All(catalog.Listed(), p => Assert.Equal(PlanStatus.Live, p.Status));
        Assert.All(catalog.Listed(), p => Assert.False(string.IsNullOrWhiteSpace(p.Summary)));
    }

    [Fact]
    public void CR24_AC1_ARegisteredPlanThatIsStillComingIsNotListedEither()
    {
        var catalog = new PlanCatalog([new StubPlan("not-yet", 1)]);

        Assert.Empty(catalog.Listed());
    }

    [Fact]
    public void CR17_AC2_TheOrderIsTheSameEveryTimeAndTiesGoById()
    {
        var catalog = new PlanCatalog([Live("b-plan", 1), Live("a-plan", 1)]);

        Assert.Equal(["a-plan", "b-plan"], catalog.Listed().Select(p => p.Id));
        Assert.Equal(catalog.Listed().Select(p => p.Id), catalog.Listed().Select(p => p.Id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CR17_AC5_AnEmptySummaryFailsStartup(string summary)
    {
        Assert.Contains("Summary needs 1 to 140 characters", Startup(Paid(i => i with { Summary = summary })), StringComparison.Ordinal);
    }

    [Fact]
    public void CR17_AC5_ASummaryOf140CharactersPassesAndOneOver140FailsStartup()
    {
        _ = new PlanCatalog([Paid(i => i with { Summary = new string('x', 140) })]);

        Assert.Contains("Summary needs 1 to 140 characters (is 141)", Startup(Paid(i => i with { Summary = new string('x', 141) })), StringComparison.Ordinal);
    }

    [Fact]
    public void CR24_AC3_APaidPlanListsItsPriceAndAFreePlanHasNone()
    {
        var catalog = new PlanCatalog([
            Live("paid-plan", 2, i => i with { Access = PlanAccess.Paid, PriceCents = 1000 }),
            Live("free-plan", 1, i => i with { Access = PlanAccess.Free, PriceCents = null })], showUnreleased: true);

        var listed = catalog.Listed();
        Assert.Equal(["free-plan", "paid-plan"], listed.Select(p => p.Id));
        Assert.Equal([null, 1000], listed.Select(p => p.PriceCents));
    }

    [Fact]
    public void CR33_AC4_APaidPlanWithNoPriceFailsStartupNamingThePlan()
    {
        var message = Startup(Live("paid-plan", 1, i => i with { Access = PlanAccess.Paid, PriceCents = null }));

        Assert.Contains("paid-plan@1: A paid plan needs a price of 100 to 99900 cents (is missing)", message, StringComparison.Ordinal);
    }

    [Fact]
    public void CR33_AC4_AFreePlanWithAPriceFailsStartupNamingThePlan()
    {
        var message = Startup(Live("free-plan", 1, i => i with { Access = PlanAccess.Free, PriceCents = 500 }));

        Assert.Contains("free-plan@1: A free plan has no price (is 500 cents)", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(50)]
    [InlineData(100_000)]
    public void CR33_AC4_APriceOutsideTheAllowedRangeFailsStartup(int price)
    {
        Assert.Contains("alpha-bin@1: A paid plan needs a price of 100 to 99900 cents",
            Startup(Paid(i => i with { PriceCents = price })), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(99_900)]
    public void CR33_AC4_PricesAtTheLimitsPass(int price)
    {
        _ = new PlanCatalog([Paid(i => i with { PriceCents = price })]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CR24_AC4_ABlankTimeFailsStartup(string time)
    {
        Assert.Contains("Time needs 1 to 40 characters", Startup(Paid(i => i with { Time = time })), StringComparison.Ordinal);
    }

    [Fact]
    public void CR24_AC4_ATimeOf40CharactersPassesAndOneOf41FailsStartup()
    {
        _ = new PlanCatalog([Paid(i => i with { Time = new string('x', 40) })]);

        Assert.Contains("alpha-bin@1: Time needs 1 to 40 characters (is 41)",
            Startup(Paid(i => i with { Time = new string('x', 41) })), StringComparison.Ordinal);
    }

    [Fact]
    public void CR33_AC9_WallHungPlanWithoutCautionFailsStartupNamingThePlan()
    {
        var message = Startup(Live("wall-rack", 1, identity => identity with { WallHung = true }));

        Assert.Contains("wall-rack@1: A wall-hung plan needs a Caution.", message, StringComparison.Ordinal);
    }

    [Fact]
    public void CR33_TheCatalogRejectsAnUnknownBuildAndTooManyCautionItems()
    {
        var message = Startup(Live("wall-rack", 1, identity => identity with
        {
            Build = default,
            WallHung = true,
            Caution = new("Check first", ["One", "Two", "Three", "Four", "Five", "Six"]),
        }));

        Assert.Contains("wall-rack@1: Build must be FirstBuild or BuiltAndTested.", message, StringComparison.Ordinal);
        Assert.Contains("wall-rack@1: Caution needs a title and 1 to 5 nonempty items.", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "steps")]
    [InlineData("21", " ")]
    public void CR33_Req6_ABlankIncludesEntryFailsStartupNamingThePlan(string figure, string text)
    {
        var message = Startup(Live("shelf", 1, identity => identity with { Includes = [new(figure, text)] }));

        Assert.Contains("shelf@1: Includes needs a figure and a text in every entry.", message, StringComparison.Ordinal);
    }

    [Fact]
    public void CR24_AC4_AnAreaOrSkillOutsideTheListsFailsStartup()
    {
        var message = Startup(Paid(i => i with { Area = (PlanArea)99, Skill = (PlanSkill)99 }));

        Assert.Contains("Area isn't garage-and-home, workshop or garden-and-yard", message, StringComparison.Ordinal);
        Assert.Contains("Skill isn't beginner, beginner-plus or intermediate", message, StringComparison.Ordinal);
    }
}

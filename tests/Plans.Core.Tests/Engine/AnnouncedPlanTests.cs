using Plans.Core.Engine;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Plan-Engine/CR-17 and CR-24: announced plans, summaries, card facts and the live-only list.</summary>
public class AnnouncedPlanTests
{
    private static PlanIdentity Announced(string id, int position, string summary = "Plan being drawn up now.") => new()
    {
        Id = id, Version = 1, Name = id, Status = PlanStatus.Coming, Access = PlanAccess.Paid, Price = 10,
        Category = "Storage", Summary = summary, Position = position,
        Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
    };

    /// <summary>A registered plan listed as live, whatever else the test changes about it.</summary>
    private static StubPlan Live(string id, int position, Func<PlanIdentity, PlanIdentity>? change = null)
    {
        var identity = new StubPlan(id, 1).Identity with { Status = PlanStatus.Live, Position = position };
        return new StubPlan(id, 1) { Identity = change?.Invoke(identity) ?? identity };
    }

    private static string Startup(IEnumerable<IPlanGenerator> plans, params PlanIdentity[] announced) =>
        Assert.Throws<InvalidOperationException>(() => new PlanCatalog(plans, announced)).Message;

    [Fact]
    public void CR24_AC1_ListedHoldsOnlyLivePlansByPositionAndAnnouncedOnesStayOff()
    {
        // Registered out of order on purpose: position decides, not registration order.
        var catalog = new PlanCatalog([Live("zebra-rack", 3), Live("alpha-bin", 2)], [Announced("coming-soon", 1)]);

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

    [Fact]
    public void CR17_AC3_AnAnnouncedPlanHasNoGeneratorSoLookupFailsLikeAnyUnknownId()
    {
        var catalog = new PlanCatalog([new TestShelfPlan()], [Announced("alpha-bin", 2)]);

        Assert.Null(catalog.Get("alpha-bin"));
        Assert.Null(catalog.Get("alpha-bin", 1));
        Assert.Single(catalog.List());
    }

    [Fact]
    public void CR17_AC4_AnAnnouncedIdAlreadyUsedByALivePlanFailsStartup()
    {
        var message = Startup([new TestShelfPlan()], Announced("test-shelf", 2));

        Assert.Contains("test-shelf (announced): Id \"test-shelf\" is already used by a registered plan.", message, StringComparison.Ordinal);
    }

    [Fact]
    public void CR17_AC4_AnnouncingTheSameIdTwiceFailsStartup()
    {
        var message = Startup([], Announced("alpha-bin", 2), Announced("alpha-bin", 3));

        Assert.Contains("alpha-bin (announced): announced more than once.", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CR17_AC5_AnEmptySummaryFailsStartup(string summary)
    {
        Assert.Contains("Summary needs 1 to 140 characters", Startup([], Announced("alpha-bin", 2, summary)), StringComparison.Ordinal);
        Assert.Contains("Summary needs 1 to 140 characters",
            Startup([new StubPlan("a-plan", 1) { Identity = new StubPlan("a-plan", 1).Identity with { Summary = summary } }]),
            StringComparison.Ordinal);
    }

    [Fact]
    public void CR17_AC5_ASummaryOf140CharactersPassesAndOneOver140FailsStartup()
    {
        _ = new PlanCatalog([], [Announced("alpha-bin", 2, new string('x', 140))]);

        Assert.Contains("Summary needs 1 to 140 characters (is 141)", Startup([], Announced("alpha-bin", 2, new string('x', 141))), StringComparison.Ordinal);
    }

    [Fact]
    public void CR17_Req2_AnAnnouncedPlanMustBeComing()
    {
        var live = Announced("alpha-bin", 2) with { Status = PlanStatus.Live };

        Assert.Contains("must have status Coming", Startup([], live), StringComparison.Ordinal);
    }

    [Fact]
    public void CR24_AC3_APaidPlanListsItsPriceAndAFreePlanHasNone()
    {
        var catalog = new PlanCatalog([
            Live("paid-plan", 2, i => i with { Access = PlanAccess.Paid, Price = 10 }),
            Live("free-plan", 1, i => i with { Access = PlanAccess.Free, Price = null })], showUnreleased: true);

        var listed = catalog.Listed();
        Assert.Equal(["free-plan", "paid-plan"], listed.Select(p => p.Id));
        Assert.Equal([null, 10], listed.Select(p => p.Price));
    }

    [Fact]
    public void CR24_AC4_APaidPlanWithNoPriceFailsStartupNamingThePlan()
    {
        var message = Startup([Live("paid-plan", 1, i => i with { Access = PlanAccess.Paid, Price = null })]);

        Assert.Contains("paid-plan@1: A paid plan needs a price of 1 to 999 dollars (is missing)", message, StringComparison.Ordinal);
    }

    [Fact]
    public void CR24_AC4_AFreePlanWithAPriceFailsStartupNamingThePlan()
    {
        var message = Startup([Live("free-plan", 1, i => i with { Access = PlanAccess.Free, Price = 5 })]);

        Assert.Contains("free-plan@1: A free plan has no price (is 5)", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1000)]
    public void CR24_AC4_APriceOutsideOneTo999FailsStartup(int price)
    {
        Assert.Contains("A paid plan needs a price of 1 to 999 dollars", Startup([], Announced("alpha-bin", 2) with { Price = price }), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(999)]
    public void CR24_AC4_PricesOf1And999Pass(int price)
    {
        _ = new PlanCatalog([], [Announced("alpha-bin", 2) with { Price = price }]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CR24_AC4_ABlankTimeFailsStartup(string time)
    {
        Assert.Contains("Time needs 1 to 40 characters", Startup([], Announced("alpha-bin", 2) with { Time = time }), StringComparison.Ordinal);
    }

    [Fact]
    public void CR24_AC4_ATimeOf40CharactersPassesAndOneOf41FailsStartup()
    {
        _ = new PlanCatalog([], [Announced("alpha-bin", 2) with { Time = new string('x', 40) }]);

        Assert.Contains("alpha-bin (announced): Time needs 1 to 40 characters (is 41)",
            Startup([], Announced("alpha-bin", 2) with { Time = new string('x', 41) }), StringComparison.Ordinal);
    }

    [Fact]
    public void CR24_AC4_AnAreaOrSkillOutsideTheListsFailsStartup()
    {
        var message = Startup([], Announced("alpha-bin", 2) with { Area = (PlanArea)99, Skill = (PlanSkill)99 });

        Assert.Contains("Area isn't garage-and-home, workshop or garden-and-yard", message, StringComparison.Ordinal);
        Assert.Contains("Skill isn't beginner, beginner-plus or intermediate", message, StringComparison.Ordinal);
    }
}

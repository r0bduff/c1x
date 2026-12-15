using Plans.Core.Engine;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Plan-Engine/CR-17: announced plans, summaries and list order in the catalog.</summary>
public class AnnouncedPlanTests
{
    private static PlanIdentity Announced(string id, int position, string summary = "Plan being drawn up now.") => new()
    {
        Id = id, Version = 1, Name = id, Status = PlanStatus.Coming, Access = PlanAccess.Free,
        Category = "Storage", Summary = summary, Position = position,
    };

    private static string Startup(IEnumerable<IPlanGenerator> plans, params PlanIdentity[] announced) =>
        Assert.Throws<InvalidOperationException>(() => new PlanCatalog(plans, announced)).Message;

    [Fact]
    public void CR17_AC1_ListedHoldsLiveAndAnnouncedPlansByPosition()
    {
        // Registered out of order on purpose: position decides, not registration order.
        var catalog = new PlanCatalog([new TestShelfPlan()], [Announced("zebra-rack", 3), Announced("alpha-bin", 2)]);

        Assert.Equal(["test-shelf", "alpha-bin", "zebra-rack"], catalog.Listed().Select(p => p.Id));
        Assert.Equal([PlanStatus.Live, PlanStatus.Coming, PlanStatus.Coming], catalog.Listed().Select(p => p.Status));
        Assert.All(catalog.Listed(), p => Assert.False(string.IsNullOrWhiteSpace(p.Summary)));
    }

    [Fact]
    public void CR17_AC2_TheOrderIsTheSameEveryTimeAndTiesGoById()
    {
        var catalog = new PlanCatalog([], [Announced("b-plan", 1), Announced("a-plan", 1)]);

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
        Assert.Single(new PlanCatalog([], [Announced("alpha-bin", 2, new string('x', 140))]).Listed());

        Assert.Contains("Summary needs 1 to 140 characters (is 141)", Startup([], Announced("alpha-bin", 2, new string('x', 141))), StringComparison.Ordinal);
    }

    [Fact]
    public void CR17_Req2_AnAnnouncedPlanMustBeComing()
    {
        var live = Announced("alpha-bin", 2) with { Status = PlanStatus.Live };

        Assert.Contains("must have status Coming", Startup([], live), StringComparison.Ordinal);
    }
}

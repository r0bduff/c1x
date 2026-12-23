using Plans.Core.Engine;
using Plans.Core.Inputs;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Plan-Engine/CR-20 (released means live since EP-Paid-Plans/ST-01): the catalog serves only released plans, unless it is built to show the rest (UAT).</summary>
public class UnreleasedPlansTests
{
    private static PlanIdentity Announced() => new()
    {
        Id = "alpha-bin", Version = 1, Name = "Alpha bin", Status = PlanStatus.Coming, Access = PlanAccess.Paid, PriceCents = 1000, Build = PlanBuild.FirstBuild,
        Category = "Storage", Summary = "Plan being drawn up now.", Position = 2,
        Area = PlanArea.Workshop, Skill = PlanSkill.Beginner, Time = "One day",
    };

    [Theory]
    [InlineData(PlanStatus.Live, PlanAccess.Free, true)]
    [InlineData(PlanStatus.Live, PlanAccess.Paid, true)]
    [InlineData(PlanStatus.Coming, PlanAccess.Free, false)]
    [InlineData(PlanStatus.Coming, PlanAccess.Paid, false)]
    public void CR20_Req1_ReleasedMeansLive(PlanStatus status, PlanAccess access, bool released) =>
        Assert.Equal(released, new TestShelfPlan().Identity with { Status = status, Access = access } is { IsReleased: true });

    [Fact]
    public void CR20_AC3_AComingPaidPlanIsNotListedOrFoundOnTheLiveSettings()
    {
        var catalog = new PlanCatalog([new TestShelfPlan(paid: true, coming: true)]);

        Assert.Empty(catalog.Listed());
        Assert.Empty(catalog.List());
        Assert.Null(catalog.Get("test-shelf"));
        Assert.Null(catalog.Get("test-shelf", 1));
    }

    [Fact]
    public void CR20_AC4_AComingPaidPlanIsListedAndFoundWhenUnreleasedPlansAreShown()
    {
        var catalog = new PlanCatalog([new TestShelfPlan(paid: true, coming: true)], showUnreleased: true);

        Assert.Equal(["test-shelf"], catalog.Listed().Select(p => p.Id));
        Assert.NotNull(catalog.Get("test-shelf"));
        Assert.NotNull(catalog.Get("test-shelf", 1));
    }

    [Fact]
    public void CR20_AC5_AnnouncedPlansAreNeverListedOrFoundEvenWhenUnreleasedPlansAreShown()
    {
        var catalog = new PlanCatalog([new TestShelfPlan()], [Announced()], showUnreleased: true);

        Assert.Equal(["test-shelf"], catalog.Listed().Select(p => p.Id));
        Assert.Null(catalog.Get("alpha-bin"));
        Assert.Null(catalog.Get("alpha-bin", 1));
    }

    [Fact]
    public void CR20_Req2_EachVersionIsCheckedOnItsOwn()
    {
        var catalog = new PlanCatalog([new TestShelfPlan(1), new TestShelfPlan(2, paid: true, coming: true)]);

        // The released v1 stays served (list, detail, configure); the paid v2 is never reached.
        Assert.Equal(1, catalog.Get("test-shelf")!.Identity.Version);
        Assert.Equal(1, Assert.Single(catalog.List()).Identity.Version);
        Assert.Equal(1, Assert.Single(catalog.Listed()).Version);
        Assert.Null(catalog.Get("test-shelf", 2));
        Assert.NotNull(catalog.Get("test-shelf", 1));
    }

    [Fact]
    public void CR20_Req5_TheEngineAnswersNotFoundForAnUnreleasedPlan()
    {
        var engine = new PlanEngine(new PlanCatalog([new TestShelfPlan(paid: true, coming: true)]), InMemoryReferenceDataProvider.Default());

        Assert.Equal(ConfigureOutcome.NotFound, engine.Configure("test-shelf", null, RawInputs.Empty).Outcome);
        Assert.Equal(ConfigureOutcome.NotFound, engine.Configure("test-shelf", 1, RawInputs.Empty).Outcome);
    }
}

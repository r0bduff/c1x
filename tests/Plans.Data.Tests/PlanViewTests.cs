using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Configuration;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Tests.Engine;

namespace Plans.Data.Tests;

/// <summary>
/// CR-15 Req 3: every view of every plan the app registers has height marks that point at a table
/// of lengths, against the reference rows the database is seeded with. Lives here because the
/// seed does; it needs no database, so it always runs.
/// </summary>
public class PlanViewTests
{
    [Fact]
    public void CR15_AC4_EveryRegisteredPlansViewsAreUsable()
    {
        using var services = new ServiceCollection().AddPlans().BuildServiceProvider();

        var problems = ViewCheck.Problems(services.GetServices<IPlanGenerator>(), TestRows.Seeded());

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    /// <summary>
    /// CR-22 Req 7: the shared letter check over every registered plan's default build, so a plan
    /// that declares letters can't skip it. Its own tests add its smallest, largest and option builds.
    /// </summary>
    [Fact]
    public void CR22_Req7_EveryRegisteredPlansDefaultBuildPassesTheLetterCheck()
    {
        using var services = new ServiceCollection().AddPlans().BuildServiceProvider();
        var plans = services.GetServices<IPlanGenerator>().ToList();
        var engine = new PlanEngine(new PlanCatalog(plans, showUnreleased: true), TestRows.Seeded());

        var problems = plans.SelectMany(plan => LetterCheck.Problems(plan,
            [engine.Configure(plan.Identity.Id, plan.Identity.Version, RawInputs.Empty).Result!])).ToList();

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}

using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Configuration;
using Plans.Core.Engine;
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
}

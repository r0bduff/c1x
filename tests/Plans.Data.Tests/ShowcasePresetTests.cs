using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Configuration;
using Plans.Core.Engine;
using Plans.Core.Tests.Engine;

namespace Plans.Data.Tests;

/// <summary>
/// CR-10 Req 3: every showcase preset of every plan the app registers configures exactly, against
/// the reference rows the database is seeded with. Lives here because the seed does; it needs no
/// database, so it always runs.
/// </summary>
public class ShowcasePresetTests
{
    [Fact]
    public void CR10_AC4_EveryRegisteredPlansPresetsConfigureWithoutErrorsOrNotices()
    {
        using var services = new ServiceCollection().AddPlans().BuildServiceProvider();

        var problems = ShowcaseCheck.Problems(services.GetServices<IPlanGenerator>(), TestRows.Seeded());

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}

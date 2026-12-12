using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Configuration;
using Plans.Core.Engine;
using Plans.Core.Tests.Engine;
using Plans.Data.Reference;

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

        var problems = ViewCheck.Problems(services.GetServices<IPlanGenerator>(), SeededReferenceData());

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static EfReferenceDataProvider SeededReferenceData() => new(() => new ReferenceRows(
        ReferenceSeed.Totes,
        [
            .. ReferenceSeed.Stock.Select(stock => new LumberStock
            {
                Id = stock.Id,
                DisplayName = stock.DisplayName,
                ActualThickness = stock.ActualThickness,
                ActualWidth = stock.ActualWidth,
                Treated = stock.Treated,
                Retired = stock.Retired,
                Lengths = [.. ReferenceSeed.StockLengths.Where(length => length.StockId == stock.Id)],
            }),
        ]));
}

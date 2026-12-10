using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Configuration;
using Plans.Core.Engine;
using Plans.Core.Tests.Engine;
using Plans.Data.Reference;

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

        var problems = ShowcaseCheck.Problems(services.GetServices<IPlanGenerator>(), SeededReferenceData());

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
                // The seed keeps lengths in their own list, as the database does in its own table.
                Lengths = [.. ReferenceSeed.StockLengths.Where(length => length.StockId == stock.Id)],
            }),
        ]));
}

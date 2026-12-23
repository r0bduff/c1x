using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Configuration;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Shopping;
using Plans.Data.Reference;

namespace Plans.Data.Tests;

/// <summary>
/// CR-25 Req 6: against the reference rows the database is seeded with, every registered plan's builds
/// get a price and store links for every line, so a new plan can't ship a line with none. Lives here
/// because the seed does; it needs no database, so it always runs.
/// </summary>
public class ShoppingPriceTests
{
    private static readonly IReadOnlyDictionary<string, string> OnTheWall = new Dictionary<string, string> { ["mounting"] = "wall" };

    [Fact]
    public void CR25_AC6_EveryRegisteredPlansBuildsHaveAPriceAndLinksForEveryLine()
    {
        using var services = new ServiceCollection()
            // Every plan, paid ones too, released or not (CR-45).
            .AddSingleton<IConfiguration>(new ConfigurationBuilder()
                .AddInMemoryCollection([new("Plans:ShowUnreleased", "true")]).Build())
            .AddPlans().BuildServiceProvider();
        var engine = new PlanEngine(services.GetRequiredService<IPlanCatalog>(), TestRows.Seeded());

        var lines = new List<(string Plan, ShoppingLine Line)>();
        foreach (var plan in services.GetServices<IPlanGenerator>())
        {
            // The default build, each showcase build, and the tote wall's wall-mounted one (it adds a screw).
            var builds = new List<IReadOnlyDictionary<string, string>> { new Dictionary<string, string>() };
            builds.AddRange(plan.Showcase.Select(preset => preset.Inputs));
            if (plan.Identity.Id == "tote-wall")
                builds.Add(OnTheWall);

            foreach (var inputs in builds)
            {
                var result = engine.Configure(plan.Identity.Id, plan.Identity.Version, new RawInputs { Values = inputs });
                Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
                lines.AddRange(result.Shopping!.Groups.SelectMany(g => g.Lines).Select(l => (plan.Identity.Id, l)));
            }
        }

        Assert.Contains(lines, l => l.Line.Id == "wall-screw");
        Assert.All(lines, l =>
        {
            // CR-37: the weatherstrip is the one line with no price.
            Assert.True(l.Line.PriceEach > 0 || l.Line.Id == ShoppingListBuilder.FeetNeededCode, $"{l.Plan}: {l.Line.Id} has no price");
            Assert.NotEmpty(l.Line.Links);
        });
    }

    [Fact]
    public void CR25_AC3_EverySeededBoardAndSheetLengthHasAPriceAndBothStoreLinks()
    {
        var provider = TestRows.Seeded();

        Assert.All(provider.ActiveStock(), stock =>
        {
            Assert.Equal(stock.LengthsAvailable, stock.Offers.Keys.Order());
            Assert.All(stock.Offers.Values, offer =>
            {
                Assert.True(offer.PriceCents > 0);
                Assert.Equal(["home-depot", "lowes"], offer.Links.Select(l => l.Store));
                Assert.All(offer.Links, link => Assert.StartsWith("https://www.", link.Url));
            });
        });
        Assert.Equal("2x4 8 ft", provider.StockById("2x4")!.Offers[96m].Name);

        // Totes and hardware too: a tote with no price would only fail when someone picks it (Req 6).
        Assert.All(provider.ActiveTotes(), tote => Assert.True(tote.Offer is { PriceCents: > 0, Links.Count: > 0 }, $"tote {tote.Id} has no price or link"));
        Assert.All(ReferenceSeed.Hardware.Where(h => h.Id != ShoppingListBuilder.FeetNeededCode),
            hardware => Assert.True(hardware.PriceCents > 0, $"hardware {hardware.Id} has no price"));
    }

    [Fact]
    public void CR25_Req5_NoSeededLinkCarriesATag()
    {
        var urls = ReferenceSeed.StockLengths.SelectMany(l => new[] { l.HomeDepotUrl, l.LowesUrl })
            .Concat(ReferenceSeed.Hardware.SelectMany(h => new[] { h.HomeDepotUrl, h.LowesUrl }))
            .Append(ReferenceSeed.Totes[0].ProductUrl);

        Assert.All(urls, url => Assert.DoesNotContain("tag=", url));
    }
}

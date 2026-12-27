using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Plans.Api.Configuration;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Data.Reference;
using Plans.Data.Tests.Infrastructure;

namespace Plans.Data.Tests;

/// <summary>
/// EP-Plan-Engine/CR-37: the 0.6 plans' stock and hardware. The row checks run twice: against the seed
/// (no database) and against a freshly migrated PostgreSQL.
/// </summary>
[Collection(PostgresCollection.Name)]
public class ZeroSixStockTests(PostgresFixture postgres)
{
    // Id, display name, thickness, width, sheet, glazing, length.
    private static readonly (string Id, string Name, decimal Thickness, decimal Width, bool Sheet, bool Glazing, decimal Length)[] NewStock =
    [
        ("4x4", "4x4 (untreated pine)", 3.5m, 3.5m, false, false, 96m),
        ("1x2", "1x2 (untreated pine)", 0.75m, 1.5m, false, false, 96m),
        ("cedar-1x6", "1x6 cedar", 0.75m, 5.5m, false, false, 96m),
        ("cedar-2x2", "2x2 cedar", 1.5m, 1.5m, false, false, 96m),
        ("cedar-2x4", "2x4 cedar", 1.5m, 3.5m, false, false, 96m),
        ("cedar-1x2", "1x2 cedar", 0.75m, 1.5m, false, false, 96m),
        ("birch-plywood-3-4", "3/4 birch plywood", 0.71875m, 48m, true, false, 96m),
        ("mdf-3-4", "3/4 MDF", 0.75m, 48m, true, false, 96m),
        ("laminate", "Plastic laminate", 0.0625m, 48m, true, false, 96m),
        ("poly-corrugated-6ft", "Corrugated polycarbonate roof panel, 26 in x 6 ft", 0.5m, 26m, true, true, 72m),
        ("poly-corrugated-8ft", "Corrugated polycarbonate roof panel, 26 in x 8 ft", 0.5m, 26m, true, true, 96m),
    ];

    private static readonly (string Code, int? BoxSize)[] NewHardware =
    [
        ("wood-glue", null), ("wood-screw-1-5-8in", 100), ("wood-screw-1-1-4in", 100), ("pocket-screw-1-1-4in", 100),
        ("wood-screw-2in", 100), ("brad-1-1-4in", 1000), ("contact-cement", null), ("saw-bolt", null),
        ("exterior-screw", 100), ("exterior-screw-3in", 50), ("roofing-screw", 100), ("strap-hinge", null),
        ("closure-strip", null), ("foam-weatherstrip", null),
    ];

    private static readonly string[] Stores = ["home-depot", "lowes"];

    [Fact]
    public void CR37_AC1_EveryNewSeedRowHasBothLinksAndAPrice() => AssertRows(TestRows.Seeded());

    [DockerFact]
    public async Task CR37_AC1_AFreshDatabaseHasEveryRow()
    {
        var connectionString = await postgres.CreateEmptyDatabaseAsync();
        await using var db = Context(connectionString);
        await db.Database.MigrateAsync();

        AssertRows(new EfReferenceDataProvider(new Factory(connectionString)));
    }

    [Fact]
    public void CR37_AC3_OnlyTheRoofPanelsAreGlazingAndTheSheetsHaveTheirRealSizes()
    {
        var provider = TestRows.Seeded();

        Assert.Equal(["poly-corrugated-6ft", "poly-corrugated-8ft"], provider.ActiveStock().Where(s => s.Glazing).Select(s => s.Id));
        foreach (var (id, length) in new[] { ("poly-corrugated-6ft", 72m), ("poly-corrugated-8ft", 96m) })
        {
            var panel = provider.StockById(id)!;
            Assert.Equal((StockKind.Sheet, 26m, 0.5m), (panel.Kind, panel.ActualWidth, panel.ActualThickness));
            Assert.Equal([length], panel.LengthsAvailable);
        }

        Assert.Equal([0.71875m, 0.75m, 0.0625m],
            new[] { "birch-plywood-3-4", "mdf-3-4", "laminate" }.Select(id => provider.StockById(id)!.ActualThickness));
    }

    [DockerFact]
    public async Task CR37_AC2_A050DatabaseKeepsEveryRowExceptTheWallScrewsSearches()
    {
        var connectionString = await postgres.CreateEmptyDatabaseAsync();
        await using var db = Context(connectionString);
        await db.GetService<IMigrator>().MigrateAsync("20261216132500_TotePresetPrices");
        var before = await Rows(connectionString);

        await db.GetService<IMigrator>().MigrateAsync("20261224010058_SharedBuilds");   // the last migration before later releases add rows
        var after = await Rows(connectionString);

        Assert.All(before, row => Assert.Equal(row.Value, after[row.Key]));
        Assert.Equal(NewStock.Length * 2 + NewHardware.Length, after.Count - before.Count);   // stock, lengths, hardware

        var screw = await db.HardwareProducts.AsNoTracking().SingleAsync(h => h.Id == "wall-screw");
        const string search = "1%2F4%20x%203%201%2F2%20in%20flat%20head%20structural%20screws";
        Assert.Equal($"https://www.homedepot.com/s/{search}", screw.HomeDepotUrl);
        Assert.Equal($"https://www.lowes.com/search?searchTerm={search}", screw.LowesUrl);
        Assert.Equal(new DateOnly(2026, 12, 21), screw.PriceCheckedOn);
    }

    [Fact]
    public void CR37_AC4_TheToteWallsDefaultListAndTotalAreUnchanged()
    {
        using var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddPlans().BuildServiceProvider();
        var engine = new PlanEngine(services.GetRequiredService<IPlanCatalog>(), TestRows.Seeded());
        var plan = services.GetServices<IPlanGenerator>().Last(p => p.Identity.Id == "tote-wall");

        var shopping = engine.Configure(plan.Identity.Id, plan.Identity.Version, new RawInputs { Values = new Dictionary<string, string>() }).Shopping!;

        // What 0.5.0's rows gave.
        Assert.Equal(
            [("2x4@96", 21, 428), ("2x4-treated@96", 2, 698), ("screw-3in", 1, 1198), ("screw-2-5in", 2, 998), ("greenmade-27", 20, 799)],
            shopping.Groups.SelectMany(g => g.Lines).Select(l => (l.Id, l.Quantity, l.PriceEach!.Value)));
        Assert.Equal(13578, shopping.Estimate);
    }

    private static void AssertRows(IReferenceDataProvider provider)
    {
        foreach (var expected in NewStock)
        {
            var stock = provider.StockById(expected.Id);
            Assert.NotNull(stock);
            Assert.Contains(expected.Id, provider.ActiveStock().Select(s => s.Id));
            Assert.Equal((expected.Name, expected.Thickness, expected.Width, false, expected.Sheet ? StockKind.Sheet : StockKind.Board, expected.Glazing),
                (stock.DisplayName, stock.ActualThickness, stock.ActualWidth, stock.Treated, stock.Kind, stock.Glazing));
            Assert.Equal([expected.Length], stock.LengthsAvailable);
            var offer = stock.Offers[expected.Length];
            Assert.True(offer.PriceCents > 0, $"{expected.Id} has no price");
            Assert.Equal(Stores, offer.Links.Select(l => l.Store));
        }

        foreach (var (code, boxSize) in NewHardware)
        {
            var hardware = provider.HardwareById(code);
            Assert.NotNull(hardware);
            Assert.Equal(boxSize, hardware.BoxSize);
            Assert.Equal(Stores, hardware.Offer.Links.Select(l => l.Store));
            Assert.True(code == "foam-weatherstrip" ? hardware.Offer.PriceCents == 0 : hardware.Offer.PriceCents > 0, $"{code}: {hardware.Offer.PriceCents}");
        }
    }

    /// <summary>Every reference row as JSON by table and key, leaving out what CR-37 is allowed to change.</summary>
    private static async Task<Dictionary<string, string>> Rows(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            SELECT 'tote ' || id, to_jsonb(t)::text FROM tote_models t
            UNION ALL SELECT 'stock ' || id, (to_jsonb(s) - 'glazing')::text FROM lumber_stock s
            UNION ALL SELECT 'length ' || stock_id || '@' || length, to_jsonb(l)::text FROM lumber_stock_lengths l
            UNION ALL SELECT 'hardware ' || id,
                (CASE WHEN id = 'wall-screw' THEN to_jsonb(h) - 'home_depot_url' - 'lowes_url' - 'price_checked_on' ELSE to_jsonb(h) END)::text
                FROM hardware_products h
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new Dictionary<string, string>(StringComparer.Ordinal);
        while (await reader.ReadAsync())
            rows[reader.GetString(0)] = reader.GetString(1);
        return rows;
    }

    private static PlansDbContext Context(string connectionString) =>
        new(new DbContextOptionsBuilder<PlansDbContext>().UseNpgsql(connectionString).Options);

    private sealed class Factory(string connectionString) : IDbContextFactory<PlansDbContext>
    {
        public PlansDbContext CreateDbContext() => Context(connectionString);
    }
}

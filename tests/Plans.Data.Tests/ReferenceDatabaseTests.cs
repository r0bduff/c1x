using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Plans.Core.Reference;
using Plans.Data.Reference;
using Plans.Data.Tests.Infrastructure;

namespace Plans.Data.Tests;

/// <summary>
/// ST-07 against a real PostgreSQL 18 started by Testcontainers. Each test gets its own empty
/// database. Skipped locally when Docker is missing; always run in CI (see
/// <see cref="DockerFactAttribute"/>).
/// </summary>
[Collection(PostgresCollection.Name)]
public class ReferenceDatabaseTests(PostgresFixture postgres)
{
    private static readonly decimal[] SeededLengths = [96m, 120m, 144m, 192m]; // PE-D17

    [DockerFact]
    public async Task ST07_AC1_AppStartOnAFreshDatabaseAppliesMigrationsAndSeeds()
    {
        var connectionString = await postgres.CreateEmptyDatabaseAsync();
        await using (var app = new PlansAppFactory(connectionString))
        {
            var health = await app.CreateClient().GetAsync("/api/v1/health");
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);

            // The app's own provider serves the seeded rows.
            var provider = app.Services.GetRequiredService<IReferenceDataProvider>();
            Assert.Equal(["greenmade-27", "hdx-27", "commander-27", "members-mark-27"], provider.ActiveTotes().Select(t => t.Id));
            Assert.Equal(["2x4", "2x4-treated"], provider.ActiveStock().Select(s => s.Id));
        }

        await using var db = Context(connectionString);
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
        Assert.Equal(4, await Count(connectionString, "tote_models"));
        Assert.Equal(2, await Count(connectionString, "lumber_stock"));
        Assert.Equal(8, await Count(connectionString, "lumber_stock_lengths"));
    }

    [DockerFact]
    public async Task ST07_AC1_RestartingAgainstAMigratedDatabaseChangesNothing()
    {
        var connectionString = await postgres.CreateEmptyDatabaseAsync();
        for (var start = 0; start < 2; start++)
        {
            await using var app = new PlansAppFactory(connectionString);
            Assert.Equal(HttpStatusCode.OK, (await app.CreateClient().GetAsync("/api/v1/health")).StatusCode);
        }

        Assert.Equal(4, await Count(connectionString, "tote_models"));
        Assert.Equal(8, await Count(connectionString, "lumber_stock_lengths"));
    }

    [DockerFact]
    public async Task ST07_AC2_ActiveTotesStartWithTheSeededGreenmade27()
    {
        var connectionString = await MigratedDatabaseAsync();

        var tote = Provider(connectionString).ActiveTotes()[0];

        Assert.Equal(new ToteSpec
        {
            Id = "greenmade-27", DisplayName = "Greenmade 27 gal (Costco)", Brand = "Greenmade", Model = "27 gal",
            Store = "Costco", NominalGallons = 27, RimWidth = 20.25m, Depth = 30m, HeightWithLid = 14.5m,
            LipHeight = 12.875m, RimThickness = 1.25m, Verified = true,
        }, tote);

        // Same digits as written in the story, not numeric(8,4)'s 20.2500 (decimal == ignores scale).
        Assert.Equal(["27", "20.25", "30", "14.5", "12.875", "1.25"],
            new[] { tote.NominalGallons, tote.RimWidth, tote.Depth, tote.HeightWithLid, tote.LipHeight, tote.RimThickness }.Select(Invariant));
    }

    [DockerFact]
    public async Task CR11_TheThreePresetsAreSeededUnverifiedWithTheListingNote()
    {
        var connectionString = await MigratedDatabaseAsync();
        await using var db = Context(connectionString);

        var rows = await db.ToteModels.AsNoTracking().Where(t => t.Id != "greenmade-27").OrderBy(t => t.CreatedAt).ToListAsync();

        Assert.Equal(
            [("hdx-27", 19.625m, 28.5m, 15.25m, 13.625m), ("commander-27", 20.625m, 30.625m, 14.5m, 12.875m),
                ("members-mark-27", 20.625m, 30.625m, 14.5m, 12.875m)],
            rows.Select(r => (r.Id, r.RimWidth, r.Depth, r.HeightWithLid, r.LipHeight)));
        Assert.All(rows, r =>
        {
            Assert.False(r.Verified);
            Assert.False(r.Retired);
            Assert.Null(r.VerifiedBy);
            Assert.Null(r.VerifiedOn);
            Assert.Equal(1.25m, r.RimThickness);
            Assert.Equal(27m, r.NominalGallons);
            Assert.Equal("Store listing size. Lip height and rim thickness are estimates; measure your own tote if it's a tight fit.", r.SourceNote);
        });
    }

    [DockerFact]
    public async Task ST07_AC2_SeededToteRowCarriesItsProvenance()
    {
        var connectionString = await MigratedDatabaseAsync();
        await using var db = Context(connectionString);

        var row = await db.ToteModels.AsNoTracking().SingleAsync(t => t.Id == "greenmade-27");

        Assert.Equal("greenmade-27", row.Id);
        Assert.True(row.Verified);
        Assert.Equal("Robert (own build)", row.VerifiedBy);
        Assert.Equal(new DateOnly(2026, 11, 18), row.VerifiedOn);
        Assert.Equal("Measured from Robert's basement tote wall build.", row.SourceNote);
        Assert.False(row.Retired);
        Assert.NotEqual(default, row.CreatedAt);
    }

    [DockerFact]
    public async Task ST07_AC3_ARetiredToteIsNotActiveButIsReturnedById()
    {
        var connectionString = await MigratedDatabaseAsync();
        await Execute(connectionString, """
            INSERT INTO tote_models (id, brand, model, store, nominal_gallons, rim_width, depth, height_with_lid,
                                     lip_height, rim_thickness, verified, retired)
            VALUES ('old-tote', 'Acme', '20 gal', 'Somewhere', 20, 18.5, 24, 13, 11.25, 1.125, false, true)
            """);

        var provider = Provider(connectionString);

        Assert.Equal(["greenmade-27", "hdx-27", "commander-27", "members-mark-27"], provider.ActiveTotes().Select(t => t.Id));
        var retired = provider.ToteById("old-tote");
        Assert.NotNull(retired);
        Assert.Equal(11.25m, retired.LipHeight);
        Assert.Equal("Acme 20 gal (Somewhere)", retired.DisplayName);
    }

    [DockerFact]
    public async Task ST07_AC3_ARetiredStockIsNotActiveButIsReturnedById()
    {
        var connectionString = await MigratedDatabaseAsync();
        await Execute(connectionString, """
            INSERT INTO lumber_stock (id, display_name, actual_thickness, actual_width, treated, retired)
            VALUES ('2x6-old', '2x6 (old)', 1.5, 5.5, false, true);
            INSERT INTO lumber_stock_lengths (stock_id, length) VALUES ('2x6-old', 96);
            """);

        var provider = Provider(connectionString);

        Assert.DoesNotContain("2x6-old", provider.ActiveStock().Select(s => s.Id));
        Assert.Equal([96m], provider.StockById("2x6-old")?.LengthsAvailable);
    }

    [DockerFact]
    public async Task ST07_AC4_Stock2x4Is1Point5By3Point5WithTheSeededLengths()
    {
        var connectionString = await MigratedDatabaseAsync();
        var provider = Provider(connectionString);

        var stud = provider.StockById("2x4");
        Assert.NotNull(stud);
        Assert.Equal("2x4 (kiln-dried stud)", stud.DisplayName);
        Assert.Equal(1.5m, stud.ActualThickness);
        Assert.Equal(3.5m, stud.ActualWidth);
        Assert.False(stud.Treated);
        Assert.Equal(SeededLengths, stud.LengthsAvailable);
        Assert.Equal(["1.5", "3.5", "96", "120", "144", "192"],
            new[] { stud.ActualThickness, stud.ActualWidth }.Concat(stud.LengthsAvailable).Select(Invariant));

        var treated = provider.StockById("2x4-treated");
        Assert.NotNull(treated);
        Assert.Equal("2x4 pressure-treated", treated.DisplayName);
        Assert.Equal(1.5m, treated.ActualThickness);
        Assert.Equal(3.5m, treated.ActualWidth);
        Assert.True(treated.Treated);
        Assert.Equal(SeededLengths, treated.LengthsAvailable);

        Assert.Equal(["2x4", "2x4-treated"], provider.ActiveStock().Select(s => s.Id));
    }

    [DockerFact]
    public async Task ST07_AC5_TheDatabaseRowsCannotBeUpdatedOrDeletedThroughTheContext()
    {
        var connectionString = await MigratedDatabaseAsync();

        await using (var db = Context(connectionString))
        {
            var tote = await db.ToteModels.FirstAsync();
            db.Remove(tote);
            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }

        Assert.Equal(4, await Count(connectionString, "tote_models"));
    }

    [DockerFact]
    public async Task ST07_Req2_TablesAndColumnsAreSnakeCaseWithTheStatedTypes()
    {
        var connectionString = await MigratedDatabaseAsync();

        var columns = await Columns(connectionString);

        string[] lengths = ["rim_width", "depth", "height_with_lid", "lip_height", "rim_thickness"];
        foreach (var column in lengths)
            Assert.Equal("numeric(8,4) NOT NULL", columns[("tote_models", column)]);
        Assert.Equal("text NOT NULL", columns[("tote_models", "id")]);
        Assert.Equal("text NOT NULL", columns[("tote_models", "brand")]);
        Assert.Equal("text NOT NULL", columns[("tote_models", "model")]);
        Assert.Equal("text NOT NULL", columns[("tote_models", "store")]);
        Assert.StartsWith("numeric", columns[("tote_models", "nominal_gallons")]);
        Assert.Equal("boolean NOT NULL", columns[("tote_models", "verified")]);
        Assert.Equal("text NULL", columns[("tote_models", "verified_by")]);
        Assert.Equal("date NULL", columns[("tote_models", "verified_on")]);
        Assert.Equal("text NULL", columns[("tote_models", "source_note")]);
        Assert.Equal("boolean NOT NULL", columns[("tote_models", "retired")]);
        Assert.Equal("timestamp with time zone NOT NULL", columns[("tote_models", "created_at")]);

        Assert.Equal("text NOT NULL", columns[("lumber_stock", "id")]);
        Assert.Equal("text NOT NULL", columns[("lumber_stock", "display_name")]);
        Assert.Equal("numeric(8,4) NOT NULL", columns[("lumber_stock", "actual_thickness")]);
        Assert.Equal("numeric(8,4) NOT NULL", columns[("lumber_stock", "actual_width")]);
        Assert.Equal("boolean NOT NULL", columns[("lumber_stock", "treated")]);
        Assert.Equal("boolean NOT NULL", columns[("lumber_stock", "retired")]);
        Assert.Equal("timestamp with time zone NOT NULL", columns[("lumber_stock", "created_at")]);

        Assert.Equal("text NOT NULL", columns[("lumber_stock_lengths", "stock_id")]);
        Assert.Equal("numeric(8,4) NOT NULL", columns[("lumber_stock_lengths", "length")]);

        Assert.Equal(16 + 7 + 2, columns.Count); // 16 tote columns, 7 stock, 2 lengths; nothing else
    }

    private static string Invariant(decimal value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private async Task<string> MigratedDatabaseAsync()
    {
        var connectionString = await postgres.CreateEmptyDatabaseAsync();
        await using var db = Context(connectionString);
        await db.Database.MigrateAsync();
        return connectionString;
    }

    private static PlansDbContext Context(string connectionString) =>
        new(new DbContextOptionsBuilder<PlansDbContext>().UseNpgsql(connectionString).Options);

    private static EfReferenceDataProvider Provider(string connectionString) =>
        new(new SingleConnectionFactory(connectionString));

    private static async Task<long> Count(string connectionString, string table)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM {table}", connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task Execute(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Every column of the public schema except EF's own history table, as "type NULL|NOT NULL".</summary>
    private static async Task<Dictionary<(string Table, string Column), string>> Columns(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""
            SELECT c.relname, a.attname, format_type(a.atttypid, a.atttypmod), a.attnotnull
            FROM pg_attribute a
            JOIN pg_class c ON c.oid = a.attrelid
            JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE n.nspname = 'public' AND c.relkind = 'r' AND a.attnum > 0 AND NOT a.attisdropped
              AND c.relname <> '__EFMigrationsHistory'
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var columns = new Dictionary<(string, string), string>();
        while (await reader.ReadAsync())
            columns[(reader.GetString(0), reader.GetString(1))] = reader.GetString(2) + (reader.GetBoolean(3) ? " NOT NULL" : " NULL");
        return columns;
    }

    private sealed class SingleConnectionFactory(string connectionString) : IDbContextFactory<PlansDbContext>
    {
        public PlansDbContext CreateDbContext() => Context(connectionString);
    }
}

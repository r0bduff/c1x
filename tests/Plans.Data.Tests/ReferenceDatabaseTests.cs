using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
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

    private static readonly string[] SeededStockIds =
    [
        "1x2", "2x4", "2x4-treated", "4x4", "birch-plywood-3-4", "cabinet-plywood-3-4", "cedar-1x2", "cedar-1x6", "cedar-2x2", "cedar-2x4",
        "hardboard-1-4", "laminate", "mdf-3-4", "pegboard-1-4", "plywood-1-2", "plywood-1-4", "plywood-3-4",
        "poly-corrugated-6ft", "poly-corrugated-8ft",
    ];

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
            Assert.Equal(SeededStockIds, provider.ActiveStock().Select(s => s.Id));
        }

        await using var db = Context(connectionString);
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
        Assert.Equal(4, await Count(connectionString, "tote_models"));
        Assert.Equal(19, await Count(connectionString, "lumber_stock"));
        Assert.Equal(26, await Count(connectionString, "lumber_stock_lengths"));
        Assert.Equal(18, await Count(connectionString, "hardware_products"));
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
        Assert.Equal(26, await Count(connectionString, "lumber_stock_lengths"));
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
            Offer = tote.Offer,   // the price guess is CR-25's to check, below
        }, tote);
        Assert.Equal(799, tote.Offer!.PriceCents);
        Assert.Equal(["costco"], tote.Offer.Links.Select(l => l.Store));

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

        Assert.Equal(SeededStockIds, provider.ActiveStock().Select(s => s.Id));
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
        Assert.Equal("numeric(9,5) NOT NULL", columns[("lumber_stock", "actual_thickness")]);
        Assert.Equal("text NOT NULL", columns[("lumber_stock", "kind")]);
        Assert.Equal("numeric(8,4) NOT NULL", columns[("lumber_stock", "actual_width")]);
        Assert.Equal("boolean NOT NULL", columns[("lumber_stock", "treated")]);
        Assert.Equal("boolean NOT NULL", columns[("lumber_stock", "glazing")]);
        Assert.Equal("boolean NOT NULL", columns[("lumber_stock", "retired")]);
        Assert.Equal("timestamp with time zone NOT NULL", columns[("lumber_stock", "created_at")]);

        Assert.Equal("text NOT NULL", columns[("lumber_stock_lengths", "stock_id")]);
        Assert.Equal("numeric(8,4) NOT NULL", columns[("lumber_stock_lengths", "length")]);

        // CR-25's prices and links: nullable on the older tables (PE-D18), required on the new hardware table.
        Assert.Equal("integer NULL", columns[("tote_models", "price_cents")]);
        Assert.Equal("date NULL", columns[("tote_models", "price_checked_on")]);
        Assert.Equal("text NULL", columns[("tote_models", "product_url")]);
        Assert.Equal("integer NULL", columns[("lumber_stock_lengths", "price_cents")]);
        Assert.Equal("date NULL", columns[("lumber_stock_lengths", "price_checked_on")]);
        Assert.Equal("text NULL", columns[("lumber_stock_lengths", "shop_name")]);
        Assert.Equal("text NULL", columns[("lumber_stock_lengths", "home_depot_url")]);
        Assert.Equal("text NULL", columns[("lumber_stock_lengths", "lowes_url")]);
        Assert.Equal("text NOT NULL", columns[("hardware_products", "id")]);
        Assert.Equal("integer NULL", columns[("hardware_products", "box_size")]);
        Assert.Equal("integer NOT NULL", columns[("hardware_products", "price_cents")]);
        Assert.Equal("text NOT NULL", columns[("hardware_products", "home_depot_url")]);
        Assert.Equal("text NOT NULL", columns[("hardware_products", "lowes_url")]);
        Assert.Equal("date NOT NULL", columns[("hardware_products", "price_checked_on")]);
        Assert.Equal("timestamp with time zone NOT NULL", columns[("hardware_products", "created_at")]);

        // EP-Paid-Plans/ST-01's people, devices, purchases and links.
        Assert.Equal("character varying(254) NOT NULL", columns[("people", "email")]);
        Assert.Equal("bytea NOT NULL", columns[("devices", "key_hash")]);
        Assert.Equal("bigint NULL", columns[("devices", "person_id")]);
        Assert.Equal("bigint NULL", columns[("purchases", "person_id")]);
        Assert.Equal("text NULL", columns[("purchases", "email")]);
        Assert.Equal("integer NOT NULL", columns[("purchases", "amount_cents")]);
        Assert.Equal("timestamp with time zone NULL", columns[("purchases", "refunded_at")]);
        Assert.Equal("timestamp with time zone NULL", columns[("purchases", "payment_failed_at")]);
        Assert.Equal("bytea NOT NULL", columns[("links", "token_hash")]);
        Assert.Equal("bigint NULL", columns[("links", "purchase_id")]);

        // EP-Paid-Plans/ST-07's saved builds and link attempt history.
        Assert.Equal("character varying(8) NULL", columns[("links", "build_id")]);
        Assert.Equal("timestamp with time zone[] NOT NULL", columns[("links", "wrong_attempt_times")]);
        Assert.Equal("character varying(8) NOT NULL", columns[("builds", "id")]);
        Assert.Equal("bigint NOT NULL", columns[("builds", "person_id")]);
        Assert.Equal("bigint NULL", columns[("builds", "device_id")]);
        Assert.Equal("text NOT NULL", columns[("builds", "plan_id")]);
        Assert.Equal("integer NOT NULL", columns[("builds", "version")]);
        Assert.Equal("text NOT NULL", columns[("builds", "query")]);
        Assert.Equal("bytea NOT NULL", columns[("builds", "query_hash")]);
        Assert.Equal("jsonb NOT NULL", columns[("builds", "progress")]);
        Assert.Equal("timestamp with time zone NOT NULL", columns[("builds", "created_at")]);
        Assert.Equal("timestamp with time zone NOT NULL", columns[("builds", "updated_at")]);
        // DF-010's one build per plan.
        Assert.Equal("boolean NOT NULL", columns[("builds", "hidden")]);
        Assert.Equal("integer NOT NULL", columns[("builds", "revision")]);

        // EP-Paid-Plans/ST-02's claim grants.
        Assert.Equal("bigint NOT NULL", columns[("device_purchases", "device_id")]);
        Assert.Equal("bigint NOT NULL", columns[("device_purchases", "purchase_id")]);

        // EP-Site-Shell/ST-18's plans people have shown us.
        Assert.Equal("bigint NOT NULL", columns[("shared_builds", "person_id")]);
        Assert.Equal("text NOT NULL", columns[("shared_builds", "plan_id")]);
        Assert.Equal("text NULL", columns[("shared_builds", "code")]);
        Assert.Equal("timestamp with time zone NOT NULL", columns[("shared_builds", "created_at")]);
        Assert.Equal("timestamp with time zone NULL", columns[("shared_builds", "sent_at")]);

        // tote 19, stock 9, lengths 7, hardware 7, people 3, devices 5, purchases 11, links 10, builds 12, grants 2, shared builds 6
        Assert.Equal(19 + 9 + 7 + 7 + 3 + 5 + 11 + 10 + 12 + 2 + 6, columns.Count);
    }

    [DockerFact]
    public async Task CR23_AC6_RowsFromThePreviousReleaseReadAsBoardAfterTheMigration()
    {
        var connectionString = await postgres.CreateEmptyDatabaseAsync();
        await using (var db = Context(connectionString))
        {
            // The database as the previous release left it: before the kind column.
            await db.GetService<IMigrator>().MigrateAsync("20261207021816_InitialReferenceData");
        }

        // Written the way the previous release's code writes a stock: no kind column.
        await Execute(connectionString, """
            INSERT INTO lumber_stock (id, display_name, actual_thickness, actual_width, treated, retired)
            VALUES ('2x6', '2x6', 1.5, 5.5, false, false);
            INSERT INTO lumber_stock_lengths (stock_id, length) VALUES ('2x6', 96);
            """);

        await using (var db = Context(connectionString))
            await db.Database.MigrateAsync();

        var provider = Provider(connectionString);
        Assert.Equal(StockKind.Board, provider.StockById("2x4")!.Kind);
        Assert.Equal(StockKind.Board, provider.StockById("2x6")!.Kind);

        // And the previous release's insert still works against the migrated table.
        await Execute(connectionString, """
            INSERT INTO lumber_stock (id, display_name, actual_thickness, actual_width, treated, retired)
            VALUES ('2x8', '2x8', 1.5, 7.25, false, false);
            """);
        Assert.Equal(StockKind.Board, Provider(connectionString).StockById("2x8")!.Kind);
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

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Reference;
using Plans.Core.Tests.Engine;
using Plans.Data.Accounts;
using Plans.Data.Tests.Infrastructure;

namespace Plans.Data.Tests;

[Collection(PostgresCollection.Name)]
public sealed class SavedBuildTests(PostgresFixture postgres)
{
    private const string Builder = "builder@example.test";
    private const string Stranger = "buyer@example.test";
    /// <summary>The tote wall version a new build is saved at.</summary>
    private const int ToteWall = 2;

    [DockerFact]
    public async Task ST09_AC1_SavingWithAnEmailMakesABuildADeviceAPersonAndOneEmail()
    {
        using var smtp = new TestSmtpServer(Builder);
        using var app = await CreateAppAsync(smtp);
        using var client = app.CreateClient();

        var saved = await SaveAsync(client, Builder);
        var text = TestSmtpServer.ReadPart(await smtp.ReceiveAsync(), "plain");

        Assert.Matches("^[0-9A-HJKMNP-TV-Z]{8}$", saved.Str("buildId"));
        Assert.Matches("^[A-Za-z0-9_-]{43}$", saved.Str("deviceKey"));
        Assert.Contains(" wide · ", text);
        Assert.Contains("https://cutonce.example/unlock/", text);
        await using var db = Database(app);
        var person = await db.People.SingleAsync();
        Assert.Equal(Builder, person.Email);
        var build = await db.Builds.SingleAsync();
        Assert.Equal((person.Id, "tote-wall", ""), (build.PersonId, build.PlanId, build.Query));
        var device = await db.Devices.SingleAsync();
        Assert.Null(device.PersonId);
        Assert.Equal(device.Id, build.DeviceId);
    }

    [DockerFact]
    public async Task ST09_AC2_TheSameSizeAgainIsTheSameBuildWithNoSecondEmail()
    {
        using var smtp = new TestSmtpServer(Builder);
        using var app = await CreateAppAsync(smtp);
        using var client = app.CreateClient();
        var first = await SaveAsync(client, Builder, query: "rows=4&bays=3");
        await smtp.ReceiveAsync();
        SetDevice(client, first.Str("deviceKey"));

        var again = await SaveAsync(client, " BUILDER@example.test", query: "?bays=3&rows=4&utm=x");

        Assert.Equal(first.Str("buildId"), again.Str("buildId"));
        Assert.False(again.TryGetProperty("deviceKey", out _));
        Assert.False(smtp.HasConnection);
        await using var db = Database(app);
        Assert.Equal("bays=3&rows=4", (await db.Builds.SingleAsync()).Query);
        Assert.Equal(1, await db.Links.CountAsync());
    }

    [DockerFact]
    public async Task ST09_AC3_AStrangersEmailShowsOnlyTheBuildThisDeviceSaved()
    {
        using var app = await CreateAppAsync();
        await BuyAsync(app, Stranger, "tote-wall");
        using var client = app.CreateClient();

        var saved = await SaveAsync(client, Stranger, query: "bays=2");
        SetDevice(client, saved.Str("deviceKey"));
        var me = await client.GetFromJsonAsync<JsonElement>("/api/v1/me");

        Assert.Empty(me.Items("plans"));
        Assert.Equal(saved.Str("buildId"), Assert.Single(me.Items("builds")).Str("buildId"));
    }

    [DockerFact]
    public async Task ST09_AC4_ConfirmingTheLinkOnASecondDeviceShowsTheProgress()
    {
        using var smtp = new TestSmtpServer(Builder);
        using var app = await CreateAppAsync(smtp);
        using var first = app.CreateClient();
        var saved = await SaveAsync(first, Builder);
        var text = TestSmtpServer.ReadPart(await smtp.ReceiveAsync(), "plain");
        var token = Regex.Match(text, "/unlock/([A-Za-z0-9_-]{43})").Groups[1].Value;
        SetDevice(first, saved.Str("deviceKey"));
        using var written = await PutAsync(first, saved.Str("buildId"),
            new { have = new[] { "board:2x4:96" }, done = new[] { 1, 2 }, last = 8 });
        Assert.Equal(HttpStatusCode.NoContent, written.StatusCode);

        using var second = app.CreateClient();
        var confirmed = await (await second.PostAsJsonAsync("/api/v1/unlock/confirm", new { token, email = Builder }))
            .Content.ReadFromJsonAsync<JsonElement>();
        SetDevice(second, confirmed.Str("deviceKey"));
        var me = await second.GetFromJsonAsync<JsonElement>("/api/v1/me");

        var build = Assert.Single(me.Items("builds"));
        Assert.Equal(saved.Str("buildId"), build.Str("buildId"));
        var progress = build.GetProperty("progress");
        Assert.Equal(8, progress.GetProperty("last").GetInt32());
        Assert.Equal([1, 2], progress.Items("done").Select(d => d.GetInt32()));
        Assert.Equal("board:2x4:96", Assert.Single(progress.Items("have")).GetString());
    }

    [DockerFact]
    public async Task ST09_AC5_ADeviceThatMayNotSeeABuildGets404()
    {
        using var app = await CreateAppAsync();
        using var owner = app.CreateClient();
        var id = (await SaveAsync(owner, Builder)).Str("buildId");
        var progress = new { have = Array.Empty<string>(), done = new[] { 1 }, last = 1 };

        using var noKey = app.CreateClient();
        using var unkeyed = await PutAsync(noKey, id, progress);
        using var other = app.CreateClient();
        SetDevice(other, await app.Services.GetRequiredService<Devices>().IssueAsync());
        using var write = await PutAsync(other, id, progress);
        using var junk = await PutAsync(other, "not-an-id", progress);

        Assert.Equal(HttpStatusCode.NotFound, unkeyed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, write.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, junk.StatusCode);
        Assert.Empty((await other.GetFromJsonAsync<JsonElement>("/api/v1/me")).Items("builds"));
    }

    [DockerFact]
    public async Task ST09_AC6_APaidPlanNeedsOwnershipAndAnOwnerNeedsNoEmail()
    {
        using var app = await CreateAppAsync(paidShelf: true);
        using var client = app.CreateClient();
        using var notOwned = await PostAsync(client, Stranger, TestShelfPlan.Id);
        Assert.Equal(HttpStatusCode.NotFound, notOwned.StatusCode);

        var person = await BuyAsync(app, Stranger, TestShelfPlan.Id);
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync(person.Id));
        var saved = await SaveAsync(client, email: null, TestShelfPlan.Id);

        await using var db = Database(app);
        var build = await db.Builds.SingleAsync();
        Assert.Equal((saved.Str("buildId"), person.Id), (build.Id, build.PersonId));
    }

    [DockerFact]
    public async Task ST09_AC7_AQueryThatDoesNotConfigureSavesNothing()
    {
        using var app = await CreateAppAsync(paidShelf: true);
        var person = await BuyAsync(app, Stranger, TestShelfPlan.Id);
        using var client = app.CreateClient();
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync(person.Id));

        using var response = await PostAsync(client, null, TestShelfPlan.Id, "width=45");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("SHELF_TOO_WIDE", await response.Content.ReadAsStringAsync());
        await using var db = Database(app);
        Assert.False(await db.Builds.AnyAsync());
    }

    [DockerFact]
    public async Task ST09_AC8_ProgressOver8KbOrOutsideThePlansStepsIsRefusedAndTheOldKept()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();
        var saved = await SaveAsync(client, Builder);
        SetDevice(client, saved.Str("deviceKey"));
        var id = saved.Str("buildId");
        using var kept = await PutAsync(client, id, new { have = new[] { "a" }, done = new[] { 1 }, last = 1 });
        Assert.Equal(HttpStatusCode.NoContent, kept.StatusCode);

        object[] refused =
        [
            new { have = new[] { new string('x', 9000) }, done = Array.Empty<int>(), last = 0 },
            new { have = Array.Empty<string>(), done = new[] { 9999 }, last = 0 },
            new { have = Array.Empty<string>(), done = Array.Empty<int>(), last = -1 },
            new { have = new string?[] { null }, done = Array.Empty<int>(), last = 0 },
        ];
        foreach (var body in refused)
        {
            using var response = await PutAsync(client, id, body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        await using var db = Database(app);
        Assert.Contains("\"a\"", (await db.Builds.SingleAsync()).Progress);
    }

    [DockerFact]
    public async Task ST09_Req2_TheFourthNewBuildForAnEmailAndTheEleventhSaveAreRefused()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();
        await using var db = Database(app);
        for (var i = 0; i < 3; i++)
        {
            await SaveAsync(client, Builder);
            await db.Builds.ExecuteDeleteAsync();   // one build per plan: only a fresh one is new again
        }

        using var fourth = await PostAsync(client, Builder, "tote-wall");
        Assert.Equal(HttpStatusCode.TooManyRequests, fourth.StatusCode);
        SetDevice(client, (await SaveAsync(client, Stranger)).Str("deviceKey"));
        for (var i = 0; i < 5; i++)
            await SaveAsync(client, Stranger, query: "bays=1");   // already saved: not a new build
        using var eleventh = await PostAsync(client, Builder, "tote-wall", "bays=1");
        Assert.Equal(HttpStatusCode.TooManyRequests, eleventh.StatusCode);
    }

    [DockerFact]
    public async Task DF010_AC1_AnotherSizeWithNothingDoneChangesTheSameBuildAndSendsNoEmail()
    {
        using var smtp = new TestSmtpServer(Builder);
        using var app = await CreateAppAsync(smtp);
        using var client = app.CreateClient();
        var saved = await SaveAsync(client, Builder);
        await smtp.ReceiveAsync();
        SetDevice(client, saved.Str("deviceKey"));
        var id = saved.Str("buildId");
        using var opened = await PutAsync(client, id, new { have = Array.Empty<string>(), done = Array.Empty<int>(), last = 2 });

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(client, id, "?rows=4&bays=3&utm=x"));

        var build = Assert.Single(await MyBuildsAsync(client));
        Assert.Equal((id, "bays=3&rows=4"), (build.Str("buildId"), build.Str("query")));
        Assert.Equal(0, build.GetProperty("progress").GetProperty("last").GetInt32());
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task DF010_AC2_StartingOverClearsTheProgressAndTheOldSizeComesBackBlank()
    {
        using var app = await CreateAppAsync();
        var (client, id) = await StartedAsync(app);

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(client, id, "", startOver: true));   // its own size: kept
        Assert.Equal(2, Assert.Single(await MyBuildsAsync(client)).GetProperty("progress").Items("done").Length);
        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(client, id, "bays=3", startOver: true));
        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(client, id, ""));

        var progress = Assert.Single(await MyBuildsAsync(client)).GetProperty("progress");
        Assert.Empty(progress.Items("done"));
        Assert.Empty(progress.Items("have"));
        Assert.Equal(0, progress.GetProperty("last").GetInt32());
    }

    [DockerFact]
    public async Task DF010_AC3_AChangeThatDoesNotSayToStartOverIs409AndTheBuildIsKept()
    {
        using var app = await CreateAppAsync();
        var (client, id) = await StartedAsync(app);

        Assert.Equal(HttpStatusCode.Conflict, await ChangeAsync(client, id, "bays=3"));

        var build = Assert.Single(await MyBuildsAsync(client));
        Assert.Equal("", build.Str("query"));
        Assert.Equal([1, 2], build.GetProperty("progress").Items("done").Select(d => d.GetInt32()));

        // A shopping item alone is something done too.
        using var ticked = await PutAsync(client, id, new { have = new[] { "a" }, done = Array.Empty<int>(), last = 0 });
        Assert.Equal(HttpStatusCode.Conflict, await ChangeAsync(client, id, "bays=3"));
    }

    [DockerFact]
    public async Task DF010_AC4_ATickFromAPageAtTheOldSizeIs409AndIsNotSaved()
    {
        using var app = await CreateAppAsync();
        var (client, id) = await StartedAsync(app);
        await ChangeAsync(client, id, "bays=3", startOver: true);
        var tick = new { have = Array.Empty<string>(), done = new[] { 1, 2, 3 }, last = 3 };

        using var stale = await PutAsync(client, id, tick);

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Empty(Assert.Single(await MyBuildsAsync(client)).GetProperty("progress").Items("done"));
        using var current = await PutAsync(client, id, tick, "bays=3", revision: 1);
        Assert.Equal(HttpStatusCode.NoContent, current.StatusCode);

        // Back at its first size: a page left open there from before still can't bring the old ticks back.
        await ChangeAsync(client, id, "", startOver: true);
        using var older = await PutAsync(client, id, tick);
        Assert.Equal(HttpStatusCode.Conflict, older.StatusCode);
        var build = Assert.Single(await MyBuildsAsync(client));
        Assert.Equal(2, build.GetProperty("revision").GetInt32());
        Assert.Empty(build.GetProperty("progress").Items("done"));

        // The write itself checks too, for a change that lands after the request was let in.
        var builds = app.Services.GetRequiredService<Builds>();
        const string late = """{"have":[],"done":[1],"last":1}""";
        Assert.False(await builds.SetProgressAsync(id, Builds.QueryHash("tote-wall", ToteWall, "bays=3"), 2, late));
        Assert.False(await builds.SetProgressAsync(id, Builds.QueryHash("tote-wall", ToteWall, ""), 0, late));
        Assert.True(await builds.SetProgressAsync(id, Builds.QueryHash("tote-wall", ToteWall, ""), 2, late));
    }

    [DockerFact]
    public async Task DF010_AC5_ADeviceThatMayNotSeeTheBuildCannotChangeIt()
    {
        using var app = await CreateAppAsync();
        var (client, id) = await StartedAsync(app);
        using var other = app.CreateClient();

        var saved = await SaveAsync(other, Builder, query: "bays=2");
        SetDevice(other, saved.Str("deviceKey"));

        Assert.Equal(HttpStatusCode.NotFound, await ChangeAsync(other, id, "bays=2", startOver: true));
        Assert.Empty(await MyBuildsAsync(other));
        var build = Assert.Single(await MyBuildsAsync(client));
        Assert.Equal((id, ""), (build.Str("buildId"), build.Str("query")));
        Assert.Equal(2, build.GetProperty("progress").Items("done").Length);
    }

    [DockerFact]
    public async Task DF010_AC6_TwoSavesOfDifferentSizesAtTheSameMomentMakeOneBuild()
    {
        using var app = await CreateAppAsync();
        using var first = app.CreateClient();
        using var second = app.CreateClient();

        var saved = await Task.WhenAll(
            SaveAsync(first, Builder, query: "bays=2"), SaveAsync(second, Builder, query: "bays=3"));

        await using var db = Database(app);
        var build = await db.Builds.IgnoreQueryFilters().SingleAsync();
        Assert.All(saved, s => Assert.Equal(build.Id, s.Str("buildId")));
    }

    [DockerFact]
    public async Task DF010_AC7_AnOwnedPaidPlanKeepsOneBuildWhenItsSizeChanges()
    {
        using var app = await CreateAppAsync(paidShelf: true);
        var person = await BuyAsync(app, Stranger, TestShelfPlan.Id);
        using var client = app.CreateClient();
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync(person.Id));
        var id = (await SaveAsync(client, email: null, TestShelfPlan.Id)).Str("buildId");

        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(client, id, "width=36"));
        Assert.Equal(id, (await SaveAsync(client, email: null, TestShelfPlan.Id, "width=24")).Str("buildId"));

        var build = Assert.Single(await MyBuildsAsync(client));
        Assert.Equal((id, "width=36"), (build.Str("buildId"), build.Str("query")));
        // A size that can't be built is refused, even when starting over.
        Assert.Equal(HttpStatusCode.BadRequest, await ChangeAsync(client, id, "width=45", startOver: true));

        await using var db = Database(app);
        await db.Purchases.ExecuteUpdateAsync(p => p.SetProperty(row => row.RefundedAt, DateTimeOffset.UtcNow));
        Assert.Equal(HttpStatusCode.NotFound, await ChangeAsync(client, id, "width=24"));
    }

    [DockerFact]
    public async Task DF010_AC7_ADeviceThatSeesTwoPeoplesBuildsOfOnePlanGetsTheLastOneWorkedOn()
    {
        using var app = await CreateAppAsync();
        var (client, id) = await StartedAsync(app);
        var other = (await SaveAsync(client, Stranger, query: "bays=2")).Str("buildId");
        Assert.Equal(other, Assert.Single(await MyBuildsAsync(client)).Str("buildId"));

        using var written = await PutAsync(client, id, new { have = Array.Empty<string>(), done = new[] { 1 }, last = 1 });

        Assert.Equal(id, Assert.Single(await MyBuildsAsync(client)).Str("buildId"));
    }

    [DockerFact]
    public async Task DF010_AC8_TheMigrationKeepsTheLastBuildWorkedOnAndMovesTheOthersLinksToIt()
    {
        var connection = await postgres.CreateEmptyDatabaseAsync();
        var options = new DbContextOptionsBuilder<PlansDbContext>().UseNpgsql(connection).Options;
        var token = new string('t', 43);
        await using (var before = new PlansDbContext(options))
        {
            await before.GetService<IMigrator>().MigrateAsync("PaymentFailed");
            await before.Database.ExecuteSqlAsync($"""
                INSERT INTO people (id, email) VALUES (1, {Builder}), (2, {Stranger});
                INSERT INTO builds (id, person_id, plan_id, version, query, query_hash, progress, updated_at) VALUES
                    ('AAAAAAAA', 1, 'tote-wall', 1, 'bays=3', {Builds.QueryHash("tote-wall", 1, "bays=3")}, {SavedBuild.EmptyProgress}::jsonb, '2026-12-20 00:00Z'),
                    ('BBBBBBBB', 1, 'tote-wall', 1, 'bays=2', '\x02', {SavedBuild.EmptyProgress}::jsonb, '2026-12-22 00:00Z'),
                    ('CCCCCCCC', 1, 'tote-wall', 1, 'bays=5', '\x03', {SavedBuild.EmptyProgress}::jsonb, '2026-12-21 00:00Z'),
                    ('DDDDDDDD', 1, 'other-plan', 1, '', '\x04', {SavedBuild.EmptyProgress}::jsonb, '2026-12-19 00:00Z'),
                    ('EEEEEEEE', 2, 'tote-wall', 1, 'bays=3', '\x01', {SavedBuild.EmptyProgress}::jsonb, '2026-12-18 00:00Z');
                INSERT INTO links (token_hash, person_id, build_id) VALUES ({SHA256.HashData(Encoding.UTF8.GetBytes(token))}, 1, 'AAAAAAAA');
                """);
        }

        using var app = CreateApp(connection);   // starting the app runs the new migration
        using var client = app.CreateClient();
        using var confirmed = await client.PostAsJsonAsync("/api/v1/unlock/confirm", new { token, email = Builder });
        SetDevice(client, (await confirmed.Content.ReadFromJsonAsync<JsonElement>()).Str("deviceKey"));

        Assert.Equal("BBBBBBBB", Assert.Single(await MyBuildsAsync(client)).Str("buildId"));
        await using var db = Database(app);
        Assert.Equal("BBBBBBBB", (await db.Links.SingleAsync()).BuildId);
        Assert.Equal(["AAAAAAAA", "CCCCCCCC"],
            await db.Builds.IgnoreQueryFilters().Where(b => b.Hidden).Select(b => b.Id).Order().ToListAsync());

        // An older double can hold the size the build moves to, and it goes when the person does (PA-D21).
        Assert.Equal(HttpStatusCode.NoContent, await ChangeAsync(client, "BBBBBBBB", "bays=3"));

        // Undone for a rollback and run again (REL-0.7.0, Rolling back), it still leaves one build.
        await db.GetService<IMigrator>().MigrateAsync("PaymentFailed");
        await db.Database.MigrateAsync();
        Assert.Equal("BBBBBBBB", Assert.Single(await MyBuildsAsync(client)).Str("buildId"));

        await app.Services.GetRequiredService<People>().DeleteAsync(1);
        Assert.Equal("EEEEEEEE", (await db.Builds.IgnoreQueryFilters().AsNoTracking().SingleAsync()).Id);
    }

    [DockerFact]
    public async Task DF010_AC9_TwelveSizeChangesInAnHourAllWork()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();
        var saved = await SaveAsync(client, Builder);
        SetDevice(client, saved.Str("deviceKey"));

        for (var i = 0; i < 12; i++)
            Assert.Equal(HttpStatusCode.NoContent,
                await ChangeAsync(client, saved.Str("buildId"), $"bays={i % 6 + 1}&rows={i / 6 + 3}"));

        Assert.Equal("bays=6&rows=4", Assert.Single(await MyBuildsAsync(client)).Str("query"));
    }

    [DockerFact]
    public async Task CR12_AC1_AC2_AC3_ASecondDeviceIsEmailedTheLinkAndOpensTheBuildByIt()
    {
        using var smtp = new TestSmtpServer(Builder);
        using var app = await CreateAppAsync(smtp);
        var (first, id) = await StartedAsync(app);
        await smtp.ReceiveAsync();
        using var second = app.CreateClient();

        var saved = await SaveAsync(second, Builder, query: "bays=3");
        var text = TestSmtpServer.ReadPart(await smtp.ReceiveAsync(), "plain");
        SetDevice(second, saved.Str("deviceKey"));

        Assert.Equal(id, saved.Str("buildId"));
        Assert.Empty(await MyBuildsAsync(second));
        // The build's own four bays, not the three just typed.
        Assert.Contains("91 1/2", text);
        var build = Assert.Single(await MyBuildsAsync(first));
        Assert.Equal("", build.Str("query"));
        Assert.Equal([1, 2], build.GetProperty("progress").Items("done").Select(d => d.GetInt32()));

        var token = Regex.Match(text, "/unlock/([A-Za-z0-9_-]{43})").Groups[1].Value;
        using var confirmed = await second.PostAsJsonAsync("/api/v1/unlock/confirm", new { token, email = Builder });
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        var opened = Assert.Single(await MyBuildsAsync(second));
        Assert.Equal(id, opened.Str("buildId"));
        Assert.Equal([1, 2], opened.GetProperty("progress").Items("done").Select(d => d.GetInt32()));

        await SaveAsync(first, Builder);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task CR12_AC4_PastThreeAnHourASecondDeviceGets429AndNoEmail()
    {
        using var smtp = new TestSmtpServer(Builder);
        using var app = await CreateAppAsync(smtp);
        using var first = app.CreateClient();
        await SaveAsync(first, Builder);
        await smtp.ReceiveAsync();
        for (var i = 0; i < 2; i++)
        {
            using var again = app.CreateClient();
            await SaveAsync(again, Builder);
            await smtp.ReceiveAsync();
        }

        using var fourth = app.CreateClient();
        using var refused = await PostAsync(fourth, Builder, "tote-wall");

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task CR12_AC6_APaidBuildBelongsToTheBuyerOrTheDevicesPersonWhenTheBuyerIsGone()
    {
        using var app = await CreateAppAsync(paidShelf: true);
        var buyer = await BuyAsync(app, Stranger, TestShelfPlan.Id);
        var joined = (await app.Services.GetRequiredService<People>().FindOrCreateAsync(Builder))!;
        using var client = app.CreateClient();
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync(joined.Id));
        await using var db = Database(app);
        var purchase = await db.Purchases.SingleAsync();
        db.Add(new DevicePurchase { DeviceId = (await db.Devices.SingleAsync()).Id, PurchaseId = purchase.Id });
        await db.SaveChangesAsync();

        var id = (await SaveAsync(client, email: null, TestShelfPlan.Id)).Str("buildId");

        Assert.Equal(buyer.Id, (await db.Builds.AsNoTracking().SingleAsync()).PersonId);
        Assert.Equal(id, Assert.Single(await MyBuildsAsync(client)).Str("buildId"));

        // Deleting a buyer also ends a paid-only device's access, so this is a purchase the device can still open.
        await db.Builds.ExecuteDeleteAsync();
        await db.Purchases.ExecuteUpdateAsync(p => p.SetProperty(row => row.PersonId, (long?)null));
        await SaveAsync(client, email: null, TestShelfPlan.Id);
        Assert.Equal(joined.Id, (await db.Builds.AsNoTracking().SingleAsync()).PersonId);
    }

    [DockerFact]
    public async Task DF012_WhenBothPeopleBoughtThePlanAMovedDeviceSavesForItsOwnPerson()
    {
        using var app = await CreateAppAsync(paidShelf: true);
        var own = await BuyAsync(app, Builder, TestShelfPlan.Id);
        var earlier = await BuyAsync(app, Stranger, TestShelfPlan.Id, "C1X-ST0902");   // the newer purchase
        var key = await app.Services.GetRequiredService<Devices>().IssueAsync(earlier.Id);
        await using var db = Database(app);
        var links = app.Services.GetRequiredService<Links>();
        var link = await links.IssueAsync(own, await db.Purchases.SingleAsync(p => p.PersonId == own.Id), new("https://example.com"));
        Assert.Equal(own.Id, (await links.ConfirmAsync(link.Segments[^1], Builder, key)).PersonId);
        using var client = app.CreateClient();
        SetDevice(client, key);

        await SaveAsync(client, email: null, TestShelfPlan.Id);

        Assert.Single(await db.DevicePurchases.ToListAsync());   // it kept the earlier person's
        Assert.Equal(own.Id, (await db.Builds.AsNoTracking().SingleAsync()).PersonId);
    }

    [DockerFact]
    public async Task CR14_AC4_WithNoEmailSettingsSupportIs503AndSavingABuildAnswersAsNormal()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();

        using var support = await client.PostAsJsonAsync("/api/v1/support",
            new { topic = "question", email = Builder, message = "Help" });
        await SaveAsync(client, Builder);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, support.StatusCode);
    }

    [DockerFact]
    public async Task DF011_AC1_SavingWithANamedAddressIsRefusedAndKeepsNothing()
    {
        using var smtp = new TestSmtpServer("name@example.com");
        using var app = await CreateAppAsync(smtp);
        using var client = app.CreateClient();

        foreach (var email in new[] { "a1<name@example.com>", "<name@example.com>", "\"A\" <name@example.com>" })
        {
            using var response = await PostAsync(client, email, "tote-wall");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.False(smtp.HasConnection);
        await using var db = Database(app);
        Assert.False(await db.People.AnyAsync());
    }

    /// <summary>A default tote wall this client's device saved, with steps 1 and 2 done.</summary>
    private static async Task<(HttpClient Client, string Id)> StartedAsync(WebApplicationFactory<Program> app)
    {
        var client = app.CreateClient();
        var saved = await SaveAsync(client, Builder);
        SetDevice(client, saved.Str("deviceKey"));
        using var written = await PutAsync(client, saved.Str("buildId"),
            new { have = new[] { "a" }, done = new[] { 1, 2 }, last = 2 });
        Assert.Equal(HttpStatusCode.NoContent, written.StatusCode);
        return (client, saved.Str("buildId"));
    }

    /// <summary>The real app and database; <paramref name="paidShelf"/> swaps in a paid test plan.</summary>
    private async Task<WebApplicationFactory<Program>> CreateAppAsync(TestSmtpServer? smtp = null, bool paidShelf = false) =>
        CreateApp(await postgres.CreateEmptyDatabaseAsync(), smtp, paidShelf);

    private static WebApplicationFactory<Program> CreateApp(string connection, TestSmtpServer? smtp = null, bool paidShelf = false) =>
        new PlansAppFactory(connection).WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SITE_URL", "https://cutonce.example");
            builder.UseSetting("Plans:Released", "test-shelf");
            builder.UseSetting("SMTP_HOST", smtp is null ? "" : "127.0.0.1");
            if (smtp is not null)
            {
                builder.UseSetting("SMTP_PORT", smtp.Port.ToString(CultureInfo.InvariantCulture));
                builder.UseSetting("SMTP_USER", "");
                builder.UseSetting("SMTP_PASSWORD", "");
                builder.UseSetting("MAIL_FROM", "Cut Once Test <sender@example.test>");
            }
            if (paidShelf)
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IReferenceDataProvider>();
                    services.AddSingleton<IReferenceDataProvider>(InMemoryReferenceDataProvider.Default());
                    services.RemoveAll<IPlanGenerator>();
                    services.AddSingleton<IPlanGenerator>(new TestShelfPlan(paid: true));
                });
        });

    private static PlansDbContext Database(WebApplicationFactory<Program> app) =>
        app.Services.GetRequiredService<IDbContextFactory<PlansDbContext>>().CreateDbContext();

    private static async Task<Person> BuyAsync(WebApplicationFactory<Program> app, string email, string planId, string order = "C1X-ST0901")
    {
        var person = (await app.Services.GetRequiredService<People>().FindOrCreateAsync(email))!;
        await using var db = Database(app);
        db.Purchases.Add(new Purchase
        {
            PersonId = person.Id, Email = email, PlanId = planId, OrderNumber = order,
            StripeSessionId = $"cs_test_{order}", AmountCents = 700, Currency = "usd",
        });
        await db.SaveChangesAsync();
        return person;
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string? email, string planId, string query = "") =>
        client.PostAsJsonAsync("/api/v1/builds", new { email, planId, query });

    private static async Task<JsonElement> SaveAsync(HttpClient client, string? email, string planId = "tote-wall", string query = "")
    {
        using var response = await PostAsync(client, email, planId, query);
        return await Http.Read(response, HttpStatusCode.OK);
    }

    /// <summary>Writes progress made at <paramref name="query"/>.</summary>
    private static Task<HttpResponseMessage> PutAsync(HttpClient client, string id, object progress, string query = "", int revision = 0)
    {
        var body = JsonSerializer.SerializeToNode(progress)!.AsObject();
        (body["version"], body["query"], body["revision"]) = (ToteWall, query, revision);
        return client.PutAsJsonAsync($"/api/v1/builds/{id}/progress", body);
    }

    private static async Task<HttpStatusCode> ChangeAsync(HttpClient client, string id, string query, bool startOver = false)
    {
        using var response = await client.PutAsJsonAsync($"/api/v1/builds/{id}", new { query, startOver });
        return response.StatusCode;
    }

    private static async Task<JsonElement[]> MyBuildsAsync(HttpClient client) =>
        [.. (await client.GetFromJsonAsync<JsonElement>("/api/v1/me")).Items("builds")];

    private static void SetDevice(HttpClient client, string key) => client.DefaultRequestHeaders.Add(Devices.Header, key);
}

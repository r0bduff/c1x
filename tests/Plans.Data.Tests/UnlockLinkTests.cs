using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Tests.Infrastructure;
using Plans.Data.Accounts;
using Plans.Data.Tests.Infrastructure;

namespace Plans.Data.Tests;

[Collection(PostgresCollection.Name)]
public sealed class UnlockLinkTests(PostgresFixture postgres)
{
    private const string Buyer = "buyer@example.test";
    private const string Other = "other@example.test";
    private const string NoMatch = """{"matched":false}""";
    private const string SiteUrl = "https://cutonce.example";

    [DockerFact]
    public async Task ST07_AC1_NormalizedEmailJoinsFreshDeviceAndMeReturnsThePurchase()
    {
        using var app = await CreateAppAsync();
        var purchase = await SeedPurchaseAsync(app, Buyer, "power-tool-wall");
        var token = await IssueAsync(app, purchase);
        using var client = app.CreateClient();

        var match = await ConfirmAsync(client, token, "  BUYER@EXAMPLE.TEST  ");
        Assert.Equal(HttpStatusCode.OK, match.StatusCode);
        var deviceKey = (await match.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString();
        Assert.Matches("^[A-Za-z0-9_-]{43}$", deviceKey!);
        SetDevice(client, deviceKey!);
        Assert.Equal(purchase.PlanId, (await MePlansAsync(client)).Single());

        await using var db = await Database(app);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(token)), (await db.Links.SingleAsync()).TokenHash);
        Assert.Equal("{}", await (await ConfirmAsync(client, token, Buyer)).Content.ReadAsStringAsync());
    }

    [DockerFact]
    public async Task ST07_AC2_AllUnusableLinksAndWrongEmailGiveTheSameReply()
    {
        using var app = await CreateAppAsync();
        var purchase = await SeedPurchaseAsync(app, Buyer);
        var valid = await IssueAsync(app, purchase);
        var revoked = await IssueAsync(app, purchase);
        var refunded = await SeedPurchaseAsync(app, Buyer);
        var refundTokens = new[] { await IssueAsync(app, refunded), await IssueAsync(app, refunded) };
        await using var db = await Database(app);
        var revokedHash = SHA256.HashData(Encoding.UTF8.GetBytes(revoked));
        var row = await db.Links.SingleAsync(l => l.TokenHash == revokedHash);
        row.RevokedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        var links = app.Services.GetRequiredService<Links>();
        await links.RefundPurchaseAsync(refunded.Id);
        await links.RefundPurchaseAsync(refunded.Id);

        using var client = app.CreateClient();
        await AssertNoMatchAsync(client, valid, Other);
        await AssertNoMatchAsync(client, new string('a', 43), Buyer);
        await AssertNoMatchAsync(client, revoked, Buyer);
        foreach (var token in refundTokens)
            await AssertNoMatchAsync(client, token, Buyer);
        Assert.Equal(2, await db.Links.CountAsync(l => l.PurchaseId == refunded.Id && l.RevokedAt != null));

        // Refunded purchases are also rejected if the link itself has not been marked revoked.
        await db.Links.Where(l => l.PurchaseId == refunded.Id).ExecuteUpdateAsync(
            setter => setter.SetProperty(l => l.RevokedAt, (DateTimeOffset?)null));
        await AssertNoMatchAsync(client, refundTokens[0], Buyer);
    }

    [DockerFact]
    public async Task ST07_AC3_FiveWrongTriesInARollingHourLockTheLinkForAnHour()
    {
        var clock = new TestClock();
        using var app = await CreateAppAsync(clock: clock);
        var token = await IssueAsync(app, await SeedPurchaseAsync(app, Buyer));
        using var client = app.CreateClient();

        await AssertNoMatchAsync(client, token, Other);
        clock.Advance(TimeSpan.FromMinutes(59));
        await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => AssertNoMatchAsync(client, token, Other)));
        clock.Advance(TimeSpan.FromMinutes(2));
        await AssertNoMatchAsync(client, token, Other);
        await AssertNoMatchAsync(client, token, Other);
        await AssertNoMatchAsync(client, token, Buyer);
        clock.Advance(TimeSpan.FromMinutes(59));
        await AssertNoMatchAsync(client, token, Buyer);
        clock.Advance(TimeSpan.FromMinutes(1));

        var match = await ConfirmAsync(client, token, Buyer);
        Assert.True((await match.Content.ReadFromJsonAsync<JsonElement>()).TryGetProperty("deviceKey", out _));
        await using var db = await Database(app);
        var link = await db.Links.SingleAsync();
        Assert.Equal(0, link.WrongTries);
        Assert.Null(link.LockedUntil);
    }

    [DockerFact]
    public async Task ST07_AC4_ConfirmMovesTheDeviceToTheOtherPerson()
    {
        using var app = await CreateAppAsync();
        var first = await SeedPurchaseAsync(app, Buyer, "first-plan");
        var second = await SeedPurchaseAsync(app, Other, "second-plan");
        using var client = app.CreateClient();
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync(first.PersonId));
        Assert.Equal(first.PlanId, (await MePlansAsync(client)).Single());

        var match = await ConfirmAsync(client, await IssueAsync(app, second), Other);
        Assert.Equal("{}", await match.Content.ReadAsStringAsync());
        // It keeps the plan it had already opened (DF-012).
        Assert.Equal(new[] { second.PlanId, first.PlanId }, await MePlansAsync(client));
    }

    [DockerFact]
    public async Task DF012_AC1_ConfirmingAnotherEmailKeepsTheBoughtPlanAndOpensTheBuild()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();
        var purchase = await OpenThenMoveAsync(app, client);

        Assert.Equal(purchase.PlanId, (await MePlansAsync(client)).Single());
        Assert.Equal("B0000002", (await MeBuildsAsync(client)).Single());
    }

    [DockerTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DF012_AC2_ARefundOrDeletingTheBuyerLocksThePlanOnTheMovedDevice(bool refund)
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();
        var purchase = await OpenThenMoveAsync(app, client);
        Assert.Single(await MePlansAsync(client));

        if (refund)
            await app.Services.GetRequiredService<Links>().RefundPurchaseAsync(purchase.Id);
        else
            await app.Services.GetRequiredService<People>().DeleteAsync(purchase.PersonId!.Value);

        Assert.Empty(await MePlansAsync(client));
        Assert.Equal("B0000002", (await MeBuildsAsync(client)).Single());
    }

    [DockerFact]
    public async Task DF012_AC3_ADeviceThatNeverConfirmedTheBuyerGetsNothingAndTheirBuildsStayBehind()
    {
        using var app = await CreateAppAsync();
        using var moved = app.CreateClient();
        var purchase = await OpenThenMoveAsync(app, moved);
        Assert.DoesNotContain("B0000001", await MeBuildsAsync(moved));

        // A wrong email on the buyer's link gives nothing, before and after the device confirms its own.
        using var stranger = app.CreateClient();
        SetDevice(stranger, await app.Services.GetRequiredService<Devices>().IssueAsync());
        await AssertNoMatchAsync(stranger, await IssueAsync(app, purchase), Other);
        await ConfirmAsync(stranger, await IssueBuildAsync(app, Other, "B0000002"), Other);
        await AssertNoMatchAsync(stranger, await IssueAsync(app, purchase), Other);

        Assert.Empty(await MePlansAsync(stranger));
        Assert.Equal("B0000002", (await MeBuildsAsync(stranger)).Single());
        await using var db = await Database(app);
        Assert.Single(await db.DevicePurchases.ToListAsync());   // the moved device's
    }

    [DockerFact]
    public async Task ST07_AC5_OnlyTheDevicesOwnUsableLinkCanSkipConfirmation()
    {
        using var app = await CreateAppAsync();
        var first = await SeedPurchaseAsync(app, Buyer);
        var own = await IssueAsync(app, first);
        var other = await IssueAsync(app, await SeedPurchaseAsync(app, Other));
        using var client = app.CreateClient();
        Assert.False(await CheckAsync(client, own));
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync(first.PersonId));

        Assert.True(await CheckAsync(client, own));
        Assert.False(await CheckAsync(client, other));
        Assert.False(await CheckAsync(client, new string('a', 43)));
        await app.Services.GetRequiredService<Links>().RefundPurchaseAsync(first.Id);
        Assert.False(await CheckAsync(client, own));
    }

    [DockerFact]
    public async Task ST07_AC6_OneRecoveryEmailListsTwoPurchasesAndOneBuildWithoutRevealingTheAddress()
    {
        using var smtp = new TestSmtpServer();
        using var app = await CreateAppAsync(smtp);
        var first = await SeedPurchaseAsync(app, Buyer);
        var second = await SeedPurchaseAsync(app, Buyer);
        var oldToken = await IssueAsync(app, first);
        var person = (await app.Services.GetRequiredService<People>().FindOrCreateAsync(Buyer))!;
        var build = new SavedBuild
        {
            Id = "B0000001", PersonId = person.Id, PlanId = "tote-wall", Version = 1,
            Query = "bays=4&rows=5", QueryHash = [1],
            Progress = """{"have":[],"done":[8],"last":8}""",
        };
        await using (var db = await Database(app))
        {
            db.Builds.Add(build);
            await db.SaveChangesAsync();
        }

        using var client = app.CreateClient();
        await AssertAcceptedAsync(client, "bad\0@example.test");
        await AssertAcceptedAsync(client, Other);
        Assert.False(smtp.HasConnection);
        await AssertAcceptedAsync(client, Buyer);
        var message = await smtp.ReceiveAsync();
        var text = TestSmtpServer.ReadPart(message, "plain");
        Assert.Contains(first.OrderNumber, text);
        Assert.Contains(second.OrderNumber, text);
        Assert.Contains(" wide · 20 totes · ", text);   // the build's size, not its id (ST-04 Req 5)
        Assert.DoesNotContain(build.Id, text);
        var tokens = Regex.Matches(text, $"{Regex.Escape(SiteUrl)}/unlock/([A-Za-z0-9_-]{{43}})")
            .Select(match => match.Groups[1].Value).ToArray();
        Assert.Equal(3, tokens.Distinct().Count());
        Assert.DoesNotContain(oldToken, tokens);

        var buildToken = (await app.Services.GetRequiredService<Links>().IssueAsync(person, build, new(SiteUrl))).Segments[^1];
        var match = await ConfirmAsync(client, buildToken, Buyer);
        var key = (await match.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!;
        SetDevice(client, key);
        Assert.True(await CheckAsync(client, oldToken));
        foreach (var token in tokens)
            Assert.True(await CheckAsync(client, token));
        Assert.Equal(2, (await MePlansAsync(client)).Length);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/v1/me");
        var recovered = Assert.Single(me.GetProperty("builds").EnumerateArray());
        Assert.Equal(build.Id, recovered.GetProperty("buildId").GetString());
        Assert.Equal(8, recovered.GetProperty("progress").GetProperty("last").GetInt32());
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task ST07_AC7_FourthRecoveryForOneEmailSendsNothingEvenFromAnotherAddress()
    {
        using var smtp = new TestSmtpServer();
        using var app = await CreateAppAsync(smtp);
        var purchase = await SeedPurchaseAsync(app, Buyer);
        var other = await SeedPurchaseAsync(app, Other);
        using var client = app.CreateClient();
        for (var i = 0; i < 3; i++)
        {
            await AssertAcceptedAsync(client, Buyer);
            await smtp.ReceiveAsync();
        }
        await AssertAcceptedAsync(client, Other); // Fourth request from this network.
        client.DefaultRequestHeaders.Add("CF-Connecting-IP", "192.0.2.7");
        await AssertAcceptedAsync(client, " BUYER@EXAMPLE.TEST "); // Fourth request for this email.

        await using var db = await Database(app);
        Assert.Equal(3, await db.Links.CountAsync(l => l.PurchaseId == purchase.Id));
        Assert.False(await db.Links.AnyAsync(l => l.PurchaseId == other.Id));
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task ST07_AC8_TheTwentyFirstConfirmFromOneAddressGetsTheLockoutReply()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();
        for (var i = 0; i < 20; i++)
            await AssertNoMatchAsync(client, "unknown", Buyer);

        using var limited = await ConfirmAsync(client, "unknown", Buyer);
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        var body = await limited.Content.ReadFromJsonAsync<JsonElement>();
        Assert.StartsWith("Too many tries on this device. Try again in an hour", body.GetProperty("message").GetString());
        using var check = await client.PostAsJsonAsync("/api/v1/unlock/check", new { token = "unknown" });
        Assert.Equal(HttpStatusCode.TooManyRequests, check.StatusCode);
        Assert.Equal(await limited.Content.ReadAsStringAsync(), await check.Content.ReadAsStringAsync());

        client.DefaultRequestHeaders.Add("CF-Connecting-IP", "192.0.2.8");
        await AssertNoMatchAsync(client, "unknown", Buyer);
    }

    private async Task<WebApplicationFactory<Program>> CreateAppAsync(TestSmtpServer? smtp = null, TestClock? clock = null) =>
        new PlansAppFactory(await postgres.CreateEmptyDatabaseAsync()).WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SITE_URL", SiteUrl);
            builder.UseSetting("SMTP_HOST", smtp is null ? "" : "127.0.0.1");
            if (smtp is not null)
            {
                builder.UseSetting("SMTP_PORT", smtp.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
                builder.UseSetting("SMTP_USER", "");
                builder.UseSetting("SMTP_PASSWORD", "");
                builder.UseSetting("MAIL_FROM", "Cut Once Test <sender@example.test>");
            }
            if (clock is not null)
                builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock));
        });

    private static async Task<PlansDbContext> Database(WebApplicationFactory<Program> app) =>
        await app.Services.GetRequiredService<IDbContextFactory<PlansDbContext>>().CreateDbContextAsync();

    private static async Task<Purchase> SeedPurchaseAsync(WebApplicationFactory<Program> app, string email, string planId = "test-plan")
    {
        var person = (await app.Services.GetRequiredService<People>().FindOrCreateAsync(email))!;
        var id = Guid.NewGuid().ToString("N");
        var purchase = new Purchase
        {
            PersonId = person.Id, Email = email, PlanId = planId, OrderNumber = id[..10],
            StripeSessionId = "cs_test_" + id, AmountCents = 700, Currency = "usd",
        };
        await using var db = await Database(app);
        db.Purchases.Add(purchase);
        await db.SaveChangesAsync();
        return purchase;
    }

    /// <summary>The buyer's link opens the plan on a new device, which then confirms the other person's build link (DF-012).</summary>
    private static async Task<Purchase> OpenThenMoveAsync(WebApplicationFactory<Program> app, HttpClient client)
    {
        var purchase = await SeedPurchaseAsync(app, Buyer, "power-tool-wall");
        await SeedBuildAsync(app, Buyer, "B0000001");
        await SeedBuildAsync(app, Other, "B0000002");
        var opened = await ConfirmAsync(client, await IssueAsync(app, purchase), Buyer);
        SetDevice(client, (await opened.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!);
        Assert.Equal("B0000001", (await MeBuildsAsync(client)).Single());

        var match = await ConfirmAsync(client, await IssueBuildAsync(app, Other, "B0000002"), Other);
        Assert.Equal("{}", await match.Content.ReadAsStringAsync());
        return purchase;
    }

    private static async Task SeedBuildAsync(WebApplicationFactory<Program> app, string email, string id)
    {
        var person = (await app.Services.GetRequiredService<People>().FindOrCreateAsync(email))!;
        await using var db = await Database(app);
        db.Builds.Add(new SavedBuild
        {
            Id = id, PersonId = person.Id, PlanId = "tote-wall", Version = 1,
            Query = "bays=4&rows=5", QueryHash = [1], Progress = """{"have":[],"done":[],"last":0}""",
        });
        await db.SaveChangesAsync();
    }

    private static async Task<string> IssueBuildAsync(WebApplicationFactory<Program> app, string email, string id)
    {
        var person = (await app.Services.GetRequiredService<People>().FindOrCreateAsync(email))!;
        await using var db = await Database(app);
        var build = await db.Builds.SingleAsync(b => b.Id == id);
        return (await app.Services.GetRequiredService<Links>().IssueAsync(person, build, new(SiteUrl))).Segments[^1];
    }

    private static async Task<string> IssueAsync(WebApplicationFactory<Program> app, Purchase purchase)
    {
        var person = (await app.Services.GetRequiredService<People>().FindOrCreateAsync(purchase.Email))!;
        var url = await app.Services.GetRequiredService<Links>().IssueAsync(person, purchase, new(SiteUrl));
        Assert.StartsWith(SiteUrl + "/unlock/", url.AbsoluteUri);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", url.Segments[^1]);
        return url.Segments[^1];
    }

    private static Task<HttpResponseMessage> ConfirmAsync(HttpClient client, string token, string email) =>
        client.PostAsJsonAsync("/api/v1/unlock/confirm", new { token, email });

    private static async Task AssertNoMatchAsync(HttpClient client, string token, string email)
    {
        using var response = await ConfirmAsync(client, token, email);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(NoMatch, await response.Content.ReadAsStringAsync());
    }

    private static async Task AssertAcceptedAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/plans-back", new { email });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }

    private static async Task<bool> CheckAsync(HttpClient client, string token)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/unlock/check", new { token });
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("joined").GetBoolean();
    }

    private static async Task<string?[]> MePlansAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/v1/me")).GetProperty("plans").EnumerateArray()
            .Select(row => row.GetProperty("planId").GetString()).ToArray();

    private static async Task<string?[]> MeBuildsAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/v1/me")).GetProperty("builds").EnumerateArray()
            .Select(row => row.GetProperty("buildId").GetString()).ToArray();

    private static void SetDevice(HttpClient client, string key) => client.DefaultRequestHeaders.Add(Devices.Header, key);

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 21, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan elapsed) => now += elapsed;
    }
}

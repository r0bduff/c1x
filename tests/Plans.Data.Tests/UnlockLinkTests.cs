using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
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
    public async Task ST07_AC1_TheLinkAloneJoinsAFreshDeviceAndSaysWhereToGo()
    {
        using var app = await CreateAppAsync();
        var purchase = await SeedPurchaseAsync(app, Buyer, "power-tool-wall");
        var token = await IssueAsync(app, purchase);
        using var client = app.CreateClient();

        var opened = await (await OpenAsync(client, token)).Content.ReadFromJsonAsync<JsonElement>();
        var deviceKey = opened.GetProperty("deviceKey").GetString();
        Assert.Matches("^[A-Za-z0-9_-]{43}$", deviceKey!);
        Assert.Equal(purchase.PlanId, opened.GetProperty("planId").GetString());
        SetDevice(client, deviceKey!);
        Assert.Equal(purchase.PlanId, (await MePlansAsync(client)).Single());

        await using var db = await Database(app);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(token)), (await db.Links.SingleAsync()).TokenHash);
        // A link isn't used up: it opens again, and a known device keeps its key.
        Assert.Equal("""{"planId":"power-tool-wall"}""", await (await OpenAsync(client, token)).Content.ReadAsStringAsync());

        await SeedBuildAsync(app, Buyer, "B0000001");
        var build = await (await OpenAsync(client, await IssueBuildAsync(app, Buyer, "B0000001")))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(("tote-wall", "bays=4&rows=5", 1), (build.GetProperty("planId").GetString(),
            build.GetProperty("query").GetString(), build.GetProperty("version").GetInt32()));
    }

    [DockerFact]
    public async Task ST07_AC2_AllUnusableLinksGiveTheSameReply()
    {
        using var app = await CreateAppAsync();
        var purchase = await SeedPurchaseAsync(app, Buyer);
        var revoked = await IssueAsync(app, purchase);
        var refunded = await SeedPurchaseAsync(app, Buyer);
        var refundTokens = new[] { await IssueAsync(app, refunded), await IssueAsync(app, refunded) };
        await using var db = await Database(app);
        var revokedHash = SHA256.HashData(Encoding.UTF8.GetBytes(revoked));
        var row = await db.Links.SingleAsync(l => l.TokenHash == revokedHash);
        row.RevokedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        var links = app.Services.GetRequiredService<Links>();
        await links.RefundOrderAsync(refunded.StripeSessionId);
        await links.RefundOrderAsync(refunded.StripeSessionId);

        using var client = app.CreateClient();
        await AssertNoMatchAsync(client, new string('a', 43));
        await AssertNoMatchAsync(client, revoked);
        foreach (var token in refundTokens)
            await AssertNoMatchAsync(client, token);
        Assert.Equal(2, await db.Links.CountAsync(l => l.PurchaseId == refunded.Id && l.RevokedAt != null));

        // Refunded purchases are also rejected if the link itself has not been marked revoked.
        await db.Links.Where(l => l.PurchaseId == refunded.Id).ExecuteUpdateAsync(
            setter => setter.SetProperty(l => l.RevokedAt, (DateTimeOffset?)null));
        await AssertNoMatchAsync(client, refundTokens[0]);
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

        var match = await OpenAsync(client, await IssueAsync(app, second));
        Assert.Equal("""{"planId":"second-plan"}""", await match.Content.ReadAsStringAsync());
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
            await app.Services.GetRequiredService<Links>().RefundOrderAsync(purchase.StripeSessionId);
        else
            await app.Services.GetRequiredService<People>().DeleteAsync(purchase.PersonId!.Value);

        Assert.Empty(await MePlansAsync(client));
        Assert.Equal("B0000002", (await MeBuildsAsync(client)).Single());
    }

    [DockerFact]
    public async Task DF012_AC3_ADeviceThatNeverOpenedTheBuyersLinkGetsNothingOfTheirs()
    {
        using var app = await CreateAppAsync();
        using var moved = app.CreateClient();
        await OpenThenMoveAsync(app, moved);
        Assert.DoesNotContain("B0000001", await MeBuildsAsync(moved));

        using var stranger = app.CreateClient();
        SetDevice(stranger, await app.Services.GetRequiredService<Devices>().IssueAsync());
        await OpenAsync(stranger, await IssueBuildAsync(app, Other, "B0000002"));

        Assert.Empty(await MePlansAsync(stranger));
        Assert.Equal("B0000002", (await MeBuildsAsync(stranger)).Single());
        await using var db = await Database(app);
        Assert.Single(await db.DevicePurchases.ToListAsync());   // the moved device's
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
        var match = await OpenAsync(client, buildToken);
        var key = (await match.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!;
        SetDevice(client, key);
        foreach (var token in tokens.Append(oldToken))
            Assert.DoesNotContain("matched", await (await OpenAsync(client, token)).Content.ReadAsStringAsync());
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

    private async Task<WebApplicationFactory<Program>> CreateAppAsync(TestSmtpServer? smtp = null) =>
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
        var opened = await OpenAsync(client, await IssueAsync(app, purchase));
        SetDevice(client, (await opened.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!);
        Assert.Equal("B0000001", (await MeBuildsAsync(client)).Single());

        var match = await OpenAsync(client, await IssueBuildAsync(app, Other, "B0000002"));
        Assert.DoesNotContain("deviceKey", await match.Content.ReadAsStringAsync());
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

    private static Task<HttpResponseMessage> OpenAsync(HttpClient client, string token) =>
        client.PostAsJsonAsync("/api/v1/unlock/confirm", new { token });

    private static async Task AssertNoMatchAsync(HttpClient client, string token)
    {
        using var response = await OpenAsync(client, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(NoMatch, await response.Content.ReadAsStringAsync());
    }

    private static async Task AssertAcceptedAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/plans-back", new { email });
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync());
    }

    private static async Task<string?[]> MePlansAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/v1/me")).GetProperty("plans").EnumerateArray()
            .Select(row => row.GetProperty("planId").GetString()).ToArray();

    private static async Task<string?[]> MeBuildsAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<JsonElement>("/api/v1/me")).GetProperty("builds").EnumerateArray()
            .Select(row => row.GetProperty("buildId").GetString()).ToArray();

    private static void SetDevice(HttpClient client, string key) => client.DefaultRequestHeaders.Add(Devices.Header, key);
}

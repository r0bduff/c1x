using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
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
        using var theirs = app.CreateClient();
        await SaveAsync(theirs, Stranger, query: "bays=3");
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
        for (var bays = 1; bays <= 3; bays++)
            await SaveAsync(client, Builder, query: $"bays={bays}");

        using var fourth = await PostAsync(client, Builder, "tote-wall", "bays=4");
        Assert.Equal(HttpStatusCode.TooManyRequests, fourth.StatusCode);
        for (var i = 0; i < 6; i++)
            await SaveAsync(client, Builder, query: "bays=1");   // already saved: not a new build
        using var eleventh = await PostAsync(client, Builder, "tote-wall", "bays=1");
        Assert.Equal(HttpStatusCode.TooManyRequests, eleventh.StatusCode);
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

    /// <summary>The real app and database; <paramref name="paidShelf"/> swaps in a paid test plan.</summary>
    private async Task<WebApplicationFactory<Program>> CreateAppAsync(TestSmtpServer? smtp = null, bool paidShelf = false) =>
        new PlansAppFactory(await postgres.CreateEmptyDatabaseAsync()).WithWebHostBuilder(builder =>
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

    private static async Task<Person> BuyAsync(WebApplicationFactory<Program> app, string email, string planId)
    {
        var person = (await app.Services.GetRequiredService<People>().FindOrCreateAsync(email))!;
        await using var db = Database(app);
        db.Purchases.Add(new Purchase
        {
            PersonId = person.Id, Email = email, PlanId = planId, OrderNumber = "C1X-ST0901",
            StripeSessionId = "cs_test_st09", AmountCents = 700, Currency = "usd",
        });
        await db.SaveChangesAsync();
        return person;
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string? email, string planId, string query = "") =>
        client.PostAsJsonAsync("/api/v1/builds", new { email, planId, version = 1, query });

    private static async Task<JsonElement> SaveAsync(HttpClient client, string? email, string planId = "tote-wall", string query = "")
    {
        using var response = await PostAsync(client, email, planId, query);
        return await Http.Read(response, HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, string id, object progress) =>
        client.PutAsJsonAsync($"/api/v1/builds/{id}/progress", progress);

    private static void SetDevice(HttpClient client, string key) => client.DefaultRequestHeaders.Add(Devices.Header, key);
}

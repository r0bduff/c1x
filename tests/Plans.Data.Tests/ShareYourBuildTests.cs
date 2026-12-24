using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Data.Accounts;
using Plans.Data.Tests.Infrastructure;

namespace Plans.Data.Tests;

/// <summary>EP-Site-Shell/ST-16 with real people, purchases and saved builds. The rest: <c>ShareYourBuildApiTests</c>.</summary>
[Collection(PostgresCollection.Name)]
public sealed class ShareYourBuildTests(PostgresFixture postgres)
{
    private const string Endpoint = "/api/v1/share-your-build";
    private const string Buyer = "buyer@example.test";
    private const string Builder = "builder@example.test";
    private const string Inbox = "inbox@example.test";
    private const string Free = "tote-wall";
    private const string Paid = "file-cabinet-workbench";

    [DockerFact]
    public async Task ST16_AC1_AC7_AC8_ABoughtPlansFormIsOneEmailToRobertWithReplyToTheBuyer()
    {
        using var smtp = new TestSmtpServer(Inbox);
        using var app = await CreateAppAsync(smtp);
        using var client = await DeviceAsync(app, Buyer, bought: Paid);
        var form = ShareForm.Valid(Paid);
        form.Photos = [ShareForm.Jpeg(mark: 1), ShareForm.Jpeg(mark: 2), ShareForm.Jpeg(mark: 3)];
        form.Fields["email"] = "someone-else@example.test";
        form.Fields["buildLink"] = "https://elsewhere.example/file-cabinet-workbench";
        form.Fields["place"] = "Garage\nBought: order FAKE";

        var receiving = smtp.ReceiveAsync();
        using var response = await client.PostAsync(Endpoint, form.Content());
        await Http.Read(response, HttpStatusCode.Accepted);
        var mail = await receiving;

        Assert.Contains($"To: {Inbox}", mail);
        Assert.Contains($"Reply-To: {Buyer}", mail);
        Assert.Contains($"Subject: Build photos: {Name(app, Paid)}", mail);
        var lines = TestSmtpServer.ReadPart(mail, "plain").Split('\n');
        Assert.Equal(
        [
            $"Plan: {Name(app, Paid)}",
            "Bought: order C1X-ST1601",
            "Rating: 4 of 5",
            "Name to show: Sam R.",
            "Place: Garage Bought: order FAKE",
            "Handle: None",
            $"Email: {Buyer}",
            "Ticked: I took these photos and they're mine to share.",
            "Ticked: Cut Once can show my photos, name and review on this site and its social accounts. "
                + "I can ask for them to come down at any time.",
        ], lines[..9]);
        Assert.StartsWith("Site version: ", lines[9]);
        Assert.Equal(["", "Story:", "Every part fit.", "One step was unclear."], lines[10..]);
        Assert.Equal(form.Photos, ShareForm.Attached(mail));
        Assert.Contains("build-1.jpg", mail);
        Assert.Contains("build-3.jpg", mail);
        Assert.DoesNotContain("IMG_1234", mail);
        Assert.DoesNotContain("someone-else", mail);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task ST16_AC2_ASavedFreeBuildIsAcceptedAndAPaidPlanIs403()
    {
        using var smtp = new TestSmtpServer(Inbox);
        using var app = await CreateAppAsync(smtp);
        using var client = await DeviceAsync(app, Builder, saved: Free);

        using var refused = await client.PostAsync(Endpoint, ShareForm.Valid(Paid).Content());
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        Assert.False(smtp.HasConnection);

        var form = ShareForm.Valid(Free);
        form.Fields["buildLink"] = "https://cutonce.example/tote-wall?bays=3";
        var receiving = smtp.ReceiveAsync();
        using var response = await client.PostAsync(Endpoint, form.Content());
        await Http.Read(response, HttpStatusCode.Accepted);
        var mail = await receiving;

        Assert.Contains($"Reply-To: {Builder}", mail);
        var text = TestSmtpServer.ReadPart(mail, "plain");
        Assert.Contains("Free build\n", text);
        Assert.Contains("Build link: https://cutonce.example/tote-wall?bays=3\n", text);
    }

    [DockerFact]
    public async Task ST16_AC3_ARefundedPurchaseGetsNothingAndIs403()
    {
        using var smtp = new TestSmtpServer(Inbox);
        using var app = await CreateAppAsync(smtp);
        using var client = await DeviceAsync(app, Buyer, bought: Paid, saved: Paid, refunded: true);

        Assert.Empty((await client.GetJson(Endpoint)).Items("plans"));
        using var response = await client.PostAsync(Endpoint, ShareForm.Valid(Paid).Content());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task ST16_AC4_APlanBoughtAndSavedIsListedOnceAsBoughtWithTheEmailHidden()
    {
        using var app = await CreateAppAsync();
        using var client = await DeviceAsync(app, Buyer, bought: Paid, saved: Paid);

        using var response = await client.GetAsync(Endpoint);
        var json = await response.Content.ReadAsStringAsync();

        var plan = Assert.Single(JsonDocument.Parse(json).RootElement.GetProperty("plans").EnumerateArray());
        Assert.Equal(Paid, plan.Str("planId"));
        Assert.Equal(Name(app, Paid), plan.Str("name"));
        Assert.True(plan.GetProperty("bought").GetBoolean());
        Assert.Equal("b•••@example.test", plan.Str("email"));
        Assert.DoesNotContain(Buyer, json);
    }

    [DockerFact]
    public async Task ST16_AC4_AOneLetterEmailNameIsHiddenEntirely()
    {
        using var app = await CreateAppAsync();
        using var client = await DeviceAsync(app, "r@example.test", saved: Free);

        var plan = Assert.Single((await client.GetJson(Endpoint)).Items("plans"));

        Assert.Equal("•••@example.test", plan.Str("email"));
    }

    [DockerFact]
    public async Task ST16_Req8_AnEmailThatCantBeReplyToIsSentWithoutItAndNamedInTheText()
    {
        using var smtp = new TestSmtpServer(Inbox);
        using var app = await CreateAppAsync(smtp);
        using var client = await DeviceAsync(app, "josé@example.test", saved: Free);

        var receiving = smtp.ReceiveAsync();
        using var response = await client.PostAsync(Endpoint, ShareForm.Valid(Free).Content());
        await Http.Read(response, HttpStatusCode.Accepted);
        var mail = await receiving;

        Assert.DoesNotContain("Reply-To:", mail);
        Assert.Contains("Email: josé@example.test\n", TestSmtpServer.ReadPart(mail, "plain"));
    }

    [DockerFact]
    public async Task ST16_Req4_ALineBreakCountsAsOneCharacterAndALongBuildLinkIsLeftOut()
    {
        using var smtp = new TestSmtpServer(Inbox);
        using var app = await CreateAppAsync(smtp);
        using var client = await DeviceAsync(app, Builder, saved: Free);
        var form = ShareForm.Valid(Free);
        form.Fields["story"] = new string('x', 2499) + "\r\n" + new string('y', 2500);
        form.Fields["buildLink"] = "https://cutonce.example/tote-wall?q=".PadRight(501, 'z');

        var receiving = smtp.ReceiveAsync();
        using var response = await client.PostAsync(Endpoint, form.Content());
        await Http.Read(response, HttpStatusCode.Accepted);

        Assert.DoesNotContain("Build link:", TestSmtpServer.ReadPart(await receiving, "plain"));
    }

    [DockerFact]
    public async Task ST16_AC9_ARefusingEmailServerIs503AndTheLogsHoldNothingTheVisitorSent()
    {
        using var smtp = new TestSmtpServer(Inbox);
        var logs = new Logs();
        using var app = await CreateAppAsync(smtp, logs);
        using var client = await DeviceAsync(app, Builder, saved: Free);

        var refusing = smtp.ReceiveAsync(refuse: true);
        using var response = await client.PostAsync(Endpoint, ShareForm.Valid(Free).Content());
        await refusing;

        var problem = await Http.Read(response, HttpStatusCode.ServiceUnavailable);
        Assert.Equal("That didn't send. Your message is still here. Try again in a minute.", problem.Str("detail"));
        var all = string.Join(Environment.NewLine, logs.Lines);
        Assert.Contains("Support email failed", all);
        Assert.DoesNotContain("example.test", all);
        Assert.DoesNotContain("Sam R.", all);
        Assert.DoesNotContain("Every part fit.", all);
    }

    private static string Name(WebApplicationFactory<Program> app, string planId) =>
        app.Services.GetRequiredService<IPlanCatalog>().Get(planId)!.Identity.Name;

    /// <summary>A client whose device holds what is asked for, written straight to the tables.</summary>
    private static async Task<HttpClient> DeviceAsync(
        WebApplicationFactory<Program> app, string email, string? bought = null, string? saved = null, bool refunded = false)
    {
        var client = app.CreateClient();
        var person = (await app.Services.GetRequiredService<People>().FindOrCreateAsync(email))!;
        var key = await app.Services.GetRequiredService<Devices>().IssueAsync(bought is null ? null : person.Id);
        client.DefaultRequestHeaders.Add(Devices.Header, key);

        await using var db = await app.Services.GetRequiredService<IDbContextFactory<PlansDbContext>>().CreateDbContextAsync();
        if (bought is not null)
            db.Purchases.Add(new Purchase
            {
                PersonId = person.Id, Email = email, PlanId = bought, OrderNumber = "C1X-ST1601",
                StripeSessionId = "cs_test_st16", AmountCents = 700, Currency = "usd",
                RefundedAt = refunded ? DateTimeOffset.UtcNow : null,
            });
        if (saved is not null)
            db.Builds.Add(new SavedBuild
            {
                Id = "ST160001", PersonId = person.Id, DeviceId = (await db.Devices.SingleAsync()).Id,
                PlanId = saved, Version = 1, Query = "", QueryHash = [1],
            });
        await db.SaveChangesAsync();
        return client;
    }

    private async Task<WebApplicationFactory<Program>> CreateAppAsync(TestSmtpServer? smtp = null, Logs? logs = null) =>
        new PlansAppFactory(await postgres.CreateEmptyDatabaseAsync()).WithWebHostBuilder(builder =>
        {
            builder.UseSetting("SITE_URL", "https://cutonce.example");
            builder.UseSetting("Plans:Released", Paid);
            builder.UseSetting("SMTP_HOST", smtp is null ? "" : "127.0.0.1");
            builder.UseSetting("SMTP_PORT", smtp?.Port.ToString(CultureInfo.InvariantCulture) ?? "");
            builder.UseSetting("SMTP_USER", "");
            builder.UseSetting("SMTP_PASSWORD", "");
            builder.UseSetting("MAIL_FROM", "Cut Once Test <sender@example.test>");
            builder.UseSetting("Support:To", Inbox);
            builder.UseSetting("TURNSTILE_SECRET_KEY", "");
            if (logs is not null)
                builder.ConfigureTestServices(services => services.AddLogging(logging => logging.AddProvider(logs)));
        });

    private sealed class Logs : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Lines { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Lines.Enqueue($"{formatter(state, exception)} {exception}");

        public void Dispose()
        {
        }
    }
}

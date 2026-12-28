using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Plans.Api.Payments;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Core.Reference;
using Plans.Core.Tests.Engine;
using Plans.Data.Accounts;
using Plans.Data.Tests.Infrastructure;

namespace Plans.Data.Tests;

/// <summary>
/// EP-Paid-Plans/ST-02 with the real database: the webhook's purchase, the claim and refunds, against a Stripe
/// double. What needs no database is in Plans.Api.Tests' CheckoutApiTests.
/// </summary>
[Collection(PostgresCollection.Name)]
public sealed class CheckoutTests(PostgresFixture postgres)
{
    private const string Buyer = "buyer@example.test";
    private const string Session = FakeStripe.SessionId;
    private const string Checkout = "/api/v1/checkout";

    [DockerFact]
    public async Task ST02_AC4_ThePaidEventTwiceMakesOnePurchaseAndOneEmail()
    {
        using var smtp = new TestSmtpServer();
        await using var app = await Start(smtp);
        using var client = app.CreateClient();

        await Deliver(client, """{"type":"customer.created","data":{"object":{}}}""");
        var responses = await Task.WhenAll(Send(client, PaidEvent()), Send(client, PaidEvent()));
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        await Deliver(client, PaidEvent());

        var message = TestSmtpServer.ReadPart(await smtp.ReceiveAsync(), "plain");
        await using var db = app.Db();
        var purchase = Assert.Single(await db.Purchases.ToListAsync());
        Assert.Matches("^C1X-[0-9A-HJKMNP-TV-Z]{6}$", purchase.OrderNumber);
        Assert.Equal(("test-shelf", 750, "usd", Session, "Buyer@Example.test"),
            (purchase.PlanId, purchase.AmountCents, purchase.Currency, purchase.StripeSessionId, purchase.Email));
        Assert.Equal(Buyer, (await db.People.SingleAsync()).Email);
        Assert.Single(await db.Links.ToListAsync());
        Assert.Contains(purchase.OrderNumber, message);
        Assert.Contains(FakeStripe.SiteUrl + "/unlock/", message);
        await Task.Delay(200);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task ST02_AC5_ClaimingWithinADayGivesAFreshBrowserThePlan()
    {
        var clock = new TestClock();
        await using var app = await Start(clock: clock);
        using var client = app.CreateClient();

        // Back before the webhook: Stripe knows the session, the server doesn't yet.
        app.Stripe.Session = SessionJson("unpaid", "open", clock.GetUtcNow());
        using (var early = await Claim(client, Session))
            Assert.Equal(HttpStatusCode.Accepted, early.StatusCode);
        using (var unknown = await Claim(client, "cs_test_unknown"))
            Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        using (var junk = await Claim(client, "../v1/charges"))
            Assert.Equal(HttpStatusCode.NotFound, junk.StatusCode);

        await Deliver(client, PaidEvent(), clock.GetUtcNow());
        clock.Advance(TimeSpan.FromHours(23));
        using var claimed = await Claim(client, Session);
        Assert.Equal(HttpStatusCode.OK, claimed.StatusCode);
        var body = await claimed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("test-shelf", body.GetProperty("planIds")[0].GetString());
        Assert.StartsWith("C1X-", body.GetProperty("orderNumber").GetString());
        var key = body.GetProperty("deviceKey").GetString()!;
        Assert.True(await app.Owns(key));

        // The same browser claiming again keeps its key, and can't buy the plan twice (AC7).
        client.DefaultRequestHeaders.Add(Devices.Header, key);
        using (var again = await Claim(client, Session))
            Assert.False((await again.Content.ReadFromJsonAsync<JsonElement>()).TryGetProperty("deviceKey", out _));
        using (var owned = await client.PostAsJsonAsync(Checkout, new { planIds = new[] { "test-shelf" } }))
            Assert.Equal(HttpStatusCode.Conflict, owned.StatusCode);

        client.DefaultRequestHeaders.Remove(Devices.Header);
        clock.Advance(TimeSpan.FromHours(1));
        using var late = await Claim(client, Session);
        Assert.Equal(HttpStatusCode.NotFound, late.StatusCode);
    }

    [DockerFact]
    public async Task ST02_Req4_ClaimOpensOnlyThePlanJustBought()
    {
        await using var app = await Start();
        using var client = app.CreateClient();
        var people = app.Services.GetRequiredService<People>();
        var purchases = app.Services.GetRequiredService<Purchases>();
        var devices = app.Services.GetRequiredService<Devices>();

        // Someone typed this buyer's email at checkout; the buyer already owns another plan under it.
        var buyer = (await people.FindOrCreateAsync(Buyer))!;
        await purchases.RecordAsync(buyer, "cs_test_earlier", [("earlier-plan", 750)], Buyer, "usd", new Uri(FakeStripe.SiteUrl));
        await Deliver(client, PaidEvent());

        using var first = await Claim(client, Session);
        var key = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!;
        Assert.Equal(["test-shelf"], await Plans(key));

        // A browser confirmed for someone else stays theirs and gains only the plan bought, however often it claims.
        var other = (await people.FindOrCreateAsync("other@example.test"))!;
        await purchases.RecordAsync(other, "cs_test_other", [("other-plan", 750)], other.Email, "usd", new Uri(FakeStripe.SiteUrl));
        var joined = await devices.IssueAsync(other.Id);
        client.DefaultRequestHeaders.Add(Devices.Header, joined);
        var claims = await Task.WhenAll(Claim(client, Session), Claim(client, Session));
        Assert.All(claims, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(["other-plan", "test-shelf"], await Plans(joined));
        Assert.Equal(other.Id, (await devices.ResolveAsync(joined))!.PersonId);

        // A deleted buyer's orders open nothing, on a browser that only paid or anywhere else (PA-D21).
        await people.DeleteAsync(buyer.Id);
        Assert.Empty(await Plans(key));
        Assert.Equal(["other-plan"], await Plans(joined));

        async Task<string[]> Plans(string deviceKey) =>
            [.. (await devices.PurchasesAsync(deviceKey)).Select(p => p.PlanId).Order()];
    }

    [DockerFact]
    public async Task ST02_Req4_ABrowserThatOnlyPaidSavesItsBuildWithoutAnEmail()
    {
        await using var app = await Start();
        using var client = app.CreateClient();
        await Deliver(client, PaidEvent());
        using var claimed = await Claim(client, Session);
        client.DefaultRequestHeaders.Add(Devices.Header,
            (await claimed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!);

        using var saved = await client.PostAsJsonAsync("/api/v1/builds", new { planId = "test-shelf", version = 1, query = "" });

        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        await using var db = app.Db();
        Assert.Equal((await db.People.SingleAsync()).Id, (await db.Builds.SingleAsync()).PersonId);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/v1/me");
        Assert.Equal(1, me.GetProperty("builds").GetArrayLength());

        // A second browser that only paid can't open the first one's build, so it isn't handed its id.
        using var second = app.CreateClient();
        using var claimedAgain = await Claim(second, Session);
        second.DefaultRequestHeaders.Add(Devices.Header,
            (await claimedAgain.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!);
        using var refused = await second.PostAsJsonAsync("/api/v1/builds", new { planId = "test-shelf", version = 1, query = "" });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        // The build guide shows the words under this key (CR-12 Req 5).
        Assert.Equal("This build is saved on another device. Open the link in its email to pick it up here.",
            (await refused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty("build")[0].GetString());
        Assert.Single(await db.Builds.AsNoTracking().ToListAsync());
    }

    [DockerFact]
    public async Task ST02_Req3_ACheckoutAPromotionCodeMadeFreeStillGivesThePlan()
    {
        await using var app = await Start();
        using var client = app.CreateClient();

        app.Stripe.Lines = [("test-shelf", 0)];
        await Deliver(client, PaidEvent(paymentStatus: "no_payment_required"));
        using var claimed = await Claim(client, Session);
        var key = (await claimed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!;

        Assert.True(await app.Owns(key));
        await using var db = app.Db();
        Assert.Equal(0, (await db.Purchases.SingleAsync()).AmountCents);
        Assert.Single(await db.Links.ToListAsync());
    }

    [DockerFact]
    public async Task ST02_AC6_OnlyAFullRefundTakesThePlanAway()
    {
        await using var app = await Start();
        using var client = app.CreateClient();
        app.Stripe.Session = SessionJson("paid", "complete", DateTimeOffset.UtcNow);

        // Refunded before the paid event: Stripe is told to send it again.
        using (var early = await Send(client, RefundEvent(whole: true)))
            Assert.Equal(HttpStatusCode.ServiceUnavailable, early.StatusCode);
        await Deliver(client, PaidEvent());
        using var claimed = await Claim(client, Session);
        var key = (await claimed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!;

        await Deliver(client, RefundEvent(whole: false));
        Assert.True(await app.Owns(key));
        await using (var db = app.Db())
        {
            Assert.Null((await db.Purchases.SingleAsync()).RefundedAt);
            Assert.Null((await db.Links.SingleAsync()).RevokedAt);
        }

        // Stripe can't be reached to find the session: a failure, so it sends the refund again.
        app.Stripe.Down = true;
        using (var unreachable = await Send(client, RefundEvent(whole: true)))
            Assert.Equal(HttpStatusCode.ServiceUnavailable, unreachable.StatusCode);
        app.Stripe.Down = false;

        await Deliver(client, RefundEvent(whole: true));
        Assert.False(await app.Owns(key));
        await using var after = app.Db();
        Assert.NotNull((await after.Purchases.SingleAsync()).RefundedAt);
        Assert.NotNull((await after.Links.SingleAsync()).RevokedAt);
        using var gone = await Claim(client, Session);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [DockerFact]
    public async Task PAD34_AnOrderOfTwoPlansIsRecordedClaimedAndRefundedWhole()
    {
        using var smtp = new TestSmtpServer();
        await using var app = await Start(smtp);
        using var client = app.CreateClient();
        // A 50% code on a $15 and a $7.50 plan.
        app.Stripe.Lines = [("test-shelf", 750), ("other-plan", 375)];

        // Stripe can't say what was bought: nothing is recorded, so it sends the event again.
        app.Stripe.Down = true;
        using (var unreachable = await Send(client, PaidEvent()))
            Assert.Equal(HttpStatusCode.ServiceUnavailable, unreachable.StatusCode);
        app.Stripe.Down = false;
        await Task.WhenAll(Deliver(client, PaidEvent()), Deliver(client, PaidEvent()));

        await using var db = app.Db();
        var order = await db.Purchases.AsNoTracking().OrderBy(p => p.Id).ToListAsync();
        Assert.Equal([("test-shelf", 750), ("other-plan", 375)], order.Select(p => (p.PlanId, p.AmountCents)));
        Assert.Single(order.Select(p => p.OrderNumber).Distinct());
        var raw = await smtp.ReceiveAsync();
        Assert.Contains("Subject: Your Cut Once plans are ready", raw);
        Assert.Equal(2, TestSmtpServer.ReadPart(raw, "plain").Split("Open: " + FakeStripe.SiteUrl + "/unlock/").Length - 1);

        using var claimed = await Claim(client, Session);
        var body = await claimed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(["test-shelf", "other-plan"], body.GetProperty("planIds").EnumerateArray().Select(p => p.GetString()!));
        var devices = app.Services.GetRequiredService<Devices>();
        var key = body.GetProperty("deviceKey").GetString()!;
        Assert.Equal(2, (await devices.PurchasesAsync(key)).Count);

        app.Stripe.Session = SessionJson("paid", "complete", DateTimeOffset.UtcNow);
        await Deliver(client, RefundEvent(whole: false));
        Assert.Equal(2, (await devices.PurchasesAsync(key)).Count);
        await Deliver(client, RefundEvent(whole: true));
        Assert.Empty(await devices.PurchasesAsync(key));
        Assert.All(await db.Links.AsNoTracking().ToListAsync(), link => Assert.NotNull(link.RevokedAt));
        await Task.Delay(200);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task CR15_AC1_AC2_ACheckoutStillClearingOpensThePlanAndClearingChangesNothing()
    {
        using var smtp = new TestSmtpServer();
        await using var app = await Start(smtp);
        using var client = app.CreateClient();

        await Deliver(client, PaidEvent("unpaid"));
        var message = TestSmtpServer.ReadPart(await smtp.ReceiveAsync(), "plain");
        var key = await ClaimKey(client);
        Assert.True(await app.Owns(key));

        await Deliver(client, SucceededEvent());

        Assert.True(await app.Owns(key));
        await using var db = app.Db();
        var purchase = await db.Purchases.SingleAsync();
        Assert.Contains(purchase.OrderNumber, message);
        Assert.Null(purchase.PaymentFailedAt);
        Assert.Null((await db.Links.SingleAsync()).RevokedAt);
        await Task.Delay(200);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task CR15_Req2_ASuccessThatArrivesFirstRecordsThePurchaseOnce()
    {
        using var smtp = new TestSmtpServer();
        await using var app = await Start(smtp);
        using var client = app.CreateClient();

        await Deliver(client, SucceededEvent());
        await smtp.ReceiveAsync();
        await Deliver(client, PaidEvent("unpaid"));

        Assert.True(await app.Owns(await ClaimKey(client)));
        await using var db = app.Db();
        Assert.Single(await db.Purchases.ToListAsync());
        await Task.Delay(200);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task CR15_AC3_AC4_AC6_AFailedPaymentLocksThePlanForGoodAndSendsOneEmail()
    {
        using var smtp = new TestSmtpServer();
        await using var app = await Start(smtp);
        using var client = app.CreateClient();
        await Deliver(client, PaidEvent("unpaid"));
        await smtp.ReceiveAsync();
        var key = await ClaimKey(client);

        var responses = await Task.WhenAll(Send(client, FailedEvent()), Send(client, FailedEvent()));
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        await Deliver(client, FailedEvent());
        var raw = await smtp.ReceiveAsync();

        // Neither a repeat of the completed event nor a late success reopens it.
        await Deliver(client, PaidEvent("unpaid"));
        await Deliver(client, SucceededEvent());

        Assert.False(await app.Owns(key));
        using (var gone = await Claim(client, Session))
            Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        await using var db = app.Db();
        var purchase = await db.Purchases.SingleAsync();
        Assert.NotNull(purchase.PaymentFailedAt);
        Assert.Null(purchase.RefundedAt);
        Assert.NotNull((await db.Links.SingleAsync()).RevokedAt);
        Assert.Contains("Subject: Your $7.50 payment didn't go through", raw);
        var message = TestSmtpServer.ReadPart(raw, "plain");
        Assert.Contains($"Past order {purchase.OrderNumber}", message);
        Assert.Contains("Your plan is locked until a payment goes through.", message);
        Assert.Contains($"Try the payment again: {FakeStripe.SiteUrl}/test-shelf", message);
        await Task.Delay(200);
        Assert.False(smtp.HasConnection);

        // Get my plans back leaves it out too.
        var (_, recovered) = await app.Services.GetRequiredService<Links>()
            .RecoverAsync(Buyer, new Uri(FakeStripe.SiteUrl));
        Assert.Empty(recovered);
    }

    [DockerFact]
    public async Task CR15_AC2_ClearingDoesNotBringBackADeletedBuyer()
    {
        await using var app = await Start();
        using var client = app.CreateClient();
        await Deliver(client, PaidEvent("unpaid"));
        await using var db = app.Db();
        var buyer = await db.People.AsNoTracking().SingleAsync();
        await app.Services.GetRequiredService<People>().DeleteAsync(buyer.Id);

        await Deliver(client, SucceededEvent());

        Assert.Empty(await db.People.AsNoTracking().ToListAsync());
        Assert.Null((await db.Purchases.AsNoTracking().SingleAsync()).Email);
    }

    [DockerFact]
    public async Task CR15_AC3_AFailureNamesTheOtherOrderThatStillOpensThePlan()
    {
        using var smtp = new TestSmtpServer();
        await using var app = await Start(smtp);
        using var client = app.CreateClient();
        await Deliver(client, PaidEvent("unpaid"));
        await smtp.ReceiveAsync();
        await Deliver(client, PaidEvent(session: "cs_test_again"));
        await smtp.ReceiveAsync();

        await Deliver(client, FailedEvent());

        var message = TestSmtpServer.ReadPart(await smtp.ReceiveAsync(), "plain");
        await using var db = app.Db();
        var open = await db.Purchases.SingleAsync(p => p.StripeSessionId == "cs_test_again");
        Assert.Contains($"your order {open.OrderNumber} still opens it", message);
        Assert.DoesNotContain("locked again", message);
    }

    [DockerFact]
    public async Task CR15_AC5_AFailureBeforeItsPurchaseIsRetriedThenLocksThePlan()
    {
        await using var app = await Start();
        using var client = app.CreateClient();

        using (var early = await Send(client, FailedEvent()))
            Assert.Equal(HttpStatusCode.ServiceUnavailable, early.StatusCode);
        await Deliver(client, PaidEvent("unpaid"));
        var key = await ClaimKey(client);
        Assert.True(await app.Owns(key));

        await Deliver(client, FailedEvent());
        Assert.False(await app.Owns(key));
    }

    [DockerFact]
    public async Task CR15_AC7_BuyingAgainAfterAFailureOpensThePlan()
    {
        await using var app = await Start();
        using var client = app.CreateClient();
        await Deliver(client, PaidEvent("unpaid"));
        var key = await ClaimKey(client);
        await Deliver(client, FailedEvent());

        client.DefaultRequestHeaders.Add(Devices.Header, key);
        using (var checkout = await client.PostAsJsonAsync(Checkout, new { planIds = new[] { "test-shelf" } }))
            Assert.Equal(HttpStatusCode.OK, checkout.StatusCode);
        await Deliver(client, PaidEvent(session: "cs_test_again"));
        using (var claimed = await Claim(client, "cs_test_again"))
            Assert.Equal(HttpStatusCode.OK, claimed.StatusCode);

        // The first order's failure sent again doesn't touch the second.
        await Deliver(client, FailedEvent());
        Assert.True(await app.Owns(key));
    }

    [DockerFact]
    public async Task ST02_Req7_NoEmailKeyTokenOrSecretIsLogged()
    {
        await using var app = await Start();
        using var client = app.CreateClient();
        app.Stripe.Session = SessionJson("paid", "complete", DateTimeOffset.UtcNow);
        using (var checkout = await client.PostAsJsonAsync(Checkout, new { planIds = new[] { "test-shelf" } }))
            checkout.EnsureSuccessStatusCode();
        await Deliver(client, PaidEvent());
        using var claimed = await Claim(client, Session);
        var key = (await claimed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!;
        await Deliver(client, RefundEvent(whole: true));
        await using var db = app.Db();
        var order = (await db.Purchases.SingleAsync()).OrderNumber;

        Assert.Contains(app.Logs.Lines, line => line.Contains(order));
        Assert.All(app.Logs.Lines, line =>
        {
            foreach (var secret in new[] { Buyer, key, FakeStripe.SecretKey, FakeStripe.WebhookSecret, Session, "/unlock/" })
                Assert.DoesNotContain(secret, line, StringComparison.OrdinalIgnoreCase);
        });
    }

    private static string PaidEvent(
        string paymentStatus = "paid", string type = "completed", string session = Session) =>
        "{\"type\":\"checkout.session." + type + "\",\"data\":{\"object\":"
        + SessionJson(paymentStatus, "complete", DateTimeOffset.UtcNow, session) + "}}";

    private static string SucceededEvent() => PaidEvent(type: "async_payment_succeeded");

    private static string FailedEvent() => PaidEvent("unpaid", type: "async_payment_failed");

    private static string SessionJson(
        string paymentStatus, string status, DateTimeOffset created, string session = Session) =>
        JsonSerializer.Serialize(new
        {
            id = session, status, payment_status = paymentStatus, created = created.ToUnixTimeSeconds(),
            currency = "usd", customer_details = new { email = "Buyer@Example.test" },
            metadata = new { planIds = "test-shelf" },
        });

    private static string RefundEvent(bool whole) =>
        JsonSerializer.Serialize(new
        {
            type = "charge.refunded",
            data = new { @object = new { refunded = whole, payment_intent = FakeStripe.PaymentIntent } },
        });

    private static Task<HttpResponseMessage> Send(HttpClient client, string body) =>
        FakeStripe.Send(client, body, FakeStripe.Sign(body));

    private static async Task Deliver(HttpClient client, string body, DateTimeOffset? at = null)
    {
        using var response = await FakeStripe.Send(client, body, FakeStripe.Sign(body, at));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static Task<HttpResponseMessage> Claim(HttpClient client, string sessionId) =>
        client.PostAsJsonAsync("/api/v1/purchases/claim", new { sessionId });

    private static async Task<string> ClaimKey(HttpClient client)
    {
        using var claimed = await Claim(client, Session);
        return (await claimed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("deviceKey").GetString()!;
    }

    private async Task<App> Start(TestSmtpServer? smtp = null, TestClock? clock = null) =>
        new(await postgres.CreateEmptyDatabaseAsync(), smtp, clock);

    /// <summary>The real app and database, with one paid test plan and Stripe's API replaced.</summary>
    private sealed class App(string connectionString, TestSmtpServer? smtp, TestClock? clock) : WebApplicationFactory<Program>
    {
        public FakeStripe Stripe { get; } = new();

        public LogLines Logs { get; } = new();

        public PlansDbContext Db() => Services.GetRequiredService<IDbContextFactory<PlansDbContext>>().CreateDbContext();

        public Task<bool> Owns(string key) => Services.GetRequiredService<Devices>().OwnsAsync(key, "test-shelf");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Plans", connectionString);
            builder.UseSetting("Plans:Released", "test-shelf");
            builder.UseSetting("SITE_URL", FakeStripe.SiteUrl);
            builder.UseSetting("STRIPE_SECRET_KEY", FakeStripe.SecretKey);
            builder.UseSetting("STRIPE_WEBHOOK_SECRET", FakeStripe.WebhookSecret);
            builder.UseSetting("SMTP_HOST", smtp is null ? "" : "127.0.0.1");
            if (smtp is not null)
            {
                builder.UseSetting("SMTP_PORT", smtp.Port.ToString(System.Globalization.CultureInfo.InvariantCulture));
                builder.UseSetting("MAIL_FROM", "Cut Once <sender@example.test>");
                builder.UseSetting("SMTP_USER", "");
                builder.UseSetting("SMTP_PASSWORD", "");
            }

            builder.ConfigureLogging(logging => logging.AddProvider(Logs).AddFilter<LogLines>(null, LogLevel.Trace));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IReferenceDataProvider>();
                services.AddSingleton<IReferenceDataProvider>(InMemoryReferenceDataProvider.Default());
                services.RemoveAll<IPlanGenerator>();
                services.AddSingleton<IPlanGenerator>(
                    new TestShelfPlan(paid: true, priceCents: 1500, build: PlanBuild.FirstBuild));
                services.AddHttpClient<StripeApi>().ConfigurePrimaryHttpMessageHandler(() => Stripe);
                if (clock is not null)
                    services.AddSingleton<TimeProvider>(clock);
            });
        }
    }

    internal sealed class LogLines: ILoggerProvider, ILogger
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

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => now;
        public void Advance(TimeSpan elapsed) => now += elapsed;
    }
}

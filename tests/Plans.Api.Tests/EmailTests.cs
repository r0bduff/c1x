using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Plans.Api.Email;
using Plans.Core.Engine;
using Plans.Api.Tests.Infrastructure;
using Plans.Data.Accounts;

namespace Plans.Api.Tests;

public sealed class EmailTests
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(10);
    private static readonly Person Buyer = new() { Id = 42, Email = "buyer@example.test" };
    private static readonly PlanEmailLink Purchase = new(
        "Power & Tool Wall", "C1X-7K4Q2M", new("https://cutonce.example/unlock/purchase-token"));
    private static readonly PlanEmailLink Build = new(
        "Tote Storage Wall", "91½ in wide · 20 totes", new("https://cutonce.example/unlock/build-token"),
        [("Wide", "91½ in"), ("Totes", "20")]);
    private static readonly DateTimeOffset Day = new(2026, 12, 27, 18, 0, 0, TimeSpan.Zero);
    private static readonly OrderLine Shelf =
        new("power-tool-wall", "Power & Tool Wall", 1000, 0, 1000, Purchase.Url);

    private static EmailContent Bought(params OrderLine[] lines) => EmailTemplates.Purchase("C1X-7K4Q2M", Day, lines);

    [Fact]
    public async Task ST04_AC1_PurchaseSendsFromConfiguredAddressWithOrderAndUnlockLink()
    {
        var message = await DeliverAsync(Bought(Shelf));
        Assert.Contains("Subject: Your Power & Tool Wall plan is ready", message);
        var text = TestSmtpServer.ReadPart(message, "plain");
        var html = TestSmtpServer.ReadPart(message, "html");
        Assert.Contains("Order C1X-7K4Q2M, Dec 27, 2026", text);
        Assert.Contains("Total paid: $10.00", text);
        Assert.DoesNotContain("Sales tax", text);
        Assert.Contains("Power &amp; Tool Wall", html);
        Assert.Contains("Thank you for your purchase!", html);
        Assert.Contains("https://cutonce.example/email/power-tool-wall.png", html);
        Assert.Contains("Keep this email.", text);
        Assert.Contains("Within 30 days", text);
        AssertLink(text, html, "Open", Purchase.Url);
        AssertNewFooter(text, html);
    }

    [Fact]
    public void SeveralPlansWithACodeAndTaxAddUp()
    {
        var text = Bought(Shelf with { DiscountCents = 500, PaidCents = 540 },
            new("file-cabinet-workbench", "Workbench", 1500, 750, 810, Purchase.Url)).Text;
        Assert.Contains("50% code: −$12.50", text);
        Assert.Contains("Sales tax: $1.00", text);
        Assert.Contains("Total paid: $13.50", text);
    }

    [Fact]
    public async Task CR16_AC3_PurchaseNamesTheCardStatementInBothParts()
    {
        var message = await DeliverAsync(Bought(Shelf));
        const string words = "Your card statement will show LINK.COM* CUT ONCE. Your receipt comes separately from Link";
        Assert.Contains(words, TestSmtpServer.ReadPart(message, "plain"));
        Assert.Contains(words, TestSmtpServer.ReadPart(message, "html"));
    }

    /// <summary>The purchase email shows a picture of every plan it can sell.</summary>
    [Fact]
    public void EveryPaidPlanHasAnEmailPicture()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Plans.sln")))
            folder = folder.Parent!;
        using var app = new ApiFactory { Plans = [], KeepRegisteredPlans = true };
        var paid = app.Services.GetServices<IPlanGenerator>().Select(p => p.Identity)
            .Where(p => p.Access == PlanAccess.Paid);
        Assert.All(paid, p => Assert.True(
            File.Exists(Path.Combine(folder.FullName, "web", "public", "email", $"{p.Id}.png")), p.Id));
    }

    [Fact]
    public async Task ST18_AC1_TheThankYouHasTheCodeAndTheStorysWords()
    {
        var plans = new Uri("https://cutonce.example/plans");
        var message = await DeliverAsync(EmailTemplates.BuildCode("BUILDCODE1", plans));
        Assert.Contains("Subject: Your 50% off code", message);
        var text = TestSmtpServer.ReadPart(message, "plain");
        var html = TestSmtpServer.ReadPart(message, "html");
        const string review = "If we show your review, we'll say you got a discount for sending it.";
        Assert.Contains("Thanks for showing us your build!", text);
        Assert.Contains("Here's your code for 50% off your next purchase: BUILDCODE1. Enter it at checkout. It works once and takes 50% off your whole order.", text);
        Assert.Contains(review, text);
        Assert.Contains("Thanks for showing us your build", html);
        Assert.Contains(">BUILDCODE1</p>", html);
        Assert.Contains(review, html);
        AssertLink(text, html, "Check out our other projects", plans);
        AssertNewFooter(text, html);
    }

    [Fact]
    public async Task CR15_AC3_PaymentFailedSaysThePlanIsLockedAgainAndLinksThePlanPage()
    {
        var page = new Uri("https://cutonce.example/power-tool-wall");
        var message = await DeliverAsync(EmailTemplates.PaymentFailed("C1X-7K4Q2M", Day, [Shelf], page));
        Assert.Contains("Subject: Your $10.00 payment didn't go through", message);
        var text = TestSmtpServer.ReadPart(message, "plain");
        var html = TestSmtpServer.ReadPart(message, "html");
        Assert.Contains("You were not billed. The $10.00 was not taken.", text);
        Assert.Contains("Your plan is locked until a payment goes through. Your saved sizes are kept.", text);
        Assert.Contains("Past order C1X-7K4Q2M, Dec 27, 2026", text);
        AssertLink(text, html, "Try the payment again", page);
        AssertNewFooter(text, html);
    }

    [Fact]
    public void AFailedOrderOfSeveralPlansNamesEachOneAndWhichStillOpen()
    {
        var email = EmailTemplates.PaymentFailed("C1X-7K4Q2M", Day,
            [Shelf with { PlanName = "Workbench" }, Shelf with { PlanName = "Cold frame", OpenOrder = "C1X-3HN8WZ" }],
            new Uri("https://cutonce.example/plans"));
        Assert.Contains("Locked until a payment goes through: Workbench.", email.Text);
        Assert.Contains("You don't need to buy the Cold frame again: your order C1X-3HN8WZ still opens it", email.Text);
        Assert.Contains("Try the payment again: https://cutonce.example/plans", email.Text);
    }

    [Fact]
    public async Task ST04_AC2_SavedBuildSendsSizeSummaryAndUnlockLink()
    {
        var message = await DeliverAsync(EmailTemplates.SavedBuild(Build));
        Assert.Contains("Subject: Your Tote Storage Wall build is saved", message);
        Assert.Contains("Reply-To: support@cutonce.build", message);
        var text = TestSmtpServer.ReadPart(message, "plain");
        var html = WebUtility.HtmlDecode(TestSmtpServer.ReadPart(message, "html"));
        Assert.Contains(Build.Detail, text);
        Assert.Contains(">Wide</td>", html);
        Assert.Contains(">91½ in</td>", html);
        Assert.Contains("Open it on any phone or computer.", text);
        Assert.DoesNotContain("refund", text);
        Assert.DoesNotContain("refund", html);
        AssertLink(text, html, "Open my build guide", Build.Url);
        AssertNewFooter(text, html);
    }

    [Fact]
    public async Task ST04_AC3_PlansBackSendsTwoPurchasesAndOneBuildInOneMessage()
    {
        PlanEmailLink[] links =
        [
            Purchase with { Bought = true },
            new("File Cabinet Workbench", "C1X-3HN8WZ", new("https://cutonce.example/unlock/other-purchase-token"), Bought: true),
            Build,
        ];
        var message = await DeliverAsync(EmailTemplates.PlansBack(links));
        Assert.Contains("Subject: Your Cut Once plan links", message);
        var text = TestSmtpServer.ReadPart(message, "plain");
        var html = TestSmtpServer.ReadPart(message, "html");
        Assert.Contains("Older links keep working too.", text);
        Assert.Contains("Order C1X-7K4Q2M", text);
        Assert.True(text.IndexOf("Plans you've purchased", StringComparison.Ordinal)
            < text.IndexOf("Projects you've saved", StringComparison.Ordinal));
        foreach (var link in links)
        {
            Assert.Contains(link.Detail, WebUtility.HtmlDecode(html));
            AssertLink(text, html, "Open", link.Url);
        }
        AssertNewFooter(text, html);
    }

    [Fact]
    public async Task ST04_AC4_RefusalRetriesThreeTimesAfterTheResponseAndLogsOnlyThePerson()
    {
        using var smtp = new TestSmtpServer();
        var clock = new RetryClock();
        var logger = new EmailLog();
        var queued = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishResponse = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var factory = CreateApi(smtp, Bought(Shelf), logger, clock, async () =>
        {
            queued.SetResult();
            await finishResponse.Task.WaitAsync(TestTimeout);
        });
        using var client = factory.CreateClient();
        var responseTask = client.PostAsync("/email-test", null);
        await queued.Task.WaitAsync(TestTimeout);
        try
        {
            Assert.False(responseTask.IsCompleted);
            Assert.False(smtp.HasConnection);
        }
        finally
        {
            finishResponse.SetResult();
        }
        using var response = await responseTask.WaitAsync(TestTimeout);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        for (var attempt = 0; attempt < 4; attempt++)
        {
            await smtp.ReceiveAsync(refuse: true);
            if (attempt < 3)
                await clock.AdvanceToRetryAsync(TimeSpan.FromMinutes(new[] { 1, 3, 6 }[attempt]));
        }
        Assert.Equal("Email delivery failed after three retries for person 42.", await logger.NextAsync());
        Assert.False(clock.HasRetry);
        Assert.False(smtp.HasConnection);
    }

    [Fact]
    public async Task ST04_AC5_NoSmtpHostSkipsAllEmailAndKeepsTheApiAvailable()
    {
        using var smtp = new TestSmtpServer();
        var logger = new EmailLog();
        using var factory = CreateApi(smtp, EmailTemplates.SavedBuild(Build), logger, enabled: false);
        using var client = factory.CreateClient();
        Assert.Equal("Email sending is skipped because SMTP_HOST is unset.", await logger.NextAsync());

        using var health = await client.GetAsync("/api/v1/health");
        using var plans = await client.GetAsync("/api/v1/plans");
        using var response = await client.PostAsync("/email-test", null);
        using var second = await client.PostAsync("/email-test", null);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal(HttpStatusCode.OK, plans.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);
        Assert.False(logger.HasLog);
        Assert.False(smtp.HasConnection);
    }

    private static async Task<string> DeliverAsync(EmailContent email)
    {
        using var smtp = new TestSmtpServer();
        using var factory = CreateApi(smtp, email, new EmailLog());
        using var client = factory.CreateClient();
        using var response = await client.PostAsync("/email-test", null).WaitAsync(TestTimeout);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var message = await smtp.ReceiveAsync();
        var from = new MailAddress(Regex.Match(message, @"(?m)^From: (.*)$").Groups[1].Value);
        Assert.Equal("Cut Once Test", from.DisplayName);
        Assert.Equal("sender@example.test", from.Address);
        Assert.Contains($"To: {Buyer.Email}", message);
        Assert.False(smtp.HasConnection);
        return message;
    }

    // The caller stories issue the URLs and record the purchase or build. This endpoint exercises
    // the real API registration and the response callback with the same inputs those callers supply.
    private static WebApplicationFactory<Program> CreateApi(
        TestSmtpServer smtp, EmailContent email, EmailLog logger, RetryClock? clock = null,
        Func<Task>? beforeResponse = null, bool enabled = true) =>
        new ApiFactory
        {
            Settings = new Dictionary<string, string>
            {
                ["SMTP_HOST"] = enabled ? "127.0.0.1" : "",
                ["SMTP_PORT"] = smtp.Port.ToString(CultureInfo.InvariantCulture),
                ["SMTP_USER"] = "",
                ["SMTP_PASSWORD"] = "",
                ["MAIL_FROM"] = "Cut Once Test <sender@example.test>",
            },
        }.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ILogger<EmailSender>>(logger);
            if (clock is not null)
                services.AddSingleton<TimeProvider>(clock);
            services.AddSingleton<IStartupFilter>(new EmailEndpoint(email, beforeResponse));
        }));

    private static void AssertLink(string text, string html, string label, Uri url)
    {
        Assert.Contains($"{label}: {url}", text);
        Assert.Contains($"href=\"{url.AbsoluteUri}\"", html);
        Assert.Contains($">{label}</a>", html);
    }

    private static void AssertNewFooter(string text, string html)
    {
        Assert.EndsWith("Questions? Contact us at support@cutonce.build", text.TrimEnd());
        Assert.Contains("https://cutonce.example/email/logo.png", html);
        Assert.Contains("https://cutonce.example/email/mark.png", html);
    }

    private sealed class EmailEndpoint(EmailContent email, Func<Task>? beforeResponse) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Map("/email-test", endpoint => endpoint.Run(async context =>
            {
                context.RequestServices.GetRequiredService<EmailSender>().SendAfterResponse(context.Response, Buyer, email);
                if (beforeResponse is not null)
                    await beforeResponse();
                context.Response.StatusCode = StatusCodes.Status202Accepted;
            }));
            next(app);
        };
    }

    private sealed class EmailLog : ILogger<EmailSender>
    {
        private readonly Channel<string> entries = Channel.CreateUnbounded<string>();
        public bool HasLog => entries.Reader.TryPeek(out _);
        public Task<string> NextAsync() => entries.Reader.ReadAsync().AsTask().WaitAsync(TestTimeout);
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            entries.Writer.TryWrite(formatter(state, exception) + exception);
    }

    internal sealed class RetryClock : TimeProvider
    {
        private readonly Channel<RetryTimer> timers = Channel.CreateUnbounded<RetryTimer>();
        private long ticks;

        public bool HasRetry => timers.Reader.TryPeek(out _);
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Interlocked.Read(ref ticks);

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new RetryTimer(callback, state, dueTime);
            timers.Writer.TryWrite(timer);
            return timer;
        }

        public async Task AdvanceToRetryAsync(TimeSpan expected)
        {
            var timer = await timers.Reader.ReadAsync().AsTask().WaitAsync(TestTimeout);
            Assert.Equal(expected, timer.Delay);
            Interlocked.Add(ref ticks, timer.Delay.Ticks);
            timer.Fire();
        }

        private sealed class RetryTimer(TimerCallback callback, object? state, TimeSpan delay) : ITimer
        {
            public TimeSpan Delay => delay;
            public void Fire() => callback(state);
            public bool Change(TimeSpan dueTime, TimeSpan period) => throw new NotSupportedException();
            public void Dispose() { }
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}

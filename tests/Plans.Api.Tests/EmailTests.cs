using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Text;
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
        "Tote Storage Wall", "4 bays × 5 rows · 91½ in wide × 84½ in tall · free-standing",
        new("https://cutonce.example/unlock/build-token"));
    private const string SupportFooter =
        "Questions? Use the Support page at cutonce.build/support. Replies to this address aren't read.";

    [Fact]
    public async Task ST04_AC1_PurchaseSendsFromConfiguredAddressWithOrderAndUnlockLink()
    {
        var message = await DeliverAsync(EmailTemplates.Purchase(Purchase));
        Assert.Contains("Subject: Your Power & Tool Wall plan from Cut Once", message);
        var text = ReadPart(message, "plain");
        var html = ReadPart(message, "html");
        Assert.Contains(Purchase.Detail, text);
        Assert.Contains(Purchase.Detail, html);
        Assert.Contains("Power &amp; Tool Wall", html);
        Assert.Contains("Your plan is ready", html);
        Assert.Contains("Keep this email.", text);
        Assert.Contains("Within 30 days", text);
        AssertLink(text, html, "Open my plan", Purchase.Url);
        AssertFooter(text, html);
    }

    [Fact]
    public async Task ST04_AC2_SavedBuildSendsSizeSummaryAndUnlockLink()
    {
        var message = await DeliverAsync(EmailTemplates.SavedBuild(Build));
        Assert.Contains("Subject: Your Tote Storage Wall build is saved", message);
        var text = ReadPart(message, "plain");
        var html = ReadPart(message, "html");
        Assert.Contains(Build.Detail, text);
        Assert.Contains(Build.Detail, WebUtility.HtmlDecode(html));
        Assert.Contains("Open it on any phone or computer. You'll confirm your email once.", text);
        Assert.DoesNotContain("refund", text);
        Assert.DoesNotContain("refund", html);
        AssertLink(text, html, "Pick up my build", Build.Url);
        AssertFooter(text, html);
    }

    [Fact]
    public async Task ST04_AC3_PlansBackSendsTwoPurchasesAndOneBuildInOneMessage()
    {
        PlanEmailLink[] links =
        [
            Purchase,
            new("File Cabinet Workbench", "C1X-3HN8WZ", new("https://cutonce.example/unlock/other-purchase-token")),
            Build,
        ];
        var message = await DeliverAsync(EmailTemplates.PlansBack(links));
        Assert.Contains("Subject: Your plan links from Cut Once", message);
        var text = ReadPart(message, "plain");
        var html = ReadPart(message, "html");
        Assert.Contains("Older links keep working too.", text);
        var rows = Regex.Matches(html, "<li[^>]*>.*?</li>", RegexOptions.Singleline);
        Assert.Equal(3, rows.Count);
        for (var i = 0; i < links.Length; i++)
        {
            var row = WebUtility.HtmlDecode(rows[i].Value);
            Assert.Contains(links[i].PlanName, row);
            Assert.Contains(links[i].Detail, row);
            AssertLink(text, rows[i].Value, "Open", links[i].Url);
        }
        AssertFooter(text, html);
    }

    [Fact]
    public async Task ST04_AC4_RefusalRetriesThreeTimesAfterTheResponseAndLogsOnlyThePerson()
    {
        using var smtp = new TestSmtpServer();
        var clock = new RetryClock();
        var logger = new EmailLog();
        var queued = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishResponse = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var factory = CreateApi(smtp, EmailTemplates.Purchase(Purchase), logger, clock, async () =>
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

    private static string ReadPart(string message, string subtype)
    {
        var part = Regex.Match(message, $@"Content-Type: text/{subtype}[^\r\n]*\r?\n(?:[^\r\n]+\r?\n)*\r?\n([A-Za-z0-9+/=\r\n]+)(?=--)");
        Assert.True(part.Success, $"Missing encoded text/{subtype} part.");
        return Encoding.UTF8.GetString(Convert.FromBase64String(part.Groups[1].Value));
    }

    private static void AssertLink(string text, string html, string label, Uri url)
    {
        Assert.Contains($"{label}: {url}", text);
        Assert.Contains($"href=\"{url.AbsoluteUri}\"", html);
        Assert.Contains($">{label}</a>", html);
    }

    private static void AssertFooter(string text, string html)
    {
        Assert.EndsWith(SupportFooter, text.TrimEnd());
        Assert.EndsWith(SupportFooter, Regex.Replace(html, "<[^>]+>", "").TrimEnd());
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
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

    private sealed class RetryClock : TimeProvider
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

    internal sealed class TestSmtpServer : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        private readonly string recipient;
        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
        public bool HasConnection => listener.Pending();

        public TestSmtpServer(string recipient = "buyer@example.test")
        {
            this.recipient = recipient;
            listener.Start();
        }

        public async Task<string> ReceiveAsync(bool refuse = false)
        {
            using var timeout = new CancellationTokenSource(TestTimeout);
            var ct = timeout.Token;
            using var client = await listener.AcceptTcpClientAsync(ct);
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            await using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true)
                { AutoFlush = true, NewLine = "\r\n" };
            await writer.WriteLineAsync("220 fake ESMTP".AsMemory(), ct);

            var message = new StringBuilder();
            var recipients = new List<string>();
            while (await reader.ReadLineAsync(ct) is { } line)
            {
                if (line == "QUIT")
                {
                    await writer.WriteLineAsync("221 Goodbye".AsMemory(), ct);
                    break;
                }

                if (line.StartsWith("MAIL FROM:", StringComparison.Ordinal))
                {
                    Assert.Contains("<sender@example.test>", line);
                    if (refuse)
                    {
                        await writer.WriteLineAsync("550 Refused buyer@example.test and purchase-token".AsMemory(), ct);
                        return "";
                    }
                }

                if (line.StartsWith("RCPT TO:", StringComparison.Ordinal))
                    recipients.Add(line);
                if (line == "DATA")
                {
                    Assert.Equal($"RCPT TO:<{recipient}>", Assert.Single(recipients));
                    await writer.WriteLineAsync("354 End with dot".AsMemory(), ct);
                    while (await reader.ReadLineAsync(ct) is { } data && data != ".")
                        message.Append(data).Append('\n');
                }
                await writer.WriteLineAsync("250 OK".AsMemory(), ct);
            }
            Assert.NotEmpty(message.ToString());
            return message.ToString();
        }

        public void Dispose() => listener.Stop();
    }
}

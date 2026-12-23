using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Plans.Api.Payments;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>EP-Plan-Engine/CR-45: a live paid plan is served only when its id is in <c>Plans:Released</c>.</summary>
public class ReleasedPlansApiTests
{
    private static readonly string[] Paid = ["drill-battery-wall", "file-cabinet-workbench", "cold-frame"];

    /// <summary>The real plans and Stripe faked. The empty default is the live site's.</summary>
    private static WebApplicationFactory<Program> Real(
        string released = "", bool showUnreleased = false, FakeStripe? stripe = null, Logs? logs = null) =>
        new ApiFactory
        {
            Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
            Released = released, ShowUnreleased = showUnreleased,
            Settings = new Dictionary<string, string>
            {
                ["SITE_URL"] = FakeStripe.SiteUrl,
                ["STRIPE_SECRET_KEY"] = FakeStripe.SecretKey,
            },
        }.WithWebHostBuilder(builder =>
        {
            if (logs is not null)
                builder.ConfigureLogging(logging => logging.AddProvider(logs));
            builder.ConfigureTestServices(services => services.AddHttpClient<StripeApi>()
                .ConfigurePrimaryHttpMessageHandler(() => stripe ?? new FakeStripe()));
        });

    private static async Task<string[]> Listed(HttpClient client) =>
        [.. (await client.GetJson("/api/v1/plans")).EnumerateArray().Select(p => p.Str("id"))];

    private static Task<HttpResponseMessage> Buy(HttpClient client, string id) =>
        client.PostAsJsonAsync($"/api/v1/plans/{id}/checkout", new { query = "" });

    /// <summary>Status and body, with the id swapped for a marker and the per-request trace id dropped.</summary>
    private static async Task<string> Answer(Task<HttpResponseMessage> request, string id)
    {
        using var response = await request;
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
        body.Remove("traceId");
        return $"{(int)response.StatusCode} {body.ToJsonString().Replace(id, "{id}", StringComparison.Ordinal)}";
    }

    private static async Task<string[]> Answers(HttpClient client, string id) =>
    [
        await Answer(client.GetAsync($"/api/v1/plans/{id}"), id),
        await Answer(client.PostAsJsonAsync($"/api/v1/plans/{id}/configure", new { }), id),
        await Answer(client.PostAsJsonAsync($"/api/v1/plans/{id}/configure", new { version = 1 }), id),
        await Answer(Buy(client, id), id),
    ];

    [Fact]
    public async Task CR45_AC1_WithNothingReleasedTheListHoldsOnlyTheToteWall()
    {
        using var app = Real();

        Assert.Equal(["tote-wall"], await Listed(app.CreateClient()));
    }

    [Theory]
    [InlineData("drill-battery-wall")]
    [InlineData("file-cabinet-workbench")]
    [InlineData("cold-frame")]
    public async Task CR45_AC2_AHiddenPlanAnswersLikeAnUnknownIdAndStripeIsNeverCalled(string id)
    {
        var stripe = new FakeStripe();
        using var app = Real(stripe: stripe);
        var client = app.CreateClient();

        var hidden = await Answers(client, id);

        Assert.All(hidden, answer => Assert.StartsWith("404 ", answer));
        Assert.Equal(await Answers(client, "no-such-plan"), hidden);
        Assert.Empty(stripe.Created);
    }

    [Fact]
    public async Task CR45_AC3_TheReleasedPlansAreServedAndSoldAndTheOtherStaysHidden()
    {
        var stripe = new FakeStripe();
        using var app = Real(" cold-frame , drill-battery-wall", stripe: stripe);
        var client = app.CreateClient();

        Assert.Equal(["tote-wall", "drill-battery-wall", "cold-frame"], await Listed(client));
        foreach (var id in new[] { "cold-frame", "drill-battery-wall" })
        {
            using var checkout = await Buy(client, id);
            Assert.Equal(HttpStatusCode.OK, checkout.StatusCode);
        }
        Assert.Equal(2, stripe.Created.Count);
        Assert.Equal(await Answers(client, "no-such-plan"), await Answers(client, "file-cabinet-workbench"));
    }

    [Theory]
    [InlineData("no-such-plan")]
    [InlineData("tote-wall")]
    [InlineData("Cold-Frame")] // ids match exactly
    public async Task CR45_AC4_AWrongIdWarnsOnceAndServesNothingMore(string id)
    {
        var logs = new Logs();
        using var app = Real($"{id},{id}", logs: logs);

        Assert.Equal(["tote-wall"], await Listed(app.CreateClient()));
        Assert.Contains($"\"{id}\"", Assert.Single(logs.Warnings));
    }

    [Fact]
    public async Task CR45_AC4_AComingPlansIdWarnsAndStaysHidden()
    {
        var logs = new Logs();
        using var app = new ApiFactory { Plans = [new TestShelfPlan(paid: true, coming: true)], Released = "test-shelf" }
            .WithWebHostBuilder(builder => builder.ConfigureLogging(logging => logging.AddProvider(logs)));

        Assert.Empty(await Listed(app.CreateClient()));
        Assert.Contains("\"test-shelf\"", Assert.Single(logs.Warnings));
    }

    [Fact]
    public async Task CR45_AC5_ShowUnreleasedServesAndSellsEveryPlanWithNothingReleased()
    {
        using var app = Real(showUnreleased: true);
        var client = app.CreateClient();

        Assert.Equal(Paid.Prepend("tote-wall"), await Listed(client));
        foreach (var id in Paid)
        {
            using var checkout = await Buy(client, id);
            Assert.Equal(HttpStatusCode.OK, checkout.StatusCode);
        }
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("cold-frame,tote-wall", false)]
    public async Task CR45_AC6_TheToteWallIsTheSameWhateverTheSettings(string released, bool showUnreleased)
    {
        using var live = Real();
        using var other = Real(released, showUnreleased);
        var (a, b) = (live.CreateClient(), other.CreateClient());

        Assert.Equal((await a.GetJson("/api/v1/plans/tote-wall")).ToString(), (await b.GetJson("/api/v1/plans/tote-wall")).ToString());
        Assert.Equal((await a.PostJson("/api/v1/plans/tote-wall/configure", "{}")).ToString(),
            (await b.PostJson("/api/v1/plans/tote-wall/configure", "{}")).ToString());
    }

    [Fact]
    public void CR45_AC7_TheLiveComposeFilePassesPlansReleasedAndItIsEmptyWhenUnset()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Plans.sln")))
            folder = folder.Parent;
        var compose = File.ReadAllText(Path.Combine(folder!.FullName, "deploy", "docker-compose.yml"));

        Assert.Matches(new Regex(@"^\s+Plans__Released: ""\$\{PLANS_RELEASED:-\}""", RegexOptions.Multiline), compose);
    }

    [Theory]
    [InlineData("", "Paid plans served: none. Hidden: cold-frame, drill-battery-wall, file-cabinet-workbench.")]
    [InlineData("cold-frame", "Paid plans served: cold-frame. Hidden: drill-battery-wall, file-cabinet-workbench.")]
    public void CR45_AC8_TheStartUpLogNamesTheServedAndHiddenPaidPlans(string released, string line)
    {
        var logs = new Logs();
        using var app = Real(released, logs: logs);
        using var client = app.CreateClient();

        Assert.Single(logs.Lines, l => l == line);
        Assert.Empty(logs.Warnings);
    }

    private sealed class Logs : ILoggerProvider
    {
        private readonly ConcurrentQueue<(LogLevel Level, string Category, string Text)> _entries = new();

        public IEnumerable<string> Lines => _entries.Select(e => e.Text);

        public IEnumerable<string> Warnings => _entries
            .Where(e => e.Level == LogLevel.Warning && e.Category == "Plans.Core.Engine.PlanCatalog").Select(e => e.Text);

        public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

        public void Dispose()
        {
        }

        private sealed class Logger(Logs logs, string category) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
                logs._entries.Enqueue((logLevel, category, formatter(state, exception)));
        }
    }
}

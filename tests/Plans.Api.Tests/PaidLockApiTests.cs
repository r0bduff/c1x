using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Plans.Api.Contracts;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

/// <summary>
/// EP-Paid-Plans/ST-01: the lock, as a device that owns nothing sees it. No database here: a request that reached
/// it would fail. What a buying device sees is in Plans.Data.Tests.
/// </summary>
public class PaidLockApiTests
{
    private const string Shelf = "/api/v1/plans/test-shelf";

    /// <summary>A width and shelf count no preset offers.</summary>
    private const string Uncommon = """{"inputs":{"width":29.5,"shelves":4}}""";

    private static ApiFactory PaidShelf() => new() { Plans = [new TestShelfPlan(paid: true) { StepText = true }] };

    private static bool IsHalfInch(JsonElement number) => number.GetDecimal() % 0.5m == 0;

    [Fact]
    public async Task ST01_AC1_WithoutAKeyAPaidPlanAnswersTheLockedPreview()
    {
        using var app = PaidShelf();
        var response = await app.CreateClient().PostJson(Shelf + "/configure", Uncommon);

        Assert.Equal("ok", response.Str("outcome"));
        Assert.True(response.GetProperty("locked").GetBoolean());
        Assert.All(["boardLayout", "sheetLayout", "storyStick"], name => Assert.False(response.TryGetProperty(name, out _), name));

        var parts = response.Items("parts");
        Assert.NotEmpty(parts);
        Assert.All(parts, part =>
        {
            Assert.All(["length", "width", "thickness"], name => Assert.True(IsHalfInch(part.GetProperty(name)), name));
            Assert.All(["min", "size"], name => Assert.All(part.GetProperty(name).EnumerateObject(), axis => Assert.True(IsHalfInch(axis.Value), name)));
            Assert.All(part.Items("cuts"), cut => Assert.All(
                cut.EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.Number), p => Assert.True(IsHalfInch(p.Value), p.Name)));
        });
        Assert.Contains(parts, part => part.Items("cuts").Length > 0);
        Assert.Equal("29 1/2\"", response.GetProperty("extent").Str("widthText"));
        Assert.NotEmpty(response.Items("buyList"));
        Assert.NotEmpty(response.Items("summary"));

        var steps = response.Items("steps");
        Assert.All(steps, step =>
        {
            Assert.All(["caption", "check", "caution"], name => Assert.False(step.TryGetProperty(name, out _), name));
            Assert.All(["number", "phase", "title", "people", "partNumbers", "worksOn"], name => Assert.True(step.TryGetProperty(name, out _), name));
        });
    }

    [Fact]
    public async Task ST01_AC1_InvalidInputsGetTheSameErrorsAsAFreePlan()
    {
        using var app = PaidShelf();
        var response = await app.CreateClient().PostJson(Shelf + "/configure", """{"inputs":{"width":48}}""");

        Assert.Equal("invalid", response.Str("outcome"));
        Assert.Equal("SHELF_TOO_WIDE", Assert.Single(response.Items("validation")).Str("code"));
        Assert.Empty(response.Items("boardLayout"));
    }

    [Fact]
    public void ST01_AC1_ATurnedPartsExtentIsRoundedToo()
    {
        var part = new Part
        {
            Id = "brace", PartNumber = "B-01", Name = "Brace", Role = PartRole.Cut, Stock = "2x4", Length = 24, Width = 3.5m, Thickness = 1.5m,
            Min = new Vec3(0, 0, 0), Orientation = new(PartDimension.Length, PartDimension.Width, PartDimension.Thickness),
            Rotation = new(4, 3), Appearance = Appearance.Lumber, Assemble = AssembleStyle.Grow, Step = 1,
        };

        var size = PartDto.Preview(part).Size;

        Assert.NotEqual(0, PartDto.From(part).Size.X % 0.5m);
        Assert.All([size.X, size.Y, size.Z], value => Assert.Equal(0, value % 0.5m));
    }

    [Fact]
    public async Task ST01_AC3_AnUnknownKeyOfTheWrongShapeIsTreatedAsNoKey()
    {
        using var app = PaidShelf();
        var client = app.CreateClient();
        var without = await client.GetStringAsync(Shelf);
        client.DefaultRequestHeaders.Add("X-Device-Key", "not-a-key");

        Assert.Equal(without, await client.GetStringAsync(Shelf));
        Assert.False((await client.GetJson(Shelf)).GetProperty("owned").GetBoolean());
        Assert.True((await client.PostJson(Shelf + "/configure", "{}")).GetProperty("locked").GetBoolean());
    }

    [Fact]
    public async Task ST01_AC8_AKeyInTheHeaderIsNotLoggedAtAnyLevel()
    {
        var logs = new Logs();
        using var app = PaidShelf();
        using var logged = app.WithWebHostBuilder(builder =>
            builder.ConfigureLogging(logging => logging.AddProvider(logs).AddFilter<Logs>(null, LogLevel.Trace)));
        var client = logged.CreateClient();
        // One short of a real key, so it goes through the whole request without needing a database.
        var key = new string('k', 42);
        client.DefaultRequestHeaders.Add("X-Device-Key", key);

        await client.GetAsync(Shelf);
        await client.PostRaw(Shelf + "/configure", "{}");
        await client.GetAsync("/api/v1/me");

        Assert.NotEmpty(logs.Lines);
        Assert.DoesNotContain(logs.Lines, line => line.Contains(key, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ST01_AC5_TheToteWallAnswersTheSameWithOrWithoutAKey()
    {
        using var app = new ApiFactory { Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData() };
        var without = app.CreateClient();
        var with = app.CreateClient();
        // Looks like a real key: only a paid plan would take it to the database, which this app doesn't have.
        with.DefaultRequestHeaders.Add("X-Device-Key", new string('a', 43));

        foreach (var url in new[] { "/api/v1/plans", "/api/v1/plans/tote-wall" })
        {
            var body = await without.GetStringAsync(url);
            Assert.Equal(body, await with.GetStringAsync(url));
            Assert.DoesNotContain("\"owned\"", body);
        }

        var configured = await (await without.PostRaw("/api/v1/plans/tote-wall/configure", "{}")).Content.ReadAsStringAsync();
        Assert.Equal(configured, await (await with.PostRaw("/api/v1/plans/tote-wall/configure", "{}")).Content.ReadAsStringAsync());
        Assert.DoesNotContain("\"locked\"", configured);
        Assert.Contains("\"boardLayout\"", configured);
    }

    [Fact]
    public async Task ST01_AC6_TheLiveListHoldsLivePaidPlansAndComingOnesStay404()
    {
        using var paid = PaidShelf();

        var listed = Assert.Single((await paid.CreateClient().GetJson("/api/v1/plans")).EnumerateArray());
        Assert.Equal("test-shelf", listed.Str("id"));
        Assert.True(listed.GetProperty("released").GetBoolean());

        using var coming = new ApiFactory { Plans = [new TestShelfPlan(paid: true, coming: true)] };
        Assert.Equal(HttpStatusCode.NotFound, (await coming.CreateClient().GetAsync(Shelf)).StatusCode);
    }

    [Fact]
    public async Task CR13_AC6_AnOlderVersionOfAPaidPlanIsLockedAsTheNewestIs()
    {
        using var app = new ApiFactory { Plans = [new TestShelfPlan(paid: true), new TestShelfPlan(version: 2, paid: true)] };
        var client = app.CreateClient();

        var newest = await client.GetJson(Shelf);
        var older = await client.GetJson(Shelf + "?version=1");

        Assert.Equal(2, newest.GetProperty("version").GetInt32());
        Assert.Equal(1, older.GetProperty("version").GetInt32());
        Assert.False(older.GetProperty("owned").GetBoolean());
        var configured = await client.PostJson(Shelf + "/configure", """{"version":1,"inputs":{"width":29.5}}""");
        Assert.True(configured.GetProperty("locked").GetBoolean());
        // Req 7: a version that isn't served is a 404.
        await Http.AssertProblem(await client.GetAsync(Shelf + "?version=3"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ST01_Req6_MeWithoutAKeyIsEmptyAndLimitedToSixtyAMinute()
    {
        using var app = new ApiFactory();
        var client = app.CreateClient();

        for (var i = 0; i < 60; i++)
            Assert.Empty((await client.GetJson("/api/v1/me")).Items("plans"));

        await Http.AssertProblem(await client.GetAsync("/api/v1/me"), HttpStatusCode.TooManyRequests);
    }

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

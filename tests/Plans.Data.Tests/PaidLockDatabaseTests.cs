using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;
using Plans.Core.Engine;
using Plans.Core.Reference;
using Plans.Core.Tests.Engine;
using Plans.Data.Accounts;
using Plans.Data.Tests.Infrastructure;

namespace Plans.Data.Tests;

/// <summary>EP-Paid-Plans/ST-01: people, purchases, devices and what a device that bought a plan gets.</summary>
[Collection(PostgresCollection.Name)]
public class PaidLockDatabaseTests(PostgresFixture postgres)
{
    private const string Shelf = "/api/v1/plans/test-shelf";

    [Theory]
    [InlineData("alex")]
    [InlineData("alex@example")]
    [InlineData("@example.com")]
    [InlineData("alex@")]
    [InlineData("a@b@example.com")]
    [InlineData("")]
    public void ST01_Req2_WhatIsNotAnEmailIsRejected(string email)
    {
        Assert.Null(People.NormalizeEmail(email));
        Assert.Null(People.NormalizeEmail(new string('a', 250) + "@b.co"));
        Assert.Equal("a.b+c@example.com", People.NormalizeEmail(" A.B+c@Example.com "));
    }

    [Theory]
    [InlineData("a1<name@example.com>")]
    [InlineData("<name@example.com>")]
    [InlineData("\"A\" <name@example.com>")]
    [InlineData("\"name\"@example.com")]
    [InlineData("\"n\\ame\"@example.com")]
    [InlineData("name@example.com.")]
    [InlineData("name@\uFF45xample.com")]
    [InlineData("name@exam\u00ADple.com")]
    public void DF011_AC1_AnAddressWrittenWithANameIsRefused(string email) => Assert.Null(People.NormalizeEmail(email));

    [Theory]
    [InlineData("Name@Example.com", "name@example.com")]
    [InlineData("First.Last+Tag@example.co.uk", "first.last+tag@example.co.uk")]
    [InlineData("o'brien@example.com", "o'brien@example.com")]
    [InlineData("name@M\u00FCnchen.example", "name@m\u00FCnchen.example")]
    public void DF011_AC2_APlainAddressIsAcceptedAndLowercased(string email, string expected) =>
        Assert.Equal(expected, People.NormalizeEmail(email));

    [DockerFact]
    public async Task ST01_AC2_ADeviceOfTheBuyerGetsEverything()
    {
        await using var app = await Start(new TestShelfPlan(paid: true) { StepText = true });
        var person = await app.Person("alex@example.com");
        await app.Buy(person.Id, "test-shelf", "C1X-AAAAAA");
        var client = await app.ClientFor(person.Id);

        var configured = await Configure(client);
        var detail = await client.GetFromJsonAsync<JsonElement>(Shelf);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/v1/me");

        Assert.False(configured.GetProperty("locked").GetBoolean());
        Assert.NotEmpty(configured.GetProperty("boardLayout").EnumerateArray());
        Assert.True(configured.GetProperty("steps")[0].TryGetProperty("caption", out _));
        Assert.Equal(0.75m, configured.GetProperty("parts")[0].GetProperty("thickness").GetDecimal());
        Assert.True(detail.GetProperty("owned").GetBoolean());
        var bought = Assert.Single(me.GetProperty("plans").EnumerateArray());
        Assert.Equal("test-shelf", bought.GetProperty("planId").GetString());
        Assert.Equal("C1X-AAAAAA", bought.GetProperty("orderNumber").GetString());
        Assert.DoesNotContain("@", me.GetRawText());
    }

    [DockerFact]
    public async Task ST01_AC3_EveryoneElseGetsTheAnswerANoKeyRequestGets()
    {
        await using var app = await Start(new TestShelfPlan(paid: true) { StepText = true });
        var other = await app.Person("other@example.com");
        await app.Buy(other.Id, "another-plan", "C1X-BBBBBB");
        var refunded = await app.Person("refunded@example.com");
        await app.Buy(refunded.Id, "test-shelf", "C1X-CCCCCC", refundedAt: DateTimeOffset.UtcNow);

        var anonymous = app.CreateClient();
        var expected = (await Configure(anonymous)).GetRawText();
        var expectedDetail = await anonymous.GetStringAsync(Shelf);

        var unknown = app.CreateClient();
        unknown.DefaultRequestHeaders.Add(Devices.Header, new string('z', 43));
        foreach (var client in new[] { await app.ClientFor(null), await app.ClientFor(other.Id), await app.ClientFor(refunded.Id), unknown })
        {
            Assert.Equal(expected, (await Configure(client)).GetRawText());
            Assert.Equal(expectedDetail, await client.GetStringAsync(Shelf));
        }

        Assert.Empty((await (await app.ClientFor(refunded.Id)).GetFromJsonAsync<JsonElement>("/api/v1/me")).GetProperty("plans").EnumerateArray());
    }

    [DockerFact]
    public async Task ST01_AC4_APurchaseOpensEveryVersion()
    {
        await using var app = await Start(new TestShelfPlan(1, paid: true), new TestShelfPlan(2, paid: true));
        var person = await app.Person("alex@example.com");
        await app.Buy(person.Id, "test-shelf", "C1X-DDDDDD");   // a purchase names the plan, never a version
        var client = await app.ClientFor(person.Id);

        foreach (var version in new[] { 1, 2 })
        {
            var configured = await Configure(client, $$"""{"version":{{version}}}""");
            Assert.False(configured.GetProperty("locked").GetBoolean());
            Assert.Equal(version, configured.GetProperty("plan").GetProperty("version").GetInt32());
        }
    }

    [DockerFact]
    public async Task ST01_AC7_CaseAndSpacesMakeNoSecondPerson()
    {
        await using var app = await Start(new TestShelfPlan(paid: true));

        var first = await app.Person(" Alex@Example.com");
        var second = await app.Person("alex@example.com");

        Assert.Equal(first.Id, second.Id);
        await using var db = app.Db();
        Assert.Equal("alex@example.com", Assert.Single(await db.People.ToListAsync()).Email);
    }

    [DockerFact]
    public async Task ST01_AC8_NoKeyOrTokenIsStoredAndNoKeyOrEmailIsLogged()
    {
        var logs = new Logs();
        await using var app = await Start(logs, new TestShelfPlan(paid: true));
        // At once, so some of them lose the race to insert and go through the error path.
        var people = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => app.Person("alex@example.com")));
        Assert.Single(people.Select(p => p.Id).Distinct());
        await app.Buy(people[0].Id, "test-shelf", "C1X-EEEEEE");
        var key = await app.Services.GetRequiredService<Devices>().IssueAsync(people[0].Id);
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Add(Devices.Header, key);
        await Configure(client);
        await client.GetAsync("/api/v1/me");

        await using var connection = new NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync();
        foreach (var table in new[] { "people", "devices", "purchases", "links" })
        {
            await using var rows = new NpgsqlCommand($"SELECT coalesce(string_agg(t::text, ' '), '') FROM {table} t", connection);
            Assert.DoesNotContain(key, (string)(await rows.ExecuteScalarAsync())!);
        }

        await using var columns = new NpgsqlCommand(
            "SELECT string_agg(column_name, ',' ORDER BY column_name) FROM information_schema.columns "
            + "WHERE table_name IN ('devices', 'links') AND (column_name LIKE '%key%' OR column_name LIKE '%token%')", connection);
        Assert.Equal("key_hash,token_hash", (string)(await columns.ExecuteScalarAsync())!);
        await using var hash = new NpgsqlCommand("SELECT key_hash FROM devices", connection);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(key)), (byte[])(await hash.ExecuteScalarAsync())!);

        Assert.NotEmpty(logs.Lines);
        Assert.All(logs.Lines, line =>
        {
            Assert.DoesNotContain(key, line);
            Assert.DoesNotContain("alex@example.com", line, StringComparison.OrdinalIgnoreCase);
        });
    }

    [DockerFact]
    public async Task ST01_AC9_ADeletedPersonLeavesOnlyTheOrder()
    {
        await using var app = await Start(new TestShelfPlan(paid: true));
        var person = await app.Person("alex@example.com");
        var purchase = await app.Buy(person.Id, "test-shelf", "C1X-FFFFFF");
        var client = await app.ClientFor(person.Id);
        await using (var db = app.Db())
        {
            db.Links.Add(new Link { TokenHash = [1, 2, 3], PersonId = person.Id, PurchaseId = purchase.Id });
            await db.SaveChangesAsync();
        }

        await app.Services.GetRequiredService<People>().DeleteAsync(person.Id);

        await using var after = app.Db();
        Assert.Empty(await after.People.ToListAsync());
        Assert.Empty(await after.Devices.ToListAsync());
        Assert.Empty(await after.Links.ToListAsync());
        var order = Assert.Single(await after.Purchases.ToListAsync());
        Assert.Equal("C1X-FFFFFF", order.OrderNumber);
        Assert.Null(order.Email);
        Assert.Null(order.PersonId);
        Assert.True((await Configure(client)).GetProperty("locked").GetBoolean());
    }

    [DockerFact]
    public async Task ST01_Req3_LastSeenMovesAtMostOnceAnHour()
    {
        await using var app = await Start(new TestShelfPlan(paid: true));
        var devices = app.Services.GetRequiredService<Devices>();
        var key = await devices.IssueAsync();
        var old = DateTimeOffset.UtcNow.AddHours(-2);
        await using (var db = app.Db())
        {
            (await db.Devices.SingleAsync()).LastSeenAt = old;
            await db.SaveChangesAsync();
        }

        var seen = (await devices.ResolveAsync(key))!.LastSeenAt;
        var again = (await devices.ResolveAsync(key))!.LastSeenAt;

        Assert.True(seen > old.AddHours(1));
        Assert.Equal(seen, again, TimeSpan.FromMilliseconds(1));
    }

    private static async Task<JsonElement> Configure(HttpClient client, string body = "{}")
    {
        var response = await client.PostAsync(Shelf + "/configure", new StringContent(body, Encoding.UTF8, "application/json"));
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private Task<App> Start(params IPlanGenerator[] plans) => Start(new Logs(), plans);

    private async Task<App> Start(Logs logs, params IPlanGenerator[] plans) =>
        new(await postgres.CreateEmptyDatabaseAsync(), plans, logs);

    /// <summary>The real app and database, with test plans in place of the registered ones.</summary>
    private sealed class App(string connectionString, IPlanGenerator[] plans, Logs logs) : WebApplicationFactory<Program>
    {
        public string ConnectionString => connectionString;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Plans", connectionString);
            builder.UseSetting("Plans:Released", "test-shelf");
            builder.ConfigureLogging(logging => logging.AddProvider(logs).AddFilter<Logs>(null, LogLevel.Trace));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IReferenceDataProvider>();
                services.AddSingleton<IReferenceDataProvider>(InMemoryReferenceDataProvider.Default());
                services.RemoveAll<IPlanGenerator>();
                foreach (var plan in plans)
                    services.AddSingleton(plan);
            });
        }

        public PlansDbContext Db() => Services.GetRequiredService<IDbContextFactory<PlansDbContext>>().CreateDbContext();

        public async Task<Person> Person(string email) =>
            (await Services.GetRequiredService<People>().FindOrCreateAsync(email))!;

        public async Task<Purchase> Buy(long personId, string planId, string orderNumber, DateTimeOffset? refundedAt = null)
        {
            var purchase = new Purchase
            {
                OrderNumber = orderNumber, PersonId = personId, PlanId = planId, Email = "Typed@Example.com",
                AmountCents = 1000, Currency = "usd", StripeSessionId = "cs_" + orderNumber, RefundedAt = refundedAt,
            };
            await using var db = Db();
            db.Purchases.Add(purchase);
            await db.SaveChangesAsync();
            return purchase;
        }

        public async Task<HttpClient> ClientFor(long? personId)
        {
            var client = CreateClient();
            client.DefaultRequestHeaders.Add(Devices.Header, await Services.GetRequiredService<Devices>().IssueAsync(personId));
            return client;
        }
    }

    /// <summary>Keeps every log line, exceptions included.</summary>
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

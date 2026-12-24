using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests;
using Plans.Core.Tests.ToteWall;
using Plans.Core.Units;
using Plans.Data.Accounts;
using Plans.Data.Tests.Infrastructure;
using UglyToad.PdfPig;

namespace Plans.Data.Tests;

/// <summary>EP-Builds-and-Guide/ST-12: the PDF by email, with the real plans and the seeded database.</summary>
[Collection(PostgresCollection.Name)]
public sealed class PdfEmailTests(PostgresFixture postgres)
{
    private const string Builder = "builder@example.test";
    private const string Buyer = "buyer@example.test";
    private const string Wall = "drill-battery-wall";
    private const string Order = "C1X-ST1201";

    [DockerFact]
    public async Task ST12_AC1_ANewEmailGetsOneEmailWithThePdfAndALinkThatConfirms()
    {
        using var smtp = new TestSmtpServer(Builder);
        using var app = await CreateAppAsync(smtp);
        using var client = app.CreateClient();

        var sent = await Http.Read(await SendAsync(client, "tote-wall", Builder, Golden()), HttpStatusCode.Accepted);
        var message = await smtp.ReceiveAsync();

        Assert.Matches("^[0-9A-HJKMNP-TV-Z]{8}$", sent.Str("buildId"));
        Assert.Contains("Subject: Your ", message);
        Assert.Contains("name=cutonce-tote-wall.pdf", message);
        var text = TestSmtpServer.ReadPart(message, "plain");
        Assert.Contains("Your PDF is attached", text);
        Assert.Contains(" wide · ", text);
        Assert.Contains("Pick up my build: https://cutonce.example/unlock/", text);
        Assert.DoesNotContain("Open this PDF's size", text);
        var pdf = PdfText(message);
        Assert.All(ToteWallTestKit.Case("TW-GC-01").GetProperty("expected").Items("cutList"), row => Assert.Contains(
            Squash($"{Inches(row, "length")} × {Inches(row, "width")} × {Inches(row, "thickness")}"), pdf));

        SetDevice(client, sent.Str("deviceKey"));
        using var download = await client.PostAsJsonAsync("/api/v1/plans/tote-wall/pdf", new { inputs = Golden() });
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        using var other = app.CreateClient();
        var token = Regex.Match(text, "/unlock/([A-Za-z0-9_-]{43})").Groups[1].Value;
        var confirmed = await Http.Read(
            await other.PostAsJsonAsync("/api/v1/unlock/confirm", new { token, email = Builder }), HttpStatusCode.OK);
        Assert.False(string.IsNullOrEmpty(confirmed.Str("deviceKey")));
        await Task.Delay(200);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task ST12_AC2_AC6_TheSameBuildIsKeptAndTheFourthEmailInAnHourIsRefused()
    {
        using var smtp = new TestSmtpServer(Builder);
        using var app = await CreateAppAsync(smtp);
        using var client = app.CreateClient();
        var first = await Http.Read(await SendAsync(client, "tote-wall", Builder, Golden()), HttpStatusCode.Accepted);
        await smtp.ReceiveAsync();
        SetDevice(client, first.Str("deviceKey"));

        var again = await Http.Read(await SendAsync(client, "tote-wall", Builder, Golden()), HttpStatusCode.Accepted);
        await smtp.ReceiveAsync();

        Assert.Equal(first.Str("buildId"), again.Str("buildId"));
        Assert.False(again.TryGetProperty("deviceKey", out _));

        var resized = await Http.Read(
            await SendAsync(client, "tote-wall", Builder, new { bays = "3" }), HttpStatusCode.Accepted);
        var message = await smtp.ReceiveAsync();
        var text = TestSmtpServer.ReadPart(message, "plain");

        Assert.Equal(first.Str("buildId"), resized.Str("buildId"));
        Assert.Contains("Your saved build: ", text);
        Assert.Contains("Open this PDF's size: https://www.cutonce.build/tote-wall?bays=3", text);
        Assert.Contains("tote-wall?bays=3", PdfText(message));
        await using var db = Database(app);
        Assert.Equal("", (await db.Builds.SingleAsync()).Query);

        using var fourth = await SendAsync(client, "tote-wall", Builder, Golden());
        Assert.Contains("Try again in an hour.", await fourth.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.TooManyRequests, fourth.StatusCode);
        await Task.Delay(200);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task ST12_AC3_AKnownAndAnUnknownEmailGetTheSameReply()
    {
        using var app = await CreateAppAsync();
        using var first = app.CreateClient();
        await Http.Read(await SendAsync(first, "tote-wall", Builder, Golden()), HttpStatusCode.Accepted);

        using var known = app.CreateClient();
        using var unknown = app.CreateClient();
        var a = await Http.Read(await SendAsync(known, "tote-wall", Builder, Golden()), HttpStatusCode.Accepted);
        var b = await Http.Read(await SendAsync(unknown, "tote-wall", "new@example.test", Golden()), HttpStatusCode.Accepted);

        // The ids and keys are random; what is in the reply is the same.
        Assert.Equal(["buildId", "deviceKey"], a.EnumerateObject().Select(p => p.Name));
        Assert.Equal(["buildId", "deviceKey"], b.EnumerateObject().Select(p => p.Name));
    }

    [DockerFact]
    public async Task ST12_AC4_AnOwnersPdfGoesToTheBuyerOnlyWithTheOrderNumber()
    {
        using var smtp = new TestSmtpServer(Buyer);
        using var app = await CreateAppAsync(smtp);
        var person = await BuyAsync(app);
        using var client = app.CreateClient();
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync(person.Id));

        var sent = await Http.Read(await SendAsync(client, Wall, "someone@example.test", new { }), HttpStatusCode.Accepted);
        var message = await smtp.ReceiveAsync();
        var text = TestSmtpServer.ReadPart(message, "plain");

        Assert.Empty(sent.EnumerateObject());
        Assert.Contains($"Order {Order}", text);
        Assert.Contains("Open my plan: https://cutonce.example/unlock/", text);
        Assert.Contains($"name=cutonce-{Wall}.pdf", message);
        Assert.Contains($"Order{Order}", PdfText(message));
        await Task.Delay(200);
        Assert.False(smtp.HasConnection);
        await using var db = Database(app);
        Assert.Equal(Buyer, (await db.People.SingleAsync()).Email);
        Assert.Empty(await db.Builds.ToListAsync());
    }

    [DockerFact]
    public async Task ST12_AC5_ADeviceThatDoesNotOwnThePlanGets404AndNothingIsSent()
    {
        using var smtp = new TestSmtpServer(Buyer);
        using var app = await CreateAppAsync(smtp);
        await BuyAsync(app);
        using var client = app.CreateClient();
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync());

        using var response = await SendAsync(client, Wall, Buyer, new { });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await Task.Delay(200);
        Assert.False(smtp.HasConnection);
    }

    [DockerFact]
    public async Task ST12_AC7_AMalformedEmailIsRefusedAndNothingIsSaved()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();

        using var response = await SendAsync(client, "tote-wall", "not-an-email", Golden());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("EMAIL_INVALID", await response.Content.ReadAsStringAsync());
        await using var db = Database(app);
        Assert.Equal((0, 0, 0), (await db.People.CountAsync(), await db.Builds.CountAsync(), await db.Devices.CountAsync()));
    }

    [DockerFact]
    public async Task ST12_AC8_ASecondDeviceGetsTheEmailButNoDownloadUntilItConfirms()
    {
        using var smtp = new TestSmtpServer(Builder);
        using var app = await CreateAppAsync(smtp);
        using var first = app.CreateClient();
        await Http.Read(await first.PostAsJsonAsync("/api/v1/builds",
            new { email = Builder, planId = "tote-wall", query = "" }), HttpStatusCode.OK);
        await smtp.ReceiveAsync();

        using var second = app.CreateClient();
        var sent = await Http.Read(await SendAsync(second, "tote-wall", Builder, Golden()), HttpStatusCode.Accepted);
        var text = TestSmtpServer.ReadPart(await smtp.ReceiveAsync(), "plain");
        SetDevice(second, sent.Str("deviceKey"));
        using var refused = await second.PostAsJsonAsync("/api/v1/plans/tote-wall/pdf", new { inputs = Golden() });

        Assert.Contains("Your PDF is attached", text);
        Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
        await Task.Delay(200);
        Assert.False(smtp.HasConnection);
        await using (var db = Database(app))
        {
            Assert.All(await db.Devices.ToListAsync(), device => Assert.Null(device.PersonId));
            Assert.Single(await db.Builds.ToListAsync());
        }

        var token = Regex.Match(text, "/unlock/([A-Za-z0-9_-]{43})").Groups[1].Value;
        await Http.Read(await second.PostAsJsonAsync("/api/v1/unlock/confirm", new { token, email = Builder }), HttpStatusCode.OK);
        using var allowed = await second.PostAsJsonAsync("/api/v1/plans/tote-wall/pdf", new { inputs = Golden() });
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [DockerFact]
    public async Task ST12_Req1_ABlockingErrorIsRefusedAndNothingIsSaved()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();

        using var response = await SendAsync(client, "tote-wall", Builder,
            ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-10")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("TOTE_LIP_INVALID", await response.Content.ReadAsStringAsync());
        await using var db = Database(app);
        Assert.Equal((0, 0, 0), (await db.People.CountAsync(), await db.Builds.CountAsync(), await db.Devices.CountAsync()));
    }

    [DockerFact]
    public async Task ST12_Req4_NoEmailKeyOrLinkTokenIsLogged()
    {
        var logs = new CheckoutTests.LogLines();
        using var smtp = new TestSmtpServer(Builder);
        using var app = await CreateAppAsync(smtp, logs);
        using var client = app.CreateClient();

        var sent = await Http.Read(await SendAsync(client, "tote-wall", Builder, Golden()), HttpStatusCode.Accepted);
        var text = TestSmtpServer.ReadPart(await smtp.ReceiveAsync(), "plain");
        var token = Regex.Match(text, "/unlock/([A-Za-z0-9_-]{43})").Groups[1].Value;

        Assert.NotEmpty(token);
        Assert.Contains(logs.Lines, line => line.Contains("PDF emailed to person"));
        Assert.All(logs.Lines, line =>
        {
            foreach (var secret in new[] { Builder, sent.Str("deviceKey"), token })
                Assert.DoesNotContain(secret, line, StringComparison.OrdinalIgnoreCase);
        });
    }

    private static IReadOnlyDictionary<string, string> Golden() => ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01"));

    private static string Inches(JsonElement row, string name) => InchFormatter.Format(row.GetProperty(name).GetDecimal());

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string planId, string email, object inputs) =>
        client.PostAsJsonAsync($"/api/v1/plans/{planId}/pdf/email", new { email, inputs });

    private async Task<WebApplicationFactory<Program>> CreateAppAsync(
        TestSmtpServer? smtp = null, CheckoutTests.LogLines? logs = null)
    {
        var connection = await postgres.CreateEmptyDatabaseAsync();
        return new PlansAppFactory(connection).WithWebHostBuilder(builder =>
        {
            if (logs is not null)
                builder.ConfigureLogging(logging => logging.AddProvider(logs).AddFilter<CheckoutTests.LogLines>(null, LogLevel.Trace));
            builder.UseSetting("SITE_URL", "https://cutonce.example");
            builder.UseSetting("Plans:Released", Wall);
            builder.UseSetting("SMTP_HOST", smtp is null ? "" : "127.0.0.1");
            if (smtp is null)
                return;
            builder.UseSetting("SMTP_PORT", smtp.Port.ToString(CultureInfo.InvariantCulture));
            builder.UseSetting("SMTP_USER", "");
            builder.UseSetting("SMTP_PASSWORD", "");
            builder.UseSetting("MAIL_FROM", "Cut Once Test <sender@example.test>");
        });
    }

    private static PlansDbContext Database(WebApplicationFactory<Program> app) =>
        app.Services.GetRequiredService<IDbContextFactory<PlansDbContext>>().CreateDbContext();

    private static async Task<Person> BuyAsync(WebApplicationFactory<Program> app)
    {
        var person = (await app.Services.GetRequiredService<People>().FindOrCreateAsync(Buyer))!;
        await using var db = Database(app);
        db.Purchases.Add(new Purchase
        {
            PersonId = person.Id, Email = Buyer, PlanId = Wall, OrderNumber = Order,
            StripeSessionId = "cs_test_st12", AmountCents = 500, Currency = "usd", CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
        return person;
    }

    private static void SetDevice(HttpClient client, string key) => client.DefaultRequestHeaders.Add(Devices.Header, key);

    private static string PdfText(string message)
    {
        var part = Regex.Match(message, @"Content-Type: application/pdf[^\n]*\n(?:[^\n]+\n)*\n([A-Za-z0-9+/=\n]+?)\n--");
        Assert.True(part.Success, "Missing PDF attachment.");
        using var document = PdfDocument.Open(Convert.FromBase64String(part.Groups[1].Value));
        return Squash(string.Concat(document.GetPages().Select(p => p.Text)));
    }

    private static string Squash(string text) => Regex.Replace(text, @"\s+", "");
}

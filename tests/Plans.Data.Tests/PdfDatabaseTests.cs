using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Engine;
using Plans.Data.Accounts;
using Plans.Data.Tests.Infrastructure;
using UglyToad.PdfPig;

namespace Plans.Data.Tests;

/// <summary>EP-Builds-and-Guide/ST-08: who gets a PDF, with the real plans and the seeded database.</summary>
[Collection(PostgresCollection.Name)]
public sealed class PdfDatabaseTests(PostgresFixture postgres)
{
    private const string Builder = "builder@example.test";
    private const string Wall = "drill-battery-wall";

    [DockerFact]
    public async Task ST08_AC1_ADeviceThatSavedTheToteWallGetsAPdfMatchingConfigure()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();
        await SaveAsync(client);

        using var response = await PdfAsync(client, "tote-wall", new { });
        var text = await TextAsync(response);
        var configured = await (await client.PostAsJsonAsync("/api/v1/plans/tote-wall/configure", new { }))
            .Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment; filename=\"cutonce-tote-wall.pdf\"",
            Assert.Single(response.Content.Headers.GetValues("Content-Disposition")));
        Assert.All(configured.Items("parts").Where(p => p.Str("role") == "cut"), part => Assert.Contains(
            Squash($"{part.Str("lengthText")} × {part.Str("widthText")} × {part.Str("thicknessText")}"), text));
        Assert.All(configured.Items("steps"), step =>
            Assert.Contains(Squash($"{step.GetProperty("number").GetInt32()}. {step.Str("title")}"), text));
        Assert.Equal(configured.Items("boardLayout").Sum(s => s.GetProperty("boardCount").GetInt32()),
            Regex.Count(text, @"board\d+of\d+"));
    }

    [DockerFact]
    public async Task ST08_AC3_ABuildWithABlockingErrorAnswers400WithConfiguresErrors()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();
        await SaveAsync(client);
        // A custom tote whose lip isn't below its height: TOTE_LIP_INVALID, as in the tote wall's golden cases.
        var inputs = new { inputs = new { tote = "custom", customHeight = "14", customLipHeight = "14" } };

        using var response = await PdfAsync(client, "tote-wall", inputs);
        var problem = await Http.Read(response, HttpStatusCode.BadRequest);
        var configured = await (await client.PostAsJsonAsync("/api/v1/plans/tote-wall/configure", inputs))
            .Content.ReadFromJsonAsync<JsonElement>();

        var errors = configured.Items("validation").Where(v => v.Str("severity") == "error").ToList();
        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.Contains(error.Str("message"),
            problem.GetProperty("errors").GetProperty(error.Str("code")).EnumerateArray().Select(m => m.GetString())));
    }

    [DockerFact]
    public async Task ST08_AC6_AnOwnedPowerWallsPdfShowsTheNewestOrderNumber()
    {
        using var app = await CreateAppAsync();
        var person = await PersonAsync(app);
        await BuyAsync(app, person, "C1X-OLD001", DateTimeOffset.UtcNow.AddDays(-2));
        await BuyAsync(app, person, "C1X-NEW002", DateTimeOffset.UtcNow.AddDays(-1));
        using var client = app.CreateClient();
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync(person.Id));

        using var response = await PdfAsync(client, Wall, new { });
        var text = await TextAsync(response);

        Assert.Contains("OrderC1X-NEW002", text);
        Assert.DoesNotContain("C1X-OLD001", text);
        Assert.Contains(Squash(PlanIdentity.WallHungNotice), text);
        Assert.Matches(@"sheet1of\d", text);
    }

    [DockerFact]
    public async Task ST08_AC8_WithoutOwnershipOrASavedBuildThereIsNoPdf()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync());

        using var paid = await PdfAsync(client, Wall, new { });
        using var free = await PdfAsync(client, "tote-wall", new { });

        Assert.Equal(HttpStatusCode.NotFound, paid.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, free.StatusCode);
        Assert.Contains("PDF_NEEDS_EMAIL", await free.Content.ReadAsStringAsync());

        // A refunded purchase no longer opens it.
        var person = await PersonAsync(app);
        await BuyAsync(app, person, "C1X-REF003", DateTimeOffset.UtcNow);
        SetDevice(client, await app.Services.GetRequiredService<Devices>().IssueAsync(person.Id));
        await using var db = Database(app);
        await db.Purchases.ExecuteUpdateAsync(p => p.SetProperty(row => row.RefundedAt, DateTimeOffset.UtcNow));
        using var refunded = await PdfAsync(client, Wall, new { });
        Assert.Equal(HttpStatusCode.NotFound, refunded.StatusCode);
    }

    [DockerFact]
    public async Task ST08_AC9_AnotherSizesPdfLeavesTheSavedBuildAsItWas()
    {
        using var app = await CreateAppAsync();
        using var client = app.CreateClient();
        var id = await SaveAsync(client);
        using var written = await client.PutAsJsonAsync($"/api/v1/builds/{id}/progress",
            new { have = new[] { "a" }, done = new[] { 1 }, last = 1, version = 1, query = "", revision = 0 });
        Assert.Equal(HttpStatusCode.NoContent, written.StatusCode);
        await using var db = Database(app);
        var before = await db.Builds.AsNoTracking().SingleAsync();

        using var response = await PdfAsync(client, "tote-wall", new { inputs = new { bays = 3 } });

        Assert.Contains("tote-wall?bays=3", await TextAsync(response));
        var after = await db.Builds.AsNoTracking().SingleAsync();
        Assert.Equal((before.Query, before.Progress, before.Revision, before.UpdatedAt),
            (after.Query, after.Progress, after.Revision, after.UpdatedAt));
    }

    private async Task<WebApplicationFactory<Program>> CreateAppAsync()
    {
        var connection = await postgres.CreateEmptyDatabaseAsync();
        return new PlansAppFactory(connection).WithWebHostBuilder(builder => builder.UseSetting("Plans:Released", Wall));
    }

    private static PlansDbContext Database(WebApplicationFactory<Program> app) =>
        app.Services.GetRequiredService<IDbContextFactory<PlansDbContext>>().CreateDbContext();

    private static async Task<Person> PersonAsync(WebApplicationFactory<Program> app) =>
        (await app.Services.GetRequiredService<People>().FindOrCreateAsync(Builder))!;

    private static async Task BuyAsync(WebApplicationFactory<Program> app, Person person, string order, DateTimeOffset at)
    {
        await using var db = Database(app);
        db.Purchases.Add(new Purchase
        {
            PersonId = person.Id, Email = Builder, PlanId = Wall, OrderNumber = order,
            StripeSessionId = $"cs_test_{order}", AmountCents = 500, Currency = "usd", CreatedAt = at,
        });
        await db.SaveChangesAsync();
    }

    /// <summary>Saves the default tote wall and keeps the device key it answers with; returns the build's id.</summary>
    private static async Task<string> SaveAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/builds",
            new { email = Builder, planId = "tote-wall", query = "" });
        var saved = await Http.Read(response, HttpStatusCode.OK);
        SetDevice(client, saved.Str("deviceKey"));
        return saved.Str("buildId");
    }

    private static void SetDevice(HttpClient client, string key)
    {
        client.DefaultRequestHeaders.Remove(Devices.Header);
        client.DefaultRequestHeaders.Add(Devices.Header, key);
    }

    private static Task<HttpResponseMessage> PdfAsync(HttpClient client, string planId, object body) =>
        client.PostAsJsonAsync($"/api/v1/plans/{planId}/pdf", body);

    private static async Task<string> TextAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = PdfDocument.Open(await response.Content.ReadAsByteArrayAsync());
        return Squash(string.Concat(document.GetPages().Select(p => p.Text)));
    }

    private static string Squash(string text) => Regex.Replace(text, @"\s+", "");
}

using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Data.Reference;

namespace Plans.Api.Tests;

public class ToolCatalogApiTests
{
    private const string Saw = "miter-saw";
    private const string Vac = "shop-vac";
    private const string Horse = "sawhorse";

    internal static string ToolFilePath(string id) =>
        Path.Combine(AppContext.BaseDirectory, "Reference", "Tools", id + ".json");

    [Fact]
    public void CR38_AC1_StartupLoadsBothToolsInTheReferenceDataProvider()
    {
        using var app = new ApiFactory().WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<IReferenceDataProvider, EfReferenceDataProvider>())));
        var provider = app.Services.GetRequiredService<IReferenceDataProvider>();
        var saw = Assert.IsType<ToolSpec>(provider.ToolById(Saw));
        var vac = Assert.IsType<ToolSpec>(provider.ToolById(Vac));

        Assert.Equal(new ToolFootprint(30.6m, 23.528m, 28.083m), saw.Footprint);
        Assert.Equal(new Vec3(15.3m, 4.2m, 14.65m), saw.Points["table"]);
        Assert.Equal(new ToolFootprint(23.24m, 28.816m, 27.921m), vac.Footprint);
        Assert.Null(provider.ToolById("nope"));
    }

    [Fact]
    public void CR38_AC2_StartupRefusesAPieceOutsideTheFootprint() =>
        CheckStartupFailure(tool => tool["pieces"]![0]!["min"]![0] = -0.1m, "outside the footprint");

    [Fact]
    public void CR38_AC2_StartupRefusesANonHexColor() =>
        CheckStartupFailure(tool => tool["pieces"]![0]!["color"] = "orange", "#RRGGBB");

    [Fact]
    public void CR38_AC2_StartupRefusesADuplicateToolId() =>
        CheckStartupFailure(_ => { }, "Duplicate tool id", duplicate: true);

    [Fact]
    public void CR38_StartupRefusesAMissingField() =>
        CheckStartupFailure(tool => tool["footprint"]!.AsObject().Remove("depth"), "depth");

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void CR38_StartupRefusesAnInvalidRadius(int radius) =>
        CheckStartupFailure(tool =>
        {
            var tray = tool["pieces"]!.AsArray().Last()!;
            tray["shape"] = "rounded";
            tray["radius"] = radius;
        }, "Radius");

    [Fact]
    public void CR38_StartupRefusesAProfileWithTooFewPoints() =>
        CheckStartupFailure(tool => Profile(tool)["points"] = JsonNode.Parse("[[6,26],[9,26]]"), "at least three points");

    [Fact]
    public void CR38_StartupRefusesAProfilePointOutsideItsBox() =>
        CheckStartupFailure(tool => Profile(tool)["points"]![0]![0] = 0, "outside the piece's box");

    private static JsonNode Profile(JsonObject tool) =>
        tool["pieces"]!.AsArray().First(piece => (string?)piece!["shape"] == "profile")!["profile"]!;

    private static void CheckStartupFailure(Action<JsonObject> change, string rule, bool duplicate = false)
    {
        var directory = Directory.CreateTempSubdirectory("c1x-tools-");
        try
        {
            var original = File.ReadAllText(ToolFilePath(Horse));
            var tool = JsonNode.Parse(original)!.AsObject();
            change(tool);
            if (duplicate)
                File.WriteAllText(Path.Combine(directory.FullName, "a-original.json"), original);
            const string file = "z-invalid.json";
            File.WriteAllText(Path.Combine(directory.FullName, file), tool.ToJsonString());
            using var app = new ApiFactory().WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.Replace(ServiceDescriptor.Singleton(_ => new ToolCatalog(directory.FullName)))));

            var error = Assert.Throws<InvalidDataException>(() => app.CreateClient());
            Assert.Contains(file, error.Message);
            Assert.Contains(rule, error.Message);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(Horse, 8)]
    [InlineData("arrow-down", 1)]
    public async Task CR38_AC6_ThePublicModelMatchesTheFileAndSupportsConditionalGets(string id, int pieces)
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();
        var url = $"/api/v1/tools/{id}";
        using var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("public, max-age=86400", response.Headers.CacheControl!.ToString());
        Assert.Equal($"\"{id}-1\"", response.Headers.ETag!.Tag);

        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal(await File.ReadAllBytesAsync(ToolFilePath(id)), bytes);
        using var body = JsonDocument.Parse(bytes);
        Assert.Equal(pieces, body.RootElement.GetProperty("pieces").GetArrayLength());
        await ToolFixtures.CheckOrRecord(id + ".json", bytes);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.IfNoneMatch.Add(new EntityTagHeaderValue(response.Headers.ETag.Tag, isWeak: true));
        using var unchanged = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotModified, unchanged.StatusCode);
        Assert.Empty(await unchanged.Content.ReadAsByteArrayAsync());

        using var missing = await client.GetAsync("/api/v1/tools/nope");
        await Http.AssertProblem(missing, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task CR38_ToolReadsHaveTheirOwnRateLimit()
    {
        using var app = new ApiFactory { Settings = new Dictionary<string, string> { ["RateLimiting:Configure:PermitLimit"] = "1" } };
        using var client = app.CreateClient();
        using var configure = await client.PostRaw("/api/v1/plans/test-shelf/configure", "{}");
        Assert.Equal(HttpStatusCode.OK, configure.StatusCode);
        using var saw = await client.GetAsync($"/api/v1/tools/{Saw}");
        Assert.Equal(HttpStatusCode.OK, saw.StatusCode);
        using var vac = await client.GetAsync($"/api/v1/tools/{Vac}");
        Assert.Equal(HttpStatusCode.TooManyRequests, vac.StatusCode);
    }
}

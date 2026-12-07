using System.Net;
using System.Text.Json;

namespace Plans.Uat.Tests;

/// <summary>
/// One HTTP client for every UAT check, sending the Cloudflare Access service-token headers
/// (RP-D17). Shared through <see cref="UatCollection"/>: a plan epic's UAT checks join the
/// collection and use <see cref="GetJson"/> (plus <c>GoldenCases.Load(...)</c> for expected values).
/// </summary>
public sealed class UatFixture : IDisposable
{
    public UatSettings Settings { get; }
    public HttpClient Client { get; }

    public UatFixture()
    {
        Settings = UatSettings.FromEnvironment();
        // No automatic redirects: Cloudflare Access answers a refused token with a redirect to its
        // sign-in page, which must show up as that, not as a 200 from the sign-in page.
        Client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = Settings.BaseUrl,
            Timeout = TimeSpan.FromSeconds(30),
        };
        Client.DefaultRequestHeaders.Add("CF-Access-Client-Id", Settings.AccessClientId);
        Client.DefaultRequestHeaders.Add("CF-Access-Client-Secret", Settings.AccessClientSecret);
    }

    /// <summary>GETs <paramref name="path"/> and returns its JSON body, failing with a clear message for anything but 200.</summary>
    public async Task<JsonElement> GetJson(string path)
    {
        HttpResponseMessage response;
        try
        {
            response = await Client.GetAsync(path);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Assert.Fail($"GET {path}: no answer from {Settings.BaseUrl} ({e.GetType().Name}). Is UAT up, and is {UatSettings.UrlVariable} right?");
            throw; // unreachable
        }

        using var _ = response;
        var body = await response.Content.ReadAsStringAsync();
        var status = (int)response.StatusCode;

        if (status is >= 300 and < 400 || response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            Assert.Fail($"GET {path}: {status} (location: {response.Headers.Location?.Host ?? "none"}). " +
                        "Cloudflare Access refused the request: check C1X_UAT_CF_ACCESS_CLIENT_ID and C1X_UAT_CF_ACCESS_CLIENT_SECRET, " +
                        $"that the token hasn't expired, and that {UatSettings.UrlVariable} is the https:// address.");
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path}: expected 200, got {status}.");

        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            Assert.Fail($"GET {path}: 200 but the body isn't JSON (is {Settings.BaseUrl} the C1X UAT site?).");
            throw; // unreachable
        }
    }

    /// <summary>A string property of a JSON object, failing with a clear message if it's missing.</summary>
    public static string Text(JsonElement json, string property, string what) =>
        json.ValueKind == JsonValueKind.Object && json.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : throw new Xunit.Sdk.XunitException($"{what} has no \"{property}\" text (is {UatSettings.UrlVariable} the C1X UAT site, on a build with EP-Release-Pipeline?).");

    public void Dispose() => Client.Dispose();
}

/// <summary>All UAT checks share one <see cref="UatFixture"/> (and so one settings check).</summary>
[CollectionDefinition(Name)]
public sealed class UatCollection : ICollectionFixture<UatFixture>
{
    public const string Name = "UAT";
}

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
        using var response = await Client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        if (response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Found or HttpStatusCode.SeeOther or HttpStatusCode.TemporaryRedirect
            || response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            Assert.Fail($"GET {path}: {(int)response.StatusCode} from Cloudflare Access (location: {response.Headers.Location?.Host ?? "none"}). " +
                        "The service token was refused: check C1X_UAT_CF_ACCESS_CLIENT_ID and C1X_UAT_CF_ACCESS_CLIENT_SECRET, and that it hasn't expired.");
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path}: expected 200, got {(int)response.StatusCode}.");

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

    public void Dispose() => Client.Dispose();
}

/// <summary>All UAT checks share one <see cref="UatFixture"/> (and so one settings check).</summary>
[CollectionDefinition(Name)]
public sealed class UatCollection : ICollectionFixture<UatFixture>
{
    public const string Name = "UAT";
}

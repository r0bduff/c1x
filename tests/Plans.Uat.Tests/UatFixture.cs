using System.Net;
using System.Text;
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
        using var response = await Send($"GET {path}", () => Client.GetAsync(path));
        return await Json($"GET {path}", response);
    }

    /// <summary>POSTs <paramref name="body"/> (JSON text) and returns the JSON answer, failing as <see cref="GetJson"/> does.</summary>
    public async Task<JsonElement> PostJson(string path, string body)
    {
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        using var response = await Send($"POST {path}", () => Client.PostAsync(path, content));
        return await Json($"POST {path}", response);
    }

    /// <summary>GETs a page and returns its HTML, failing for anything but 200 with an HTML body.</summary>
    public async Task<string> GetPage(string path)
    {
        using var response = await Send($"GET {path}", () => Client.GetAsync(path));
        var type = response.Content.Headers.ContentType?.MediaType;
        Assert.True(type == "text/html", $"GET {path}: 200 but the body is {type ?? "untyped"}, not HTML.");
        return await response.Content.ReadAsStringAsync();
    }

    /// <summary>Sends a request and returns its 200 response, failing with a clear message for anything else.</summary>
    private async Task<HttpResponseMessage> Send(string what, Func<Task<HttpResponseMessage>> send)
    {
        HttpResponseMessage response;
        try
        {
            response = await send();
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            Assert.Fail($"{what}: no answer from {Settings.BaseUrl} ({e.GetType().Name}). Is UAT up, and is {UatSettings.UrlVariable} right?");
            throw; // unreachable
        }

        var status = (int)response.StatusCode;
        try
        {
            if (status is >= 300 and < 400 || response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                Assert.Fail($"{what}: {status} (location: {response.Headers.Location?.Host ?? "none"}). " +
                            "Cloudflare Access refused the request: check C1X_UAT_CF_ACCESS_CLIENT_ID and C1X_UAT_CF_ACCESS_CLIENT_SECRET, " +
                            $"that the token hasn't expired, and that {UatSettings.UrlVariable} is the https:// address.");
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{what}: expected 200, got {status}.");
            return response;
        }
        catch
        {
            response.Dispose(); // the caller's using never sees a response that failed here
            throw;
        }
    }

    private async Task<JsonElement> Json(string what, HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            Assert.Fail($"{what}: 200 but the body isn't JSON (is {Settings.BaseUrl} the C1X UAT site?).");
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

/// <summary>
/// All UAT checks share one <see cref="UatFixture"/> (and so one settings check). The collection
/// runs on its own, after the offline tests: xUnit 2 only honours a test's <c>Timeout</c>
/// (ST-04 Req 4, 10 s) when it isn't running in parallel with other collections.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class UatCollection : ICollectionFixture<UatFixture>
{
    public const string Name = "UAT";
}

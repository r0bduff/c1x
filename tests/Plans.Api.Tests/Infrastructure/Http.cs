using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Plans.Api.Tests.Infrastructure;

/// <summary>Small helpers that read responses as raw JSON, so tests check the wire format itself.</summary>
internal static class Http
{
    public static async Task<JsonElement> GetJson(this HttpClient client, string url, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var response = await client.GetAsync(url);
        return await Read(response, expected);
    }

    /// <summary>Posts <paramref name="body"/> exactly as written (raw JSON text).</summary>
    public static async Task<HttpResponseMessage> PostRaw(this HttpClient client, string url, string body) =>
        await client.PostAsync(url, new StringContent(body, Encoding.UTF8, "application/json"));

    public static async Task<JsonElement> PostJson(this HttpClient client, string url, string body,
        HttpStatusCode expected = HttpStatusCode.OK) =>
        await Read(await client.PostRaw(url, body), expected);

    public static async Task<JsonElement> Read(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Expected {(int)expected}, got {(int)response.StatusCode}: {text}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    public static string Str(this JsonElement element, string property) =>
        element.GetProperty(property).GetString()!;

    public static JsonElement[] Items(this JsonElement element, string property) =>
        [.. element.GetProperty(property).EnumerateArray()];

    /// <summary>The 404 body is ProblemDetails (RFC 9457): served as problem+json, with a status and a title.</summary>
    public static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expected, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrEmpty(problem.Str("title")));
    }
}

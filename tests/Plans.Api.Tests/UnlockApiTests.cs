using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Plans.Api.Tests.Infrastructure;

namespace Plans.Api.Tests;

public sealed class UnlockApiTests
{
    [Fact]
    public async Task ST07_AC8_OpeningLinksHasANetworkLimit()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        for (var i = 0; i < 20; i++)
        {
            using var open = await client.PostAsJsonAsync("/api/v1/unlock/confirm", new { token = "unknown" });
            Assert.Equal(HttpStatusCode.OK, open.StatusCode);
            Assert.False((await open.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("matched").GetBoolean());
        }

        using var limited = await client.PostAsJsonAsync("/api/v1/unlock/confirm", new { token = "unknown" });
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Contains("Try again in an hour", await limited.Content.ReadAsStringAsync());

        client.DefaultRequestHeaders.Add("CF-Connecting-IP", "192.0.2.1");
        using var fromAnotherAddress = await client.PostAsJsonAsync("/api/v1/unlock/confirm", new { token = "unknown" });
        Assert.Equal(HttpStatusCode.OK, fromAnotherAddress.StatusCode);
    }
}

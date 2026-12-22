using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Plans.Api.Tests.Infrastructure;

namespace Plans.Api.Tests;

public sealed class UnlockApiTests
{
    [Fact]
    public async Task ST07_AC8_CheckAndConfirmShareOneNetworkLimit()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        for (var i = 0; i < 20; i++)
        {
            using var check = await client.PostAsJsonAsync("/api/v1/unlock/check", new { token = "unknown" });
            Assert.Equal(HttpStatusCode.OK, check.StatusCode);
            Assert.False((await check.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("joined").GetBoolean());
        }

        using var confirm = await client.PostAsJsonAsync("/api/v1/unlock/confirm", new { token = "unknown", email = "buyer@example.test" });
        Assert.Equal(HttpStatusCode.TooManyRequests, confirm.StatusCode);
        Assert.Contains("Try again in an hour", await confirm.Content.ReadAsStringAsync());

        client.DefaultRequestHeaders.Add("CF-Connecting-IP", "192.0.2.1");
        using var fromAnotherAddress = await client.PostAsJsonAsync("/api/v1/unlock/check", new { token = "unknown" });
        Assert.Equal(HttpStatusCode.OK, fromAnotherAddress.StatusCode);
    }
}

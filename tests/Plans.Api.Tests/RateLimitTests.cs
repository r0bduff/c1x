using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests;

namespace Plans.Api.Tests;

/// <summary>ST-08 Req 4: configure is rate limited per client IP; nothing else is.</summary>
public class RateLimitTests
{
    private const string Configure = "/api/v1/plans/test-shelf/configure";

    private static ApiFactory App(int permitLimit) => new()
    {
        Settings = new Dictionary<string, string>
        {
            ["RateLimiting:Configure:PermitLimit"] = permitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["RateLimiting:Configure:WindowSeconds"] = "3600",   // one window for the whole test
        },
    };

    private static async Task<HttpStatusCode> PostConfigure(HttpClient client, string? clientIp = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Configure)
        {
            Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json"),
        };
        if (clientIp is not null)
            request.Headers.Add("CF-Connecting-IP", clientIp);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    [Fact]
    public async Task ST08_AC7_TheThirdConfigureCallInAWindowIs429AndGetsAreNotLimited()
    {
        using var app = App(permitLimit: 2);
        using var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client));
        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostConfigure(client));

        // Over the limit for configure, yet every GET still answers.
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/plans")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/plans/test-shelf")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/health")).StatusCode);
        }
    }

    [Fact]
    public async Task ST08_Req4_EachClientIpHasItsOwnWindow()
    {
        using var app = App(permitLimit: 2);
        using var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client, "203.0.113.1"));
        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client, "203.0.113.1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostConfigure(client, "203.0.113.1"));

        // Another visitor (Cloudflare's CF-Connecting-IP) is unaffected.
        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client, "198.51.100.7"));
        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client, "2001:db8::1"));
    }

    [Fact]
    public async Task ST08_Req4_AnIpv6NetworkIsOneClient()
    {
        using var app = App(permitLimit: 1);
        using var client = app.CreateClient();

        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client, "2001:db8:0:1::1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostConfigure(client, "2001:db8:0:1:ffff::2"));   // same /64
        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client, "2001:db8:0:2::1"));

        // An IPv4 address written as IPv6 is still that one address.
        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client, "::ffff:203.0.113.1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostConfigure(client, "203.0.113.1"));
        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client, "::ffff:203.0.113.2"));
    }

    [Fact]
    public async Task ST08_ThePdfHasItsOwnLimitOf10AMinute()
    {
        using var app = App(permitLimit: 1);
        using var client = app.CreateClient();
        await PostConfigure(client);

        for (var i = 0; i < 10; i++)
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await client.PostRaw("/api/v1/plans/no-such-plan/pdf", "{}")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PostRaw("/api/v1/plans/no-such-plan/pdf", "{}")).StatusCode);
    }

    [Fact]
    public async Task ST08_Req4_WithoutTheHeaderTheRemoteAddressIsTheClient()
    {
        using var app = App(permitLimit: 1);
        using var client = app.CreateClient();

        // No header: the connection's address (the same for every test-server call) is the key.
        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostConfigure(client));

        // A header names a different client, so it gets its own window.
        Assert.Equal(HttpStatusCode.OK, await PostConfigure(client, "203.0.113.9"));
    }

    [Fact]
    public async Task ST08_Req4_TheDefaultIs120PerWindow()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        for (var i = 0; i < 120; i++)
            Assert.Equal(HttpStatusCode.OK, await PostConfigure(client));
        Assert.Equal(HttpStatusCode.TooManyRequests, await PostConfigure(client));
    }

    [Fact]
    public async Task ST08_Req4_The429IsProblemDetails()
    {
        using var app = App(permitLimit: 1);
        using var client = app.CreateClient();
        await PostConfigure(client);

        var response = await client.PostRaw(Configure, "{}");

        await Http.AssertProblem(response, HttpStatusCode.TooManyRequests);
    }

    [Theory]
    [InlineData("PE-GC-65")]
    [InlineData("PE-GC-66")]
    public void DF008_ANonPositiveSettingStopsStartUpBeforeTheHostStarts(string id)
    {
        var golden = GoldenCases.Load("EP-Plan-Engine").GetProperty("startup").EnumerateArray()
            .Single(c => c.GetProperty("id").GetString() == id);
        var setting = golden.GetProperty("setting").GetString()!;
        var lifetime = new SpyLifetime();
        using var app = new ApiFactory { Settings = new Dictionary<string, string> { [setting] = golden.GetProperty("value").GetString()! } };
        using var spied = app.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<IHostLifetime>(lifetime)));

        var error = Assert.ThrowsAny<Exception>(() => spied.CreateClient());

        // A failure after the host began starting races its disposal, which hides the setting's name.
        Assert.False(lifetime.Started);
        Assert.Contains(setting.Split(':')[^1], error.ToString(), StringComparison.Ordinal);
    }

    private sealed class SpyLifetime : IHostLifetime
    {
        public bool Started { get; private set; }

        public Task WaitForStartAsync(CancellationToken cancellationToken)
        {
            Started = true;
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

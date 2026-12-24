using System.Net;
using System.Net.Http.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;

namespace Plans.Api.Tests;

/// <summary>EP-Builds-and-Guide/ST-12: the answers that never reach the database (no device key). The rest: <c>PdfEmailTests</c>.</summary>
public sealed class PdfEmailApiTests
{
    private const string Path = $"/api/v1/plans/{TestShelfPlan.Id}/pdf/email";

    [Fact]
    public async Task ST12_AC5_APaidPlanNotOwnedAnswers404()
    {
        using var app = new ApiFactory { Plans = [new TestShelfPlan(paid: true)] };
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(Path, new { email = "builder@example.test" });

        await Http.AssertProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ST12_Req4_TheEleventhFromOneAddressGets429WithTryAgainInAnHour()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        for (var i = 0; i < 10; i++)
        {
            using var allowed = await client.PostAsJsonAsync(Path, new { email = "not-an-email" });
            Assert.Equal(HttpStatusCode.BadRequest, allowed.StatusCode);
        }
        using var limited = await client.PostAsJsonAsync(Path, new { email = "not-an-email" });

        var problem = await Http.Read(limited, HttpStatusCode.TooManyRequests);
        Assert.Equal("Too many tries. Try again in an hour.", problem.Str("detail"));
    }

    [Fact]
    public async Task ST12_Req5_TheEndpointIsInTheOpenApiDocument()
    {
        using var app = new ApiFactory { Environment = "Development" };

        var document = await app.CreateClient().GetJson("/openapi/v1.json");

        var post = document.GetProperty("paths").GetProperty("/api/v1/plans/{id}/pdf/email").GetProperty("post");
        Assert.True(post.GetProperty("responses").TryGetProperty("202", out _));
    }
}

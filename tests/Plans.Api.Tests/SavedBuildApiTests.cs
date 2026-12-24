using System.Net;
using System.Net.Http.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.Engine;

namespace Plans.Api.Tests;

/// <summary>The saved-build answers that never reach the database (no device key). The rest: <c>SavedBuildTests</c>.</summary>
public sealed class SavedBuildApiTests
{
    [Theory]
    [InlineData("builder@example.test", "no-such-plan", "", HttpStatusCode.NotFound)]
    [InlineData("builder@example.test", null, "", HttpStatusCode.NotFound)]
    [InlineData(null, TestShelfPlan.Id, "", HttpStatusCode.BadRequest)]
    [InlineData("not-an-email", TestShelfPlan.Id, "", HttpStatusCode.BadRequest)]
    [InlineData("builder@example.test", TestShelfPlan.Id, "width=45", HttpStatusCode.BadRequest)]
    public async Task ST09_AC7_ASaveThatCannotBeKeptIsRefused(string? email, string? planId, string query, HttpStatusCode expected)
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/v1/builds", new { email, planId, query });

        await Http.AssertProblem(response, expected);
    }

    [Fact]
    public async Task ST09_AC6_APaidPlanNotOwnedAnswers404()
    {
        using var app = new ApiFactory { Plans = [new TestShelfPlan(paid: true)] };
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/v1/builds",
            new { email = "builder@example.test", planId = TestShelfPlan.Id, query = "" });

        await Http.AssertProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ST09_AC5_WritingProgressWithNoDeviceKeyAnswers404()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        using var response = await client.PutAsJsonAsync("/api/v1/builds/ABCD1234/progress",
            new { have = Array.Empty<string>(), done = Array.Empty<int>(), last = 0 });

        await Http.AssertProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DF010_AC5_ChangingABuildWithNoDeviceKeyAnswers404()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        using var response = await client.PutAsJsonAsync("/api/v1/builds/ABCD1234", new { query = "", startOver = true });

        await Http.AssertProblem(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ST09_Req2_TheEleventhSaveFromOneAddressGets429()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        for (var i = 0; i < 10; i++)
        {
            using var allowed = await client.PostAsJsonAsync("/api/v1/builds", new { planId = TestShelfPlan.Id });
            Assert.Equal(HttpStatusCode.BadRequest, allowed.StatusCode);
        }
        using var limited = await client.PostAsJsonAsync("/api/v1/builds", new { planId = TestShelfPlan.Id });

        await Http.AssertProblem(limited, HttpStatusCode.TooManyRequests);
    }
}

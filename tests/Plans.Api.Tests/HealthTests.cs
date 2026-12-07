using System.Net;
using Plans.Api.Tests.Infrastructure;

namespace Plans.Api.Tests;

public class HealthTests
{
    [Fact]
    public async Task ST08_AC9_HealthStillReturns200()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        var response = await client.GetAsync("/api/v1/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

namespace Plans.Uat.Tests;

/// <summary>
/// The UAT smoke check (EP-Release-Pipeline/ST-05 Req 2): the expected build is up in UAT and the
/// API answers. The QA agent runs these first for every release candidate.
/// </summary>
[Collection(UatCollection.Name)]
[Trait("Category", "Uat")]
public class SmokeTests(UatFixture uat)
{
    [Fact]
    public async Task ST05_Smoke_HealthIsUpInUatWithTheExpectedVersion()
    {
        var health = await uat.GetJson("/api/v1/health");

        Assert.Equal("ok", health.GetProperty("status").GetString());
        Assert.True(health.GetProperty("environment").GetString() == "UAT",
            $"environment is \"{health.GetProperty("environment").GetString()}\", expected \"UAT\": is {UatSettings.UrlVariable} the UAT site?");

        var version = health.GetProperty("version").GetString();
        Assert.True(version == uat.Settings.ExpectedVersion,
            $"UAT is running version {version} (commit {health.GetProperty("commit").GetString()}), " +
            $"but {UatSettings.ExpectedVersionVariable} expects {uat.Settings.ExpectedVersion}.");
    }

    [Fact]
    public async Task ST05_Smoke_PlansListReturns200()
    {
        var plans = await uat.GetJson("/api/v1/plans");

        Assert.Equal(System.Text.Json.JsonValueKind.Array, plans.ValueKind);
    }
}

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

        const string what = "GET /api/v1/health";
        Assert.Equal("ok", UatFixture.Text(health, "status", what));
        var environment = UatFixture.Text(health, "environment", what);
        Assert.True(environment == "UAT", $"environment is \"{environment}\", expected \"UAT\": is {UatSettings.UrlVariable} the UAT site?");

        var version = UatFixture.Text(health, "version", what);
        Assert.True(version == uat.Settings.ExpectedVersion,
            $"UAT is running version {version} (commit {UatFixture.Text(health, "commit", what)}), " +
            $"but {UatSettings.ExpectedVersionVariable} expects {uat.Settings.ExpectedVersion}.");
    }

    [Fact]
    public async Task ST05_Smoke_PlansListReturns200()
    {
        var plans = await uat.GetJson("/api/v1/plans");

        Assert.Equal(System.Text.Json.JsonValueKind.Array, plans.ValueKind);
    }
}

using System.Text.Json;

namespace Plans.Uat.Tests;

/// <summary>
/// EP-Tote-Wall/ST-04: the release candidate in UAT builds the rack the golden cases describe.
/// Expected values come from golden-cases.json (see <see cref="ToteWallComparison"/>).
/// </summary>
[Collection(UatCollection.Name)]
[Trait("Category", "Uat")]
public class ToteWallTests(UatFixture uat)
{
    /// <summary>Req 4: each check finishes in under 10 seconds.</summary>
    private const int Limit = 10_000;

    [Fact(Timeout = Limit)]
    public async Task ST04_AC1_UatListsTheToteWallAsALivePlan()
    {
        var (id, version) = ToteWallComparison.Plan();
        var plans = await uat.GetJson("/api/v1/plans");

        var listed = plans.EnumerateArray().Where(p => UatFixture.Text(p, "id", "A plan in GET /api/v1/plans") == id).ToList();
        Assert.True(listed.Count == 1, $"GET /api/v1/plans lists \"{id}\" {listed.Count} times, expected once.");
        Assert.True(listed[0].GetProperty("version").GetInt32() >= version, "The golden file's version or a later one.");
        Assert.Equal("live", UatFixture.Text(listed[0], "status", $"The {id} plan"));
    }

    [Fact(Timeout = Limit)]
    public async Task ST04_AC2_TheDefaultToteWallInUatMatchesTWGC01()
    {
        // No inputs at all: the default build.
        var response = await Configure(new { version = ToteWallComparison.Plan().Version });

        ToteWallComparison.AssertNone(ToteWallComparison.EveryValue(ToteWallComparison.Case("TW-GC-01"), response));
    }

    [Fact(Timeout = Limit)]
    public async Task ST04_AC3_ARackTallerThanTheCeilingBuildsInUatWithTheWarningTWGC04Says() =>
        await AssertOutcomeBracesAndHardware("TW-GC-04");

    [Fact(Timeout = Limit)]
    public async Task ST04_AC3_AWallMountedToteWallInUatHasNoBraceAndTheHardwareOfTWGC13() =>
        await AssertOutcomeBracesAndHardware("TW-GC-13");

    [Theory(Timeout = Limit)]
    [InlineData("/")]
    [InlineData("/tote-wall")]
    public async Task ST04_AC4_ThePageAnswersThroughAccessWithTheApp(string path)
    {
        var page = await uat.GetPage(path);

        Assert.True(page.Contains("<app-root", StringComparison.Ordinal),
            $"GET {path}: 200 with HTML, but not the app's page (no <app-root>).");
    }

    private async Task AssertOutcomeBracesAndHardware(string caseId)
    {
        var golden = ToteWallComparison.Case(caseId);
        var response = await Configure(new { version = ToteWallComparison.Plan().Version, inputs = golden.GetProperty("inputs") });

        ToteWallComparison.AssertNone(ToteWallComparison.OutcomeBracesAndHardware(golden, response));
    }

    /// <summary>
    /// Configures the golden file's plan. The body always names its version (<c>tote-wall@1</c>):
    /// left out, UAT would build the latest version, which a later tote-wall@2 would change.
    /// </summary>
    private Task<JsonElement> Configure(object body) =>
        uat.PostJson($"/api/v1/plans/{ToteWallComparison.Plan().Id}/configure", JsonSerializer.Serialize(body));
}

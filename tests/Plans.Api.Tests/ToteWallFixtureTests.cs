using System.Text.Json;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.ToteWall;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.Results;

namespace Plans.Api.Tests;

/// <summary>
/// EP-Tote-Wall/ST-02 Req 7 (EP-Model-Viewer MV-D8): the front end's recorded responses are what the
/// real endpoint returns today. The files are the endpoint's own answer, never edited by hand: when
/// the response changes on purpose (a new field, a new CR), this test fails until they are re-recorded.
/// </summary>
/// <remarks>
/// To re-record both, run this class with <c>C1X_RECORD_FIXTURES=1</c> set
/// (<c>dotnet test tests/Plans.Api.Tests -e C1X_RECORD_FIXTURES=1 --filter ToteWallFixtureTests</c>),
/// then commit the changed files under <c>web/src/testing/fixtures/</c>. The <c>tote-wall-</c> files are version 1,
/// drawn by the pages the other plans still use; the <c>drawn-</c> files are the newest version (PE-D40).
/// </remarks>
public class ToteWallFixtureTests
{
    private const string RecordVariable = "C1X_RECORD_FIXTURES";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    [Fact]
    public async Task CR36_AC4_CR31_AC4_ST02_Req7_TheDefaultBuildMatchesTheRecording()
    {
        // The default build is TW-GC-01: no inputs at all.
        await AssertFixture("tote-wall-default.json", "{}", expectedBays: 4, expectedRows: 5);
    }

    [Fact]
    public async Task ST02_Req7_TheFiveByFiveFixtureIsWhatTheEndpointReturnsForTWGC17()
    {
        // TW-GC-17's inputs are read from golden-cases.json, never copied.
        var inputs = JsonSerializer.Serialize(ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-17")));
        await AssertFixture("tote-wall-5x5.json", inputs, expectedBays: 5, expectedRows: 5);
    }

    // EP-Model-Viewer/ST-08: the home page's other two showcase builds and the plan's own description (its showcase list).
    [Fact]
    public async Task ST08_TheThreeByFourFixtureIsWhatTheEndpointReturnsForTWGC03()
    {
        await AssertFixture("tote-wall-3x4.json", GoldenInputs("TW-GC-03"), expectedBays: 3, expectedRows: 4);
    }

    [Fact]
    public async Task ST08_TheOnTheWallFixtureIsWhatTheEndpointReturnsForTWGC13()
    {
        await AssertFixture("tote-wall-on-the-wall.json", GoldenInputs("TW-GC-13"), expectedBays: 4, expectedRows: 5);
    }

    /// <summary>PE-D40: the plan whose steps describe their pictures, standing on its own and screwed to the wall.</summary>
    [Fact]
    public async Task TheDrawnFixturesAreWhatTheEndpointReturns()
    {
        using var app = Factory();
        var client = app.CreateClient();
        await CheckOrRecord("drawn-plan.json", await client.GetJson("/api/v1/plans/tote-wall"));
        await CheckOrRecord("drawn-default.json", await client.PostJson("/api/v1/plans/tote-wall/configure", "{}"));
        await CheckOrRecord("drawn-on-the-wall.json",
            await client.PostJson("/api/v1/plans/tote-wall/configure", $$"""{ "inputs": {{GoldenInputs("TW-GC-13")}} }"""));
    }

    // EP-Drawings/ST-01: the smallest rack, which DR-GC-02 draws.
    [Fact]
    public async Task DrawingsST01_TheOneByOneFixtureIsWhatTheEndpointReturnsForTWGC02()
    {
        await AssertFixture("tote-wall-1x1.json", GoldenInputs("TW-GC-02"), expectedBays: 1, expectedRows: 1);
    }

    // EP-Plan-Page/ST-03: the plan page's answers to a snapped gap, a custom tote the engine can't build, and a build
    // over the max height (the browser tests serve each for the values that produce it, web/e2e/fixtures.ts).
    [Theory]
    [InlineData("TW-GC-07", "tote-wall-gap-snapped.json", "ok")]
    [InlineData("TW-GC-10", "tote-wall-lip-invalid.json", "invalid")]
    [InlineData("TW-GC-04", "tote-wall-over-height.json", "ok")]
    public async Task PlanPageST03_TheRecordedAnswerIsWhatTheEndpointReturns(string id, string fileName, string outcome)
    {
        using var app = Factory();
        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure", $$"""{ "version": 1, "inputs": {{GoldenInputs(id)}} }""");
        Assert.Equal(outcome, response.Str("outcome"));
        await CheckOrRecord(fileName, response);
    }

    [Fact]
    public async Task ST08_ThePlanFixtureIsWhatTheEndpointReturnsForTheToteWall()
    {
        using var app = Factory();
        var plan = await app.CreateClient().GetJson("/api/v1/plans/tote-wall?version=1");
        Assert.Equal(4, plan.GetProperty("showcase").GetArrayLength());
        await CheckOrRecord("tote-wall-plan.json", plan);
    }

    /// <summary>
    /// The browser tests answer each showcase preset with the file named here (web/e2e/fixtures.ts), so each file must be
    /// what the endpoint returns for that preset's own inputs, not only for the golden case it was recorded from.
    /// </summary>
    [Theory]
    [InlineData("Three by four", "tote-wall-3x4.json")]
    [InlineData("Five wide", "tote-wall-5x5.json")]
    [InlineData("On the wall", "tote-wall-on-the-wall.json")]
    public async Task ST08_EachShowcasePresetGetsItsRecordedBuild(string preset, string fileName)
    {
        using var app = Factory();
        var client = app.CreateClient();
        var plan = await client.GetJson("/api/v1/plans/tote-wall?version=1");
        var inputs = plan.GetProperty("showcase").EnumerateArray().Single(p => p.Str("name") == preset).GetProperty("inputs");
        var response = await client.PostJson("/api/v1/plans/tote-wall/configure", $$"""{ "version": 1, "inputs": {{inputs.GetRawText()}} }""");
        await CheckOrRecord(fileName, response);
    }

    [Fact]
    public async Task CR36_AC6_RecordTheGoldenTurnsForTheViewer()
    {
        using var app = new ApiFactory { Plans = [new TurnFixturePlan()] };
        var response = await app.CreateClient().PostJson("/api/v1/plans/test-shelf/configure", "{}");
        Assert.Equal("ok", response.Str("outcome"));
        Assert.Equal(["length", "width"], response.Items("parts").Select(p => p.GetProperty("rotation").Str("about")));
        await CheckOrRecord("turned-parts.json", response);
    }

    private sealed class TurnFixturePlan : IPlanGenerator
    {
        public PlanIdentity Identity { get; } = new TestShelfPlan().Identity;
        public InputSchema Schema { get; } = new([]);
        public IReadOnlyList<string> StockIds { get; } = ["2x4"];

        public IReadOnlyList<ValidationMessage> Validate(NormalizedInputs inputs, ReferenceValues reference) => [];

        public PlanResult Generate(NormalizedInputs inputs, ReferenceValues reference)
        {
            var board = TurnGoldenTests.PartFrom("PE-GC-62");
            var stile = TurnGoldenTests.PartFrom("PE-GC-63") with { Min = new Vec3(board.Size.X + 2m, 0m, 0m) };
            return TurnGoldenTests.ResultFor(board, stile);
        }
    }

    private static string GoldenInputs(string id) =>
        JsonSerializer.Serialize(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(id)));

    private static ApiFactory Factory() => new()
    {
        Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
    };

    private static async Task AssertFixture(string fileName, string inputsJson, int expectedBays, int expectedRows)
    {
        using var app = Factory();
        var response = await app.CreateClient().PostJson("/api/v1/plans/tote-wall/configure", $$"""{ "version": 1, "inputs": {{inputsJson}} }""");

        // A sanity check that the recorded build is the one the file's name says.
        Assert.Equal("ok", response.Str("outcome"));
        Assert.Equal((expectedBays.ToString(), expectedRows.ToString()),
            (response.GetProperty("inputs").Str("bays"), response.GetProperty("inputs").Str("rows")));
        await CheckOrRecord(fileName, response);
    }

    internal static async Task CheckOrRecord(string fileName, JsonElement response)
    {
        if (fileName.StartsWith("tote-wall", StringComparison.Ordinal) && response.TryGetProperty("parts", out _))
        {
            Assert.Empty(response.Items("pivots"));
            Assert.Empty(response.Items("slides"));
        }

        var path = Path.Combine(RepositoryRoot(), "web", "src", "testing", "fixtures", fileName);
        // Always LF, so the files read the same on Windows and in CI (indented JSON uses the machine's newline).
        var recorded = JsonSerializer.Serialize(response, Indented).Replace("\r\n", "\n") + "\n";

        if (Environment.GetEnvironmentVariable(RecordVariable) == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, recorded);
            return;
        }

        Assert.True(File.Exists(path), $"{fileName} is missing. Record it with {RecordVariable}=1 (see this class's remarks).");
        var committed = (await File.ReadAllTextAsync(path)).Replace("\r\n", "\n");
        Assert.True(committed == recorded,
            $"web/src/testing/fixtures/{fileName} no longer matches what the endpoint returns. "
            + $"Re-record both fixtures with {RecordVariable}=1 and commit them (see this class's remarks).");
    }

    /// <summary>The folder holding <c>Plans.sln</c>, found by walking up from the test's output folder.</summary>
    internal static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Plans.sln")))
                return dir.FullName;
        }

        throw new InvalidOperationException("Couldn't find Plans.sln above the test output folder.");
    }
}

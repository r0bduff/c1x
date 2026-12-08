using System.Net;
using System.Xml.Linq;
using Plans.Api.Configuration;
using Plans.Api.Tests.Infrastructure;

namespace Plans.Api.Tests;

/// <summary>GET /api/v1/health: liveness (ST-08 AC9) and build info (EP-Release-Pipeline/ST-01).</summary>
public class HealthTests
{
    [Fact]
    public async Task ST08_AC9_HealthStillReturns200()
    {
        using var app = new ApiFactory();
        using var client = app.CreateClient();

        var response = await client.GetAsync("/api/v1/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Http.Read(response, HttpStatusCode.OK);
        Assert.Equal("ok", body.Str("status"));
    }

    [Fact]
    public async Task ST01_AC1_ReportsTheBuildInfoItWasBuiltWith()
    {
        using var app = new ApiFactory { Build = new BuildInfo("0.3.0-rc.2", "a1b2c3d", "2026-12-07T15:00:00Z") };

        var body = await app.CreateClient().GetJson("/api/v1/health");

        Assert.Equal(
            ["status", "version", "commit", "builtAt", "environment"],
            body.EnumerateObject().Select(p => p.Name));
        Assert.Equal("ok", body.Str("status"));
        Assert.Equal("0.3.0-rc.2", body.Str("version"));
        Assert.Equal("a1b2c3d", body.Str("commit"));
        Assert.Equal("2026-12-07T15:00:00Z", body.Str("builtAt"));
    }

    [Fact]
    public void ST01_AC1_BuildArgumentsInTheAssemblyMetadataBecomeTheBuildInfo()
    {
        var metadata = new Dictionary<string, string?>
        {
            [BuildInfo.VersionKey] = "0.3.0-rc.2",
            [BuildInfo.CommitKey] = "a1b2c3d",
            [BuildInfo.BuiltAtKey] = "2026-12-07T15:00:00Z",
        };

        var build = BuildInfo.From(metadata, () => "not used");

        Assert.Equal(new BuildInfo("0.3.0-rc.2", "a1b2c3d", "2026-12-07T15:00:00Z"), build);
    }

    [Fact]
    public void ST01_AC2_AMissingBuiltAtFallsBackAndAMissingCommitIsUnknown()
    {
        var metadata = new Dictionary<string, string?> { [BuildInfo.VersionKey] = "0.2.0-local", [BuildInfo.BuiltAtKey] = "" };

        var build = BuildInfo.From(metadata, () => "2026-12-07T09:30:00Z");

        Assert.Equal(new BuildInfo("0.2.0-local", "unknown", "2026-12-07T09:30:00Z"), build);
    }

    [Fact]
    public async Task ST01_AC2_ALocalBuildReportsVersionPrefixDashLocalAndAnUnknownCommit()
    {
        // This test project is built with no build arguments, like `dotnet run`, so the real
        // assembly metadata is what a local build reports.
        using var app = new ApiFactory();

        var body = await app.CreateClient().GetJson("/api/v1/health");

        Assert.Equal($"{VersionPrefix()}-local", body.Str("version"));
        Assert.Equal("unknown", body.Str("commit"));
        Assert.True(DateTimeOffset.TryParse(body.Str("builtAt"), out _), body.Str("builtAt"));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("UAT")]
    [InlineData("Development")]
    public async Task ST01_AC3_EnvironmentIsTheConfiguredEnvironmentName(string environment)
    {
        using var app = new ApiFactory { Environment = environment };

        var body = await app.CreateClient().GetJson("/api/v1/health");

        Assert.Equal(environment, body.Str("environment"));
    }

    /// <summary>The one written copy of the version (RP-D5), read from the repo's Directory.Build.props.</summary>
    private static string VersionPrefix()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "Directory.Build.props")))
            folder = folder.Parent;
        Assert.NotNull(folder);

        var props = XDocument.Load(Path.Combine(folder.FullName, "Directory.Build.props"));
        var prefix = props.Descendants("VersionPrefix").Single().Value;
        Assert.Matches(@"^\d+\.\d+\.\d+$", prefix);
        return prefix;
    }
}

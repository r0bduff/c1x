using System.ComponentModel;

namespace Plans.Api.Contracts;

/// <summary>The health response (EP-Release-Pipeline/ST-01 Req 3): the app is up, and which build it is.</summary>
[Description("The app is up, and which build is running.")]
public sealed record HealthDto(
    [property: Description("Always \"ok\" when the app answers.")]
    string Status,
    [property: Description("The build's version: \"0.3.0\" in production, \"0.3.0-rc.2\" in UAT, \"<VersionPrefix>-local\" for a local build.")]
    string Version,
    [property: Description("The short commit sha the build came from, or \"unknown\" for a local build.")]
    string Commit,
    [property: Description("When the build was made, UTC ISO-8601 (e.g. \"2026-12-07T15:00:00Z\").")]
    string BuiltAt,
    [property: Description("The ASP.NET environment name: \"Production\", \"UAT\" or \"Development\".")]
    string Environment);

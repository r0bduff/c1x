namespace Plans.Data.Tests.Infrastructure;

/// <summary>ST-07.AC6 support: database tests may skip locally, but never in CI.</summary>
public class DockerEnvironmentTests
{
    [Fact]
    public void ST07_AC6_InCiDatabaseTestsAlwaysRunEvenWithoutDocker() =>
        Assert.Null(DockerEnvironment.Decide(isCi: true, dockerReachable: false));

    [Fact]
    public void ST07_AC6_LocallyWithoutDockerTheyAreSkippedWithAReason() =>
        Assert.Contains("Docker", DockerEnvironment.Decide(isCi: false, dockerReachable: false));

    [Fact]
    public void ST07_AC6_LocallyWithDockerTheyRun() =>
        Assert.Null(DockerEnvironment.Decide(isCi: false, dockerReachable: true));
}

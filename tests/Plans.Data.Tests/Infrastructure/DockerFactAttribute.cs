namespace Plans.Data.Tests.Infrastructure;

/// <summary>
/// A <see cref="FactAttribute"/> for tests that need Docker (Testcontainers starts a real
/// PostgreSQL). When Docker isn't reachable the test is <b>skipped locally</b>, with a reason
/// that says why, but still <b>runs in CI</b> (GitHub sets <c>CI=true</c>), where a missing
/// Docker makes it fail. So nothing slips through just because a runner lost Docker.
/// </summary>
/// <remarks>
/// xUnit 2 has no runtime skip, so the decision is made when the attribute is constructed, i.e.
/// when tests are discovered. See epic.md "ST-07 without local Docker".
/// </remarks>
public sealed class DockerFactAttribute : FactAttribute
{
    public DockerFactAttribute()
    {
        if (DockerEnvironment.SkipReason is { } reason)
            Skip = reason;
    }
}

/// <summary><see cref="DockerFactAttribute"/> for a test with cases.</summary>
public sealed class DockerTheoryAttribute : TheoryAttribute
{
    public DockerTheoryAttribute()
    {
        if (DockerEnvironment.SkipReason is { } reason)
            Skip = reason;
    }
}

/// <summary>Decides whether Docker-backed tests run here (see <see cref="DockerFactAttribute"/>).</summary>
public static class DockerEnvironment
{
    /// <summary>Why Docker tests are skipped here, or null when they must run.</summary>
    public static string? SkipReason { get; } = Decide(
        isCi: string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase),
        dockerReachable: DockerLooksReachable());

    /// <summary>The rule, kept pure so it can be tested: never skip in CI; skip elsewhere when Docker is missing.</summary>
    public static string? Decide(bool isCi, bool dockerReachable) =>
        isCi || dockerReachable
            ? null
            : "Docker isn't running on this machine, so the PostgreSQL (Testcontainers) tests are skipped. "
              + "They always run in CI. Start Docker Desktop to run them locally.";

    // A cheap check for the usual Docker endpoints. It can't prove the daemon answers; if it
    // doesn't, Testcontainers fails the test with its own message, which is what we want.
    private static bool DockerLooksReachable()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOCKER_HOST")))
            return true;
        if (OperatingSystem.IsWindows())
            return File.Exists(@"\\.\pipe\docker_engine"); // Docker Desktop's named pipe
        return File.Exists("/var/run/docker.sock")
            || File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".docker", "run", "docker.sock"));
    }
}

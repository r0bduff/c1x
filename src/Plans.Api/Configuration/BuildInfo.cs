using System.Globalization;
using System.Reflection;

namespace Plans.Api.Configuration;

/// <summary>
/// Which build is running (EP-Release-Pipeline/ST-01): version (e.g. <c>0.3.0-rc.2</c>), short
/// commit and UTC build time. Baked into the assembly at build time (see <c>Plans.Api.csproj</c>
/// and <c>deploy/Dockerfile</c>), read once at start-up and registered as a singleton.
/// </summary>
public sealed record BuildInfo(string Version, string Commit, string BuiltAt)
{
    public const string VersionKey = "C1x.Version";
    public const string CommitKey = "C1x.Commit";
    public const string BuiltAtKey = "C1x.BuiltAt";

    /// <summary>Reads the build info from <paramref name="assembly"/>'s metadata attributes.</summary>
    public static BuildInfo FromAssembly(Assembly assembly)
    {
        // First value per key: a duplicate key from some other package must not stop start-up.
        var metadata = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .GroupBy(a => a.Key)
            .ToDictionary(g => g.Key, g => g.First().Value);
        return From(metadata, () => FileTime(assembly));
    }

    /// <summary>
    /// Builds the info from metadata values. A missing value falls back to what a local build
    /// reports: version <c>unknown</c> (the csproj always supplies one, so this is only a guard),
    /// commit <c>unknown</c>, and <paramref name="fallbackBuiltAt"/> for the build time.
    /// </summary>
    public static BuildInfo From(IReadOnlyDictionary<string, string?> metadata, Func<string> fallbackBuiltAt) => new(
        Value(metadata, VersionKey) ?? "unknown",
        Value(metadata, CommitKey) ?? "unknown",
        Value(metadata, BuiltAtKey) ?? fallbackBuiltAt());

    private static string? Value(IReadOnlyDictionary<string, string?> metadata, string key) =>
        metadata.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    /// <summary>
    /// A local build has no BUILT_AT, so the assembly file's write time stands in for it: close to
    /// the build time, and only ever used locally (image builds always have a BUILT_AT).
    /// </summary>
    private static string FileTime(Assembly assembly) =>
        string.IsNullOrEmpty(assembly.Location)
            ? "unknown"
            : File.GetLastWriteTimeUtc(assembly.Location).ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
}

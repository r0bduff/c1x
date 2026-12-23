using System.Text.Json;

namespace Plans.Api.Tests;

internal static class ToolFixtures
{
    // Record the real response bodies with C1X_RECORD_FIXTURES=1 and the CR38_AC6/AC7 test filter.
    internal static async Task CheckOrRecord(string fileName, byte[] bytes)
    {
        using var json = JsonDocument.Parse(bytes);
        var recorded = JsonSerializer.Serialize(json.RootElement, new JsonSerializerOptions { WriteIndented = true })
            .Replace("\r\n", "\n") + "\n";
        var path = PathFor(fileName);

        if (Environment.GetEnvironmentVariable("C1X_RECORD_FIXTURES") == "1")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, recorded);
        }
        else
        {
            Assert.Equal((await File.ReadAllTextAsync(path)).Replace("\r\n", "\n"), recorded);
        }
    }

    internal static string PathFor(string fileName) =>
        Path.Combine(ToteWallFixtureTests.RepositoryRoot(), "tests", "Plans.Api.Tests", "Fixtures", "CR38", fileName);
}

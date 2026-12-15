using System.Text.Json;

namespace Plans.Core.Tests;

/// <summary>
/// Loads an epic's golden-case file (copied to the test output by the .csproj) so tests
/// read expected values straight from the requirements. Public so the API tests read the same files.
/// </summary>
public static class GoldenCases
{
    public static JsonElement Load(string epic)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "GoldenCases", $"{epic}.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        return doc.RootElement.Clone();
    }
}

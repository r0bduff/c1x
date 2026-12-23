using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Plans.Api.Tests.Infrastructure;
using Plans.Core.Tests.ToteWall;

namespace Plans.Api.Tests;

public class ToteWallCompatibilityTests
{
    public static TheoryData<string> GoldenIds()
    {
        var ids = new TheoryData<string>();
        foreach (var golden in ToteWallTestKit.Cases())
            ids.Add(golden.Str("id"));
        return ids;
    }

    [Theory]
    [MemberData(nameof(GoldenIds))]
    public async Task CR38_AC8_EveryToteWallGoldenResponseMatchesTheRelease(string id)
    {
        // Recorded from the unmodified release at 9dc44c7, using each golden case's inputs.
        using var baseline = JsonDocument.Parse(await File.ReadAllBytesAsync(ToolFixtures.PathFor("tote-wall-configure-sha256.json")));
        using var app = new ApiFactory
        {
            Plans = [], KeepRegisteredPlans = true, ReferenceData = ToteWallTestKit.ReferenceData(),
        };
        using var client = app.CreateClient();
        var inputs = ToteWallTestKit.InputsOf(ToteWallTestKit.Case(id));
        using var response = await client.PostRaw("/api/v1/plans/tote-wall/configure", JsonSerializer.Serialize(new { inputs }));
        response.EnsureSuccessStatusCode();
        var bytes = await response.Content.ReadAsByteArrayAsync();

        // CR-39 added cutNote; with it taken out, the response is byte for byte the release's (CR39_AC2).
        var withoutNotes = Regex.Replace(Encoding.UTF8.GetString(bytes), """,\"cutNote\":\"(?:[^\"\\]|\\.)*\"""", "");
        Assert.Equal(baseline.RootElement.Str(id), Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(withoutNotes))));
        using var json = JsonDocument.Parse(bytes);
        Assert.All(json.RootElement.Items("parts"), part =>
        {
            Assert.False(part.TryGetProperty("tool", out _));
            Assert.False(part.TryGetProperty("facing", out _));
        });
    }
}

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Plans.Uat.Tests;

/// <summary>
/// EP-Tote-Wall/ST-04 AC5: the comparison behind the tote wall's UAT checks notices every value it
/// is meant to, and says which. These need no UAT site: they compare golden-cases.json with the
/// endpoint's recorded answer for the default build (kept current by ST02_Req7), so like
/// <see cref="UatSettingsTests"/> they are not in the UAT collection.
/// </summary>
public class ToteWallComparisonTests
{
    private static JsonElement Recorded()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "tote-wall-default.json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.Clone();
    }

    /// <summary>TW-GC-01 as a local copy with one expected value changed.</summary>
    private static JsonElement Changed(Action<JsonNode> change)
    {
        var golden = JsonNode.Parse(ToteWallComparison.Case("TW-GC-01").GetRawText())!;
        change(golden["expected"]!);
        return JsonSerializer.SerializeToElement(golden);
    }

    [Fact]
    public void ST04_AC2_TheRecordedDefaultBuildMatchesTWGC01()
    {
        Assert.Empty(ToteWallComparison.EveryValue(ToteWallComparison.Case("TW-GC-01"), Recorded()));
    }

    public static TheoryData<string, Action<JsonNode>, string> Changes => new()
    {
        { "railTops", e => e["railTops"]![0] = 16.875m, "16.875" },
        { "overallWidth", e => e["overallWidth"] = 92.5m, "expected 92.5, got 91.5" },
        { "overallHeight", e => e["overallHeight"] = 85m, "expected 85, got 84.5" },
        { "overallDepth", e => e["overallDepth"] = 30m, "expected 30, got 31.5" },
        { "toteCount", e => e["toteCount"] = 21, "expected 21, got 20" },
        { "boardLengthFeet", e => e["boardLengthFeet"] = 10, "expected 10, got 8" },
        { "cutList U-01 qty", e => e["cutList"]![0]!["qty"] = 11, "expected 11, got 10" },
        { "cutList U-01 stock", e => e["cutList"]![0]!["stock"] = "2x6", "expected 2x6, got 2x4" },
        { "cutList U-01 length", e => e["cutList"]![0]!["length"] = 82m, "expected 82, got 81.5" },
        { "cutList U-01 width", e => e["cutList"]![0]!["width"] = 5.5m, "expected 5.5, got 3.5" },
        { "cutList U-01 thickness", e => e["cutList"]![0]!["thickness"] = 0.75m, "expected 0.75, got 1.5" },
        { "braces brace-1 partNumber", e => e["braces"]![0]!["partNumber"] = "X-02", "expected X-02, got X-01" },
        { "braces brace-1 bays", e => e["braces"]![0]!["bays"] = 3, "expected 3, got 2" },
        { "braces brace-1 length", e => e["braces"]![0]!["length"] = 94m, "expected 94, got 93.75" },
        { "braces brace-1 endCut", e => e["braces"]![0]!["endCut"] = 6m, "expected 6 at both ends, got 2 cuts at 5.625 and 5.625" },
        { "braces brace-1 angleDegrees", e => e["braces"]![0]!["angleDegrees"] = 58.3m, "expected 58.3, got 58.15" },
        { "braces", e => e["braces"]![0]!["id"] = "brace-9", "brace-9" },
        { "hardware screw-3in", e => e["hardware"]!["screw-3in"] = 50, "expected 50, got 52" },
        { "steps", e => e["steps"]![0] = "Build one frame", "Build one frame" },
        { "validation", e => e["validation"]![0]!["code"] = "TIP_RISK", "TIP_RISK" },
    };

    [Theory]
    [MemberData(nameof(Changes))]
    public void ST04_AC5_AChangedExpectedValueIsReportedWithTheCaseFieldAndBothValues(string field, Action<JsonNode> change, string values)
    {
        var differences = ToteWallComparison.EveryValue(Changed(change), Recorded());

        var difference = Assert.Single(differences);
        Assert.StartsWith($"TW-GC-01 {field}: expected ", difference);
        Assert.Contains(", got ", difference);
        Assert.Contains(values, difference);
    }

    [Fact]
    public void ST04_AC5_AChangedOutcomeIsReported_AndSoAreThePartsAnInvalidBuildMustNotHave()
    {
        var differences = ToteWallComparison.EveryValue(Changed(e => e["outcome"] = "invalid"), Recorded());

        Assert.Equal(
            ["TW-GC-01 outcome: expected invalid, got ok", $"TW-GC-01 parts: expected 0, got {Recorded().GetProperty("parts").GetArrayLength()}"],
            differences);
    }

    [Fact]
    public void ST04_AC5_AnAngleWithinFiveHundredthsOfADegreeIsNotADifference()
    {
        var golden = Changed(e => e["braces"]![0]!["angleDegrees"] = 58.18m);

        Assert.Empty(ToteWallComparison.EveryValue(golden, Recorded()));
    }

    /// <summary>The recorded answer with one thing changed, as a broken rc might send it.</summary>
    private static JsonElement Broken(Action<JsonNode> change)
    {
        var response = JsonNode.Parse(Recorded().GetRawText())!;
        change(response);
        return JsonSerializer.SerializeToElement(response);
    }

    private static JsonNode Part(JsonNode response, string id) =>
        response["parts"]!.AsArray().Single(p => (string)p!["id"]! == id)!;

    [Fact]
    public void ST04_AC5_ABraceMissingAnEndCutIsReportedWithHowManyCutsItHas()
    {
        var response = Broken(r => Part(r, "brace-1")["cuts"]!.AsArray().RemoveAt(1));

        var difference = Assert.Single(ToteWallComparison.EveryValue(ToteWallComparison.Case("TW-GC-01"), response));
        Assert.StartsWith("TW-GC-01 braces brace-1 endCut: expected ", difference);
        Assert.Contains("got 1 cut at ", difference);
    }

    [Fact]
    public void ST04_AC5_HardwareListedTwiceIsReportedNotThrown()
    {
        var response = Broken(r => r["hardware"]!.AsArray().Add(r["hardware"]![0]!.DeepClone()));

        var difference = Assert.Single(ToteWallComparison.EveryValue(ToteWallComparison.Case("TW-GC-01"), response));
        Assert.Matches(@"^TW-GC-01 hardware \S+: expected \d+, got \d+ and \d+$", difference);
    }

    [Fact]
    public void ST04_AC5_MissingBackUprightsAreReportedNotThrown()
    {
        var response = Broken(r => Part(r, "upright-0-back")["id"] = "upright-back-0");

        Assert.Contains(ToteWallComparison.EveryValue(ToteWallComparison.Case("TW-GC-01"), response),
            d => d.StartsWith("TW-GC-01 braces brace-1 bays: expected ", StringComparison.Ordinal) && d.Contains(", got unknown", StringComparison.Ordinal));
    }

    [Fact]
    public void ST04_AC5_TheFailureMessageListsEveryDifference()
    {
        var golden = Changed(e => { e["overallWidth"] = 92.5m; e["toteCount"] = 21; });

        var failure = Assert.ThrowsAny<Xunit.Sdk.XunitException>(
            () => ToteWallComparison.AssertNone(ToteWallComparison.EveryValue(golden, Recorded())));

        Assert.Contains("TW-GC-01 overallWidth: expected 92.5, got 91.5", failure.Message);
        Assert.Contains("TW-GC-01 toteCount: expected 21, got 20", failure.Message);
    }
}

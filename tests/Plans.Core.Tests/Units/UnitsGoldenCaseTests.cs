using System.Text.Json;
using Plans.Core.Units;

namespace Plans.Core.Tests.Units;

/// <summary>EP-Plan-Engine/ST-02: formatter and snapper against PE-GC-01…30.</summary>
public class UnitsGoldenCaseTests
{
    private static readonly JsonElement Cases = GoldenCases.Load("EP-Plan-Engine");

    // xUnit needs serializable arguments, so each row carries only the case id;
    // the test looks the case up again.
    public static TheoryData<string> FormatCaseIds() => Ids("format");
    public static TheoryData<string> SnapCaseIds() => Ids("snap");

    [Theory]
    [MemberData(nameof(FormatCaseIds))]
    public void ST02_AC1_FormatsGoldenCase(string id)
    {
        var c = Find("format", id);

        var text = InchFormatter.Format(c.GetProperty("value").GetDecimal());

        Assert.Equal(c.GetProperty("expected").GetString(), text);
    }

    [Theory]
    [MemberData(nameof(SnapCaseIds))]
    public void ST02_AC2_SnapsGoldenCase(string id)
    {
        var c = Find("snap", id);
        var input = c.GetProperty("input");
        var range = new StepRange(
            input.GetProperty("min").GetDecimal(),
            input.GetProperty("max").GetDecimal(),
            input.GetProperty("step").GetDecimal());

        var result = StepSnapper.Snap(c.GetProperty("raw").GetDecimal(), range);

        Assert.Equal(c.GetProperty("expected").GetDecimal(), result.Value);
        Assert.Equal(ParseNotice(c.GetProperty("notice").GetString()), result.Notice);
    }

    [Fact]
    public void ST02_AC3_GoldenCasesAreLoadedFromTheRequirementsFile()
    {
        // Guards against the file silently failing to copy (an empty theory passes).
        Assert.Equal(13, Cases.GetProperty("format").GetArrayLength());
        Assert.Equal(11, Cases.GetProperty("snap").GetArrayLength());
    }

    private static TheoryData<string> Ids(string section)
    {
        var data = new TheoryData<string>();
        foreach (var c in Cases.GetProperty(section).EnumerateArray())
            data.Add(c.GetProperty("id").GetString()!);
        return data;
    }

    private static JsonElement Find(string section, string id) =>
        Cases.GetProperty(section).EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);

    private static SnapNotice ParseNotice(string? notice) => notice switch
    {
        "none" => SnapNotice.None,
        "snapped" => SnapNotice.Snapped,
        "clamped" => SnapNotice.Clamped,
        _ => throw new InvalidOperationException($"Unknown notice '{notice}' in golden cases."),
    };
}

using System.Text.Json;
using Plans.Core.Plans.ToteWall;

namespace Plans.Core.Tests.ToteWall;

/// <summary>
/// EP-Tote-Wall/ST-01 Req 7: the shared geometry helper, checked against the golden cases'
/// sizes and brace lengths, which ST-02 will rely on.
/// </summary>
public class ToteWallGeometryTests
{
    /// <summary>The cases that build: those with sizes to compare (TW-GC-07 only says "same as TW-GC-01").</summary>
    public static TheoryData<string> BuildableCaseIds()
    {
        var data = new TheoryData<string>();
        foreach (var id in BuildableIds())
            data.Add(id);
        return data;
    }

    private static List<string> BuildableIds() =>
        [.. ToteWallTestKit.Cases()
            .Where(c => c.GetProperty("expected").TryGetProperty("overallWidth", out _))
            .Select(c => c.GetProperty("id").GetString()!)];

    [Fact]
    public void ST01_Req7_TheBuildableCasesWereLoaded()
    {
        // 30 cases, less TW-GC-08/10/18 (invalid, nothing to measure) and TW-GC-07, 25 and 26 (same as TW-GC-01).
        Assert.Equal(24, BuildableIds().Count);
    }

    [Theory]
    [MemberData(nameof(BuildableCaseIds))]
    public void ST01_Req7_TheSizesMatchTheGoldenCase(string id)
    {
        var golden = ToteWallTestKit.Case(id);
        var expected = golden.GetProperty("expected");

        var geometry = GeometryOf(golden);

        Assert.Equal(expected.GetProperty("railTops").EnumerateArray().Select(t => t.GetDecimal()), geometry.RailTops);
        Assert.Equal(expected.GetProperty("overallWidth").GetDecimal(), geometry.OverallWidth);
        Assert.Equal(expected.GetProperty("overallHeight").GetDecimal(), geometry.OverallHeight);
        Assert.Equal(expected.GetProperty("overallDepth").GetDecimal(), geometry.OverallDepth);
    }

    [Theory]
    [MemberData(nameof(BuildableCaseIds))]
    public void ST01_Req7_TheUprightLengthMatchesTheGoldenCutList(string id)
    {
        var golden = ToteWallTestKit.Case(id);

        var geometry = GeometryOf(golden);

        var uprights = golden.GetProperty("expected").GetProperty("cutList").EnumerateArray()
            .Single(p => p.GetProperty("partNumber").GetString() == "U-01");
        Assert.Equal(uprights.GetProperty("length").GetDecimal(), geometry.UprightLength);
    }

    [Theory]
    [MemberData(nameof(BuildableCaseIds))]
    public void ST01_Req7_TheBraceSectionsMatchTheGoldenCase(string id)
    {
        var golden = ToteWallTestKit.Case(id);

        var braces = GeometryOf(golden).Braces;

        // Wall-mounted cases have no "braces" list, and no braces.
        var expected = golden.GetProperty("expected").TryGetProperty("braces", out var list)
            ? list.EnumerateArray().Select(b => (b.GetProperty("bays").GetInt32(), b.GetProperty("length").GetDecimal()))
            : [];
        Assert.Equal(expected, braces.Select(b => (b.Bays, b.Length)));
    }

    [Fact]
    public void ST01_Req7_BracesStartWhereTheLastOneEndedAndShareTheJoiningUpright()
    {
        // TW-GC-09: five bays braced 3 + 2: uprights 0-3 and 3-5.
        var braces = GeometryOf(ToteWallTestKit.Case("TW-GC-09")).Braces;

        Assert.Equal([(0, 3), (3, 2)], braces.Select(b => (b.FirstUpright, b.Bays)));
    }

    [Fact]
    public void ST01_Req7_TheBraceSpanIsTheSectionsWidthOuterFaceToOuterFace()
    {
        // Default 4 x 5: two 2-bay sections, each 2 x 22.5 + 1.5 = 46.5" across.
        var braces = GeometryOf(ToteWallTestKit.Case("TW-GC-01")).Braces;

        Assert.All(braces, b => Assert.Equal(46.5m, b.Span));
    }

    private static ToteWallGeometry GeometryOf(JsonElement golden)
    {
        var (inputs, reference) = ToteWallTestKit.Prepare(ToteWallTestKit.InputsOf(golden));
        return ToteWallGeometry.From(inputs, reference);
    }
}

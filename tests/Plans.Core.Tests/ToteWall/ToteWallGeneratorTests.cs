using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Plans.ToteWall;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;

namespace Plans.Core.Tests.ToteWall;

internal static class GoldenJson
{
    public static string Str(this JsonElement element, string property) => element.GetProperty(property).GetString()!;
}

/// <summary>
/// EP-Tote-Wall/ST-02: the tote wall's parts, hardware, steps and summary, checked against
/// golden-cases.json (loaded, never copied) and against the geometry the decisions describe.
/// </summary>
public class ToteWallGeneratorTests
{
    private const decimal T = 1.5m;
    private const decimal W = 3.5m;
    private const decimal Sixteenth = 0.0625m;
    private const double Tolerance = 1e-9;

    /// <summary>Every golden case that builds a rack, including the rim overhang one (TW-GC-19, ST-03).</summary>
    public static TheoryData<string> OkCases()
    {
        var data = new TheoryData<string>();
        foreach (var golden in ToteWallTestKit.Cases().Where(IsOk))
            data.Add(golden.Str("id"));
        return data;
    }

    public static TheoryData<string> OkCasesWithBraces()
    {
        var data = new TheoryData<string>();
        foreach (var golden in ToteWallTestKit.Cases().Where(IsOk).Where(c => Expected(c.Str("id")).TryGetProperty("braces", out _)))
            data.Add(golden.Str("id"));
        return data;
    }

    private static bool IsOk(JsonElement golden) => golden.GetProperty("expected").Str("outcome") == "ok";

    /// <summary>
    /// What a case expects of the rack. A case that says <c>sameOutputAs</c> (TW-GC-07) expects what
    /// that other case does; its own notices and validation are ST-01's to check.
    /// </summary>
    private static JsonElement Expected(string caseId)
    {
        var expected = ToteWallTestKit.Case(caseId).GetProperty("expected");
        return expected.TryGetProperty("sameOutputAs", out var other)
            ? ToteWallTestKit.Case(other.GetString()!).GetProperty("expected")
            : expected;
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST06_AC5_ExplodeOffsetsDoNotChangeTheExtent(string caseId)
    {
        var result = Build(caseId);
        var assembledParts = result.Parts.Select(part => part with { Explode = null }).ToArray();

        Assert.Equal((result with { Parts = assembledParts }).Extent, result.Extent);
    }

    // ---- ST-02.AC1 --------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST02_AC1_SummaryHasTheExpectedRailTopsAndOverallSize(string caseId)
    {
        var expected = Expected(caseId);
        var result = Build(caseId);

        Assert.Equal(expected.GetProperty("railTops").EnumerateArray().Select(v => v.GetDecimal()), RailTops(result));
        Assert.Equal(expected.GetProperty("overallWidth").GetDecimal(), Single(result, "overallWidth").Value);
        Assert.Equal(expected.GetProperty("overallHeight").GetDecimal(), Single(result, "overallHeight").Value);
        Assert.Equal(expected.GetProperty("overallDepth").GetDecimal(), Single(result, "overallDepth").Value);
        Assert.Equal(expected.GetProperty("toteCount").GetDecimal(), Single(result, "toteCount").Value);
    }

    [Fact]
    public void ST02_AC1_TheDefaultRackHasTheParts_TheVerifiedWhenListSays()
    {
        var result = Build("TW-GC-01");

        Assert.Equal(10, Count(result, "U-01"));
        Assert.All(result.Parts.Where(p => p.PartNumber == "U-01"), p => Assert.Equal(81.5m, p.Length));
        Assert.Equal(2, Count(result, "S-01"));
        Assert.Equal(2, Count(result, "S-02"));
        Assert.All(result.Parts.Where(p => p.PartNumber is "S-01" or "S-02"), p => Assert.Equal(91.5m, p.Length));
        Assert.Equal(40, Count(result, "R-01"));
        Assert.Equal(20, Count(result, "B-01"));
        Assert.Equal(2, Count(result, "X-01"));
        Assert.All(result.Parts.Where(p => p.PartNumber == "X-01"), p => Assert.Equal(93.75m, p.Length));
        Assert.Equal([15.875m, 31.875m, 47.875m, 63.875m, 79.875m], RailTops(result));
        Assert.Equal(8m, Single(result, "boardLength").Value);
    }

    [Fact]
    public void ST02_Req5_SummaryValuesHaveTheLabelsUnitsAndHeadlinesOfTWD19()
    {
        var summary = Build("TW-GC-01").Summary;

        Assert.Equal(
            [("overallWidth", "Wide", true, SummaryUnit.Inches), ("toteCount", "Totes", true, SummaryUnit.Count),
                ("overallHeight", "Tall", false, SummaryUnit.Inches), ("overallDepth", "Deep", false, SummaryUnit.Inches),
                ("boardLength", "Boards", false, SummaryUnit.Feet)],
            summary.OfType<SingleSummaryValue>().Select(v => (v.Key, v.Label, v.IsHeadline, v.Unit)));

        var table = Assert.Single(summary.OfType<TableSummaryValue>());
        Assert.Equal("railHeights", table.Key);
        Assert.Equal(["Row", "Rail top"], table.Columns);
        Assert.Equal(5, table.Rows.Count);
        Assert.Equal([1m, 2m, 3m, 4m, 5m], table.Rows.Select(r => Assert.IsType<NumberCell>(r[0]).Value));
        Assert.All(table.Rows, r => Assert.Equal(SummaryUnit.Inches, Assert.IsType<NumberCell>(r[1]).Unit));
    }

    // ---- ST-02.AC2 --------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST02_AC2_GroupingCutPartsByNumberGivesTheExpectedCutList(string caseId)
    {
        var expected = Expected(caseId);
        var result = Build(caseId);

        var actualCuts = result.Parts.Where(p => p.Role == PartRole.Cut)
            .GroupBy(p => p.PartNumber)
            .Select(g => (g.Key, g.First().Stock, g.Count(), g.First().Length, g.First().Width, g.First().Thickness))
            .OrderBy(x => x.Key, StringComparer.Ordinal);
        var expectedCuts = expected.GetProperty("cutList").EnumerateArray()
            .Select(c => (c.Str("partNumber"), c.Str("stock"), c.GetProperty("qty").GetInt32(),
                c.GetProperty("length").GetDecimal(), c.GetProperty("width").GetDecimal(), c.GetProperty("thickness").GetDecimal()))
            .OrderBy(x => x.Item1, StringComparer.Ordinal);
        Assert.Equal(expectedCuts, actualCuts);

        var actualReference = result.Parts.Where(p => p.Role == PartRole.Reference)
            .GroupBy(p => p.PartNumber).Select(g => (g.Key, g.First().Stock, g.Count()));
        var expectedReference = expected.GetProperty("reference").EnumerateArray()
            .Select(r => (r.Str("partNumber"), r.Str("stock"), r.GetProperty("qty").GetInt32()));
        Assert.Equal(expectedReference, actualReference);
    }

    // ---- ST-02.AC3 --------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST02_AC3_HardwareAndStepTitlesMatch(string caseId)
    {
        var expected = Expected(caseId);
        var result = Build(caseId);

        var expectedHardware = expected.GetProperty("hardware").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.GetInt32());
        Assert.Equal(expectedHardware.OrderBy(p => p.Key), result.Hardware.ToDictionary(h => h.Code, h => h.Quantity).OrderBy(p => p.Key));
        Assert.All(result.Hardware, h => Assert.Equal(HardwareUnit.Each, h.Unit));

        Assert.Equal(expected.GetProperty("steps").EnumerateArray().Select(s => s.GetString()), result.Steps.Select(s => s.Title));
    }

    [Fact]
    public void ST02_Req3_HardwareHasTheNamesOfTWD18_AndWallScrewsOnlyWhenWallMounted()
    {
        var freeStanding = Build("TW-GC-01").Hardware;
        Assert.Equal([("screw-3in", "3 in construction screws"), ("screw-2-5in", "2 1/2 in construction screws")],
            freeStanding.Select(h => (h.Code, h.Name)));

        var wall = Build("TW-GC-13").Hardware;
        Assert.Equal(
            [("screw-3in", "3 in construction screws"), ("screw-2-5in", "2 1/2 in construction screws"),
                ("wall-screw", "1/4 x 3 1/2 in structural screws")],
            wall.Select(h => (h.Code, h.Name)));
    }

    [Fact]
    public void ST02_Req4_EachStepListsItsPartNumbersAndHardware()
    {
        // CR-09 split TW-D16's four steps into fifteen: each part belongs to the finer step that installs it.
        var steps = Build("TW-GC-01").Steps;
        Assert.Equal(Enumerable.Range(1, 15), steps.Select(s => s.Number));
        Assert.Equal(
            [("", ""), ("", ""), ("", ""), ("", ""), ("", ""),
                ("S-01 S-02", ""), ("U-01", "screw-3in"), ("S-01 S-02 U-01", "screw-3in"), ("", ""),
                ("R-01", "screw-2-5in"), ("B-01", ""), ("R-01", "screw-2-5in"),
                ("X-01", "screw-3in"), ("", ""), ("B-01", "")],
            steps.Select(s => (string.Join(" ", s.PartNumbers), string.Join(" ", s.HardwareCodes))));

        var wallStep = Build("TW-GC-13").Steps.Single(s => s.TitleKey == "attach-to-wall");
        Assert.Equal("Attach the rack to the wall", wallStep.Title);
        Assert.Empty(wallStep.PartNumbers);
        Assert.Equal(["wall-screw"], wallStep.HardwareCodes);
    }

    // ---- ST-02.AC4 --------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST02_AC4_TheResultPassesThePlanResultChecker(string caseId)
    {
        // With the reference data, so every rule runs, sheet fit (CR-23) included.
        var configured = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(caseId)));
        Assert.Empty(PlanResultChecker.Check(NotNull(configured.Result), configured.Reference));
    }

    // ---- ST-02.AC5 --------------------------------------------------------------------------------

    [Fact]
    public void ST02_AC5_NoTwoCutPartsOverlapInVolume()
    {
        var cuts = Build("TW-GC-01").Parts.Where(p => p.Role == PartRole.Cut).ToList();
        Assert.Equal(56, cuts.Count);

        for (var i = 0; i < cuts.Count; i++)
            for (var j = i + 1; j < cuts.Count; j++)
                Assert.False(Overlap(cuts[i], cuts[j]), $"{cuts[i].Id} overlaps {cuts[j].Id}");
    }

    [Fact]
    public void ST02_AC5_NeighbouringBracesBoxesOverlapButTheirShapesDont()
    {
        var braces = Build("TW-GC-01").Parts.Where(p => p.PartNumber == "X-01").OrderBy(p => p.Id).ToList();

        Assert.True(BoxOverlap(braces[0], braces[1]), "the blanks' bounding boxes should overlap (the waste ends)");
        Assert.False(Overlap(braces[0], braces[1]), "the finished shapes must not");
    }

    [Fact]
    public void ST02_AC5_EachRailsTopIsItsRowsRailTop_AndItsSideIsFlushAgainstAnUpright()
    {
        var result = Build("TW-GC-01");
        var railTops = RailTops(result);
        var uprights = result.Parts.Where(p => p.PartNumber == "U-01").ToList();
        var rails = result.Parts.Where(p => p.PartNumber == "R-01").ToList();

        Assert.Equal(40, rails.Count);
        foreach (var rail in rails)
        {
            var row = int.Parse(rail.Id.Split('-')[2][1..]);
            Assert.Equal(railTops[row - 1], rail.Min.Y + rail.Size.Y);

            var isLeft = rail.Id.EndsWith("-L", StringComparison.Ordinal);
            var flush = uprights.Any(u =>
                (isLeft ? u.Min.X + u.Size.X == rail.Min.X : rail.Min.X + rail.Size.X == u.Min.X)
                && u.Min.Y <= rail.Min.Y && u.Min.Y + u.Size.Y >= rail.Min.Y + rail.Size.Y
                && u.Min.Z < rail.Min.Z + rail.Size.Z && rail.Min.Z < u.Min.Z + u.Size.Z);
            Assert.True(flush, $"{rail.Id} isn't flush against an upright's inside face");
        }
    }

    [Fact]
    public void ST02_AC5_EveryTotesLipLandsOnItsRailsWithPlayOnEachSideOfTheRim()
    {
        var result = Build("TW-GC-01");
        var railTops = RailTops(result);
        var uprights = result.Parts.Where(p => p.Id.EndsWith("-back", StringComparison.Ordinal) && p.PartNumber == "U-01")
            .OrderBy(p => p.Min.X).ToList();
        var totes = result.Parts.Where(p => p.PartNumber == "B-01").ToList();

        Assert.Equal(20, totes.Count);
        foreach (var tote in totes)
        {
            var parts = tote.Id.Split('-');   // tote-b{b}-r{n}
            var bay = int.Parse(parts[1][1..]);
            var row = int.Parse(parts[2][1..]);
            var lip = NotNull(tote.ContainerHints).LipHeight;

            Assert.Equal(railTops[row - 1], tote.Min.Y + lip);

            var leftUpright = uprights[bay - 1];
            var rightUpright = uprights[bay];
            Assert.Equal(0.375m, tote.Min.X - (leftUpright.Min.X + leftUpright.Size.X));
            Assert.Equal(0.375m, rightUpright.Min.X - (tote.Min.X + tote.Size.X));
        }
    }

    [Fact]
    public void ST02_AC5_TheBottomRowSitsAGapAboveTheBottomStringer_AndTheTopRowsLidsAGapBelowTheTopStringer()
    {
        var result = Build("TW-GC-01");
        var gap = 1.5m;
        var bottomStringerTop = result.Parts.Single(p => p.Id == "stringer-bottom-back").Min.Y + T;
        var topStringerBottom = result.Parts.Single(p => p.Id == "stringer-top-back").Min.Y;

        var bottomRow = result.Parts.Where(p => p.Id.EndsWith("-r1", StringComparison.Ordinal) && p.PartNumber == "B-01");
        var topRow = result.Parts.Where(p => p.Id.EndsWith("-r5", StringComparison.Ordinal) && p.PartNumber == "B-01");
        Assert.All(bottomRow, tote => Assert.Equal(bottomStringerTop + gap, tote.Min.Y));
        Assert.All(topRow, tote => Assert.Equal(topStringerBottom - gap, tote.Min.Y + tote.Size.Y));
    }

    [Fact]
    public void ST02_AC5_EachBraceRunsFromTheFloorOfItsSectionsLeftToTheTopOfItsRight_BehindEverythingElse()
    {
        var result = Build("TW-GC-01");
        var backUprights = result.Parts.Where(p => p.Id.EndsWith("-back", StringComparison.Ordinal) && p.PartNumber == "U-01")
            .OrderBy(p => p.Min.X).ToList();
        var topStringerBottom = result.Parts.Single(p => p.Id == "stringer-top-back").Min.Y;
        var braces = result.Parts.Where(p => p.PartNumber == "X-01").OrderBy(p => p.Id).ToList();
        var others = result.Parts.Where(p => p.PartNumber != "X-01");

        Assert.Equal(2, braces.Count);
        var sections = new[] { (First: 0, Last: 2), (First: 2, Last: 4) };
        for (var s = 0; s < braces.Count; s++)
        {
            var brace = braces[s];
            var outline = Outline(brace);
            var leftFace = (double)backUprights[sections[s].First].Min.X;
            var rightFace = (double)(backUprights[sections[s].Last].Min.X + T);

            // Lowest point: on top of the bottom stringer, at the section's left outer face.
            var lowest = outline.MinBy(p => p.Y);
            Assert.Equal((double)T, lowest.Y, Tolerance);
            Assert.Equal(leftFace, lowest.X, 1.0 / 16);

            // Highest point: within 1/16 below the top stringer, at the right outer face.
            var highest = outline.MaxBy(p => p.Y);
            Assert.InRange((double)topStringerBottom - highest.Y, 0, 1.0 / 16);
            Assert.Equal(rightFace, highest.X, 1.0 / 16);

            // Both ends plumb within 1/16: the end's two corners have the same X.
            var leftEnd = outline.Where(p => p.X < leftFace + 1).ToList();
            var rightEnd = outline.Where(p => p.X > rightFace - 1).ToList();
            Assert.Equal(2, leftEnd.Count);
            Assert.Equal(2, rightEnd.Count);
            Assert.InRange(Math.Abs(leftEnd[0].X - leftEnd[1].X), 0, 1.0 / 16);
            Assert.InRange(Math.Abs(rightEnd[0].X - rightEnd[1].X), 0, 1.0 / 16);

            // Wholly in Z 0 … T, behind every other part.
            Assert.Equal(0m, brace.Min.Z);
            Assert.Equal(T, brace.Min.Z + brace.Size.Z);
            Assert.All(others, other => Assert.True(other.Min.Z >= T, $"{other.Id} reaches behind the brace"));
        }
    }

    // ---- ST-02.AC6 --------------------------------------------------------------------------------

    [Fact]
    public void ST02_AC6_IdsFor5x5ContainEveryIdFor4x4()
    {
        var four = Ids(Build(Raw(("bays", "4"), ("rows", "4"))));
        var five = Ids(Build(Raw(("bays", "5"), ("rows", "5"))));

        Assert.Empty(four.Except(five));
        Assert.True(five.Count > four.Count);
    }

    [Fact]
    public void ST02_Req2_IdsAreUniqueAndFollowTWD21()
    {
        var ids = Build("TW-GC-01").Parts.Select(p => p.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Contains("stringer-bottom-back", ids);
        Assert.Contains("stringer-top-front", ids);
        Assert.Contains("upright-0-back", ids);
        Assert.Contains("upright-4-front", ids);
        Assert.Contains("rail-b1-r1-L", ids);
        Assert.Contains("rail-b4-r5-R", ids);
        Assert.Contains("tote-b4-r5", ids);
        Assert.Contains("brace-2", ids);
    }

    // ---- ST-02.AC7 --------------------------------------------------------------------------------

    [Fact]
    public void ST02_AC7_TheSnappedGapCaseGivesTheSameOutputAsTheDefault()
    {
        Assert.Equal(Describe(Build("TW-GC-01")), Describe(Build("TW-GC-07")));
    }

    // ---- ST-02.AC8 --------------------------------------------------------------------------------

    [Fact]
    public void ST02_AC8_NoTableSawOnlyChangesTheRailHeightPartNumberAndStepTitle()
    {
        var baseline = Build("TW-GC-01");
        var noSaw = Build("TW-GC-11");

        Assert.Equal(Ids(baseline), Ids(noSaw));
        Assert.Equal(RailTops(baseline), RailTops(noSaw));

        var baselineById = baseline.Parts.ToDictionary(p => p.Id);
        foreach (var part in noSaw.Parts)
        {
            var before = baselineById[part.Id];
            if (part.PartNumber == "R-02")
            {
                Assert.Equal("R-01", before.PartNumber);
                Assert.Equal(3.5m, part.Width);
                Assert.Equal((before.Min.X, before.Min.Z), (part.Min.X, part.Min.Z));
                Assert.Equal(before.Min.Y + before.Width, part.Min.Y + part.Width);   // same rail top
                Assert.Equal(Describe(before with { PartNumber = "R-02", Width = 3.5m, Min = part.Min, Step = part.Step }), Describe(part));
            }
            else
            {
                // The step number moves down one: the rip step is gone (CR-09 AC4).
                Assert.Equal(Describe(before with { Step = part.Step }), Describe(part));
            }
        }

        // Only the "Rip the rail stock" step goes (CR-09 AC4); the first rails are the whole boards.
        Assert.Equal(baseline.Steps.Where(s => s.TitleKey != "rip-rails").Select(s => s.Title), noSaw.Steps.Select(s => s.Title));
        Assert.Equal(["R-02"], noSaw.Steps.Single(s => s.TitleKey == "fit-first-rails").PartNumbers);
        Assert.Equal(baseline.Hardware, noSaw.Hardware);
    }

    [Fact]
    public void ST02_AC8_UntreatedBottomOnlyChangesTheBottomStringersStockNumberAndLook()
    {
        var baseline = Build("TW-GC-01");
        var untreated = Build("TW-GC-12");

        Assert.Equal(Ids(baseline), Ids(untreated));
        var baselineById = baseline.Parts.ToDictionary(p => p.Id);
        foreach (var part in untreated.Parts)
        {
            var before = baselineById[part.Id];
            if (part.Id.StartsWith("stringer-bottom", StringComparison.Ordinal))
            {
                Assert.Equal(("2x4-treated", "S-02", Appearance.LumberTreated), (before.Stock, before.PartNumber, before.Appearance));
                Assert.Equal(("2x4", "S-01", Appearance.Lumber), (part.Stock, part.PartNumber, part.Appearance));
                Assert.Equal(
                    Describe(before with { Stock = "2x4", PartNumber = "S-01", Appearance = Appearance.Lumber }),
                    Describe(part));
            }
            else
            {
                Assert.Equal(Describe(before), Describe(part));
            }
        }

        Assert.Equal(baseline.Hardware, untreated.Hardware);
        Assert.Equal(baseline.Steps.Select(s => s.Title), untreated.Steps.Select(s => s.Title));
    }

    // ---- ST-02.AC9 --------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(OkCasesWithBraces))]
    public void ST02_AC9_EachBracesIdNumberBaysLengthEndCutAndAngleMatch(string caseId)
    {
        var expected = Expected(caseId).GetProperty("braces").EnumerateArray().ToList();
        var result = Build(caseId);
        var braces = result.Parts.Where(p => p.Id.StartsWith("brace-", StringComparison.Ordinal)).OrderBy(p => p.Id).ToList();
        var pitch = Pitch(result);

        Assert.Equal(expected.Count, braces.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            var (golden, brace) = (expected[i], braces[i]);
            Assert.Equal(golden.Str("id"), brace.Id);
            Assert.Equal(golden.Str("partNumber"), brace.PartNumber);
            Assert.Equal(golden.GetProperty("length").GetDecimal(), brace.Length);

            var endCut = golden.GetProperty("endCut").GetDecimal();
            Assert.Equal(
                [(ClipCorner.UMinVMax, endCut, W), (ClipCorner.UMaxVMin, endCut, W)],
                brace.Cuts.Cast<Clip>().Select(c => (c.Corner, c.DU, c.DV)).OrderBy(c => c.Corner));

            var outline = Outline(brace);
            var span = outline.Max(p => p.X) - outline.Min(p => p.X);
            Assert.Equal(golden.GetProperty("bays").GetInt32(), (int)Math.Round((span - (double)T) / (double)pitch));

            var rotation = NotNull(brace.Rotation);
            var degrees = Math.Atan((double)(rotation.Rise / rotation.Run)) * 180 / Math.PI;
            Assert.InRange(Math.Abs(degrees - golden.GetProperty("angleDegrees").GetDouble()), 0, 0.05);
        }
    }

    // ---- ST-02.AC10 -------------------------------------------------------------------------------

    [Fact]
    public void ST02_AC10_WallMountedHasNoBracesAndEveryOtherPartIsTheFreeStandingOneMovedBack()
    {
        var freeStanding = Build("TW-GC-01");
        var wall = Build("TW-GC-13");

        Assert.DoesNotContain(wall.Parts, p => p.PartNumber.StartsWith('X'));
        Assert.DoesNotContain(wall.Parts, p => p.Id.StartsWith("brace-", StringComparison.Ordinal));

        var expected = freeStanding.Parts.Where(p => !p.Id.StartsWith("brace-", StringComparison.Ordinal))
            .Select(p => Describe(p with { Min = p.Min with { Z = p.Min.Z - T } }));
        Assert.Equal(expected, wall.Parts.Select(Describe));
    }

    [Fact]
    public void ST02_AC10_WallMountedBuildsTheWallStepAndCountsStuds()
    {
        var expected = Expected("TW-GC-13");
        var wall = Build("TW-GC-13");

        Assert.Equal("Attach the rack to the wall", wall.Steps.Single(s => s.Number == 13).Title);
        Assert.Empty(wall.Steps.Single(s => s.Number == 13).PartNumbers);
        // floor(overallWidth / 16) + 1 studs, and no brace space behind the frames (TW-D4, TW-D25).
        Assert.Equal(expected.GetProperty("hardware").GetProperty("wall-screw").GetInt32(),
            wall.Hardware.Single(h => h.Code == "wall-screw").Quantity);
        Assert.Equal(expected.GetProperty("overallDepth").GetDecimal(), Single(wall, "overallDepth").Value);
    }

    // ---- ST-02.AC11 -------------------------------------------------------------------------------

    [Theory]
    [InlineData("TW-GC-01", new[] { 2, 2 }, 8)]
    [InlineData("TW-GC-17", new[] { 3, 2 }, 10)]
    [InlineData("TW-GC-05", new[] { 4, 4 }, 16)]
    [InlineData("TW-GC-15", new[] { 2, 2 }, 12)]
    public void ST02_AC11_BraceSectionsFollowTWD24(string caseId, int[] bays, int boardFeet)
    {
        var expected = Expected(caseId).GetProperty("braces").EnumerateArray()
            .Select(b => b.GetProperty("bays").GetInt32());
        Assert.Equal(bays, expected);   // the case is what the story says it is
        Assert.Equal(boardFeet, Expected(caseId).GetProperty("boardLengthFeet").GetInt32());

        var result = Build(caseId);
        var pitch = Pitch(result);
        var actual = result.Parts.Where(p => p.Id.StartsWith("brace-", StringComparison.Ordinal)).OrderBy(p => p.Id)
            .Select(b => { var o = Outline(b); return (int)Math.Round((o.Max(p => p.X) - o.Min(p => p.X) - (double)T) / (double)pitch); });
        Assert.Equal(bays, actual);
        Assert.Equal(boardFeet, Single(result, "boardLength").Value);
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST02_AC11_BoardLengthIsTheSameWithAndWithoutTheBraces(string caseId)
    {
        var result = Build(caseId);
        var withoutBraces = result.Parts.Where(p => p.Role == PartRole.Cut && !p.Id.StartsWith("brace-", StringComparison.Ordinal))
            .Max(p => p.Length);
        var shortestBoard = InMemoryReferenceDataProvider.TwoByFour.LengthsAvailable.Order()
            .First(length => length >= withoutBraces) / 12;

        Assert.Equal(shortestBoard, Single(result, "boardLength").Value);
    }

    // ---- ST-02.AC12 -------------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST02_AC12_TheBoardLengthSummaryMatchesTheGoldenCase(string caseId)
    {
        var expected = Expected(caseId).GetProperty("boardLengthFeet").GetDecimal();

        Assert.Equal(expected, Single(Build(caseId), "boardLength").Value);
    }

    // ---- Req 6 and the checker's identity rule ----------------------------------------------------

    [Fact]
    public void ST02_Req6_PartsComeGroupedByStepThenById_AndTheSameInputsGiveTheSameResult()
    {
        var result = Build("TW-GC-01");

        Assert.Equal(
            result.Parts.OrderBy(p => p.Step).ThenBy(p => p.Id, StringComparer.Ordinal).Select(p => p.Id),
            result.Parts.Select(p => p.Id));
        Assert.Equal(Describe(result), Describe(Build("TW-GC-01")));
    }

    [Fact]
    public void ST02_Req2_PartsHaveTheStepsAndDisplayHintsOfCR09AndTWD20()
    {
        var parts = Build("TW-GC-01").Parts.GroupBy(p => p.Id.Split('-')[0]).ToDictionary(g => g.Key, g => g.First());

        Assert.Equal((6, Appearance.LumberTreated, AssembleStyle.SlideIn), Hints(Build("TW-GC-01").Parts.First(p => p.PartNumber == "S-02")));
        Assert.Equal((6, Appearance.Lumber, AssembleStyle.Drop), Hints(Build("TW-GC-01").Parts.First(p => p.Id == "stringer-top-back")));
        Assert.Equal((7, Appearance.Lumber, AssembleStyle.Grow), Hints(parts["upright"]));
        Assert.Equal((10, Appearance.Lumber, AssembleStyle.Drop), Hints(parts["rail"]));
        Assert.Equal((13, Appearance.Lumber, AssembleStyle.Drop), Hints(parts["brace"]));
        Assert.Equal((11, Appearance.Container, AssembleStyle.SlideIn), Hints(parts["tote"]));

        var tote = parts["tote"];
        Assert.Equal(PartRole.Reference, tote.Role);
        Assert.Equal("greenmade-27", tote.Stock);
        Assert.Equal(new ContainerHints(12.875m, 1.25m, 1m, 1.25m), tote.ContainerHints);

        static (int?, Appearance, AssembleStyle) Hints(Part p) => (p.Step, p.Appearance, p.Assemble);
    }

    [Fact]
    public void ST02_Req2_ACustomToteIsAReferencePartWithTheCustomStock()
    {
        var result = Build("TW-GC-06");

        var tote = result.Parts.First(p => p.PartNumber == "B-01");
        Assert.Equal(("custom", PartRole.Reference), (tote.Stock, tote.Role));
        Assert.Equal((28.5m, 19.625m, 15.25m), (tote.Length, tote.Width, tote.Thickness));
        Assert.Equal(13.25m, NotNull(tote.ContainerHints).LipHeight);
    }

    [Fact]
    public void ST02_Req2_BoardsThatCoincideBecauseOfACustomToteShareOnePartNumber()
    {
        // A 1-bay rack of a 24 in deep tote is 24 in wide, so a whole 2x4 rail is the same board as a
        // top stringer: identical cuts must share a number (PE-D7), which the checker enforces.
        var result = Build(Raw(
            ("tote", "custom"), ("customRimWidth", "20.25"), ("customDepth", "24"), ("customHeight", "14.5"),
            ("customLipHeight", "12.875"), ("bays", "1"), ("rows", "1"), ("ripRails", "false")));

        Assert.Empty(PlanResultChecker.Check(result));
        Assert.DoesNotContain(result.Parts, p => p.PartNumber == "R-02");
        Assert.All(result.Parts.Where(p => p.Id.StartsWith("rail-", StringComparison.Ordinal)), r => Assert.Equal("S-01", r.PartNumber));
        Assert.Contains("S-01", result.Steps.Single(s => s.TitleKey == "fit-first-rails").PartNumbers);

        // CR27_AC2: one note for the shared cut must explain both jobs.
        var shared = result.Parts.First(p => p.PartNumber == "S-01").Letter!;
        var note = Assert.Single(result.Assembly, n => n.Letters.Contains(shared));
        Assert.Contains("stringer", note.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("rail", note.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(result.Parts.First(p => p.PartNumber == "S-02").Letter!, note.Letters);
    }

    // ---- through the engine -----------------------------------------------------------------------

    [Fact]
    public void ST02_ConfiguringThroughTheEngineReturnsTheFullResult()
    {
        var golden = ToteWallTestKit.Case("TW-GC-01");
        var configured = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(golden));

        Assert.Equal(ConfigureOutcome.Ok, configured.Outcome);
        var result = NotNull(configured.Result);
        Assert.Equal(56 + 20, result.Parts.Count);
        Assert.Equal(["REACH_HIGH"], configured.Validation.Select(m => m.Code));

        var extent = result.Extent;
        Assert.NotNull(extent);
        // The braces' end cuts are rounded to 1/16", so their plumb ends can stick out a hair (~0.005") past the
        // frame; EP-Plan-Engine CR-12 is where the rack's own size check absorbs that.
        Assert.InRange(extent.Value.Size.X, 91.5m, 91.5m + Sixteenth);
        Assert.Equal((84.5m, 31.5m), (extent.Value.Size.Y, extent.Value.Size.Z));
    }

    // ---- EP-Tote-Wall/ST-05 ------------------------------------------------------------------------

    /// <summary>Each showcase build and the golden case it is (TW-D30).</summary>
    public static TheoryData<string, string> ShowcaseCases() => new()
    {
        { "Default", "TW-GC-01" }, { "Three by four", "TW-GC-03" }, { "Five wide", "TW-GC-17" }, { "On the wall", "TW-GC-13" },
    };

    [Theory]
    [MemberData(nameof(ShowcaseCases))]
    public void ST05_AC2_EachShowcaseBuildConfiguresToItsGoldenCase(string name, string caseId)
    {
        // The golden case's own build is held to golden-cases.json by the ST-02 tests above,
        // so a preset that builds exactly the same rack matches its golden case.
        var preset = new ToteWallV1().Showcase.Single(p => p.Name == name);
        Assert.Equal(Describe(Build(caseId)), Describe(Build(preset.Inputs)));
    }

    [Theory]
    [InlineData("TW-GC-01", "Greenmade 27 gal tote")]
    [InlineData("TW-GC-06", "Custom tote")]
    public void ST05_AC3_EveryToteIsNamedAfterItsTote(string caseId, string toteName)
    {
        var totes = Build(caseId).Parts.Where(p => p.Appearance == Appearance.Container).ToList();
        Assert.NotEmpty(totes);
        Assert.All(totes, t => Assert.Equal(toteName, t.Name));
    }

    // ---- helpers ----------------------------------------------------------------------------------

    private static PlanResult Build(string caseId) => Build(ToteWallTestKit.InputsOf(ToteWallTestKit.Case(caseId)));

    private static PlanResult Build(IReadOnlyDictionary<string, string> raw)
    {
        var configured = ToteWallTestKit.Configure(raw);
        Assert.Equal(ConfigureOutcome.Ok, configured.Outcome);
        return NotNull(configured.Result);
    }

    private static IReadOnlyDictionary<string, string> Raw(params (string Key, string Value)[] overrides) =>
        new Dictionary<string, string> { ["gap"] = "1.5", ["tote"] = "greenmade-27" }
            .Concat(overrides.Select(o => KeyValuePair.Create(o.Key, o.Value)))
            .GroupBy(p => p.Key).ToDictionary(g => g.Key, g => g.Last().Value);

    private static SingleSummaryValue Single(PlanResult result, string key) =>
        Assert.IsType<SingleSummaryValue>(result.Summary.Single(s => s.Key == key));

    /// <summary>Asserts the value isn't null and returns it (this xUnit's <c>Assert.NotNull</c> returns nothing).</summary>
    private static T NotNull<T>(T? value) where T : class
    {
        Assert.NotNull(value);
        return value;
    }

    private static int Count(PlanResult result, string partNumber) => result.Parts.Count(p => p.PartNumber == partNumber);

    private static IReadOnlyList<decimal> RailTops(PlanResult result) =>
        Assert.IsType<TableSummaryValue>(result.Summary.Single(s => s.Key == "railHeights")).Rows
            .Select(row => Assert.IsType<NumberCell>(row[1]).Value).ToList();

    private static HashSet<string> Ids(PlanResult result) => result.Parts.Select(p => p.Id).ToHashSet(StringComparer.Ordinal);

    /// <summary>The bay pitch, from two neighbouring back uprights.</summary>
    private static decimal Pitch(PlanResult result)
    {
        var uprights = result.Parts.Where(p => p.Id.EndsWith("-back", StringComparison.Ordinal) && p.PartNumber == "U-01")
            .OrderBy(p => p.Min.X).ToList();
        return uprights[1].Min.X - uprights[0].Min.X;
    }

    // ---- comparing results ------------------------------------------------------------------------

    private static string Describe(PlanResult result) =>
        string.Join("\n", result.Parts.Select(Describe))
        + "\n" + string.Join("\n", result.Hardware)
        + "\n" + string.Join("\n", result.Steps.Select(DescribeStep))
        + "\n" + string.Join("\n", result.Summary.Select(DescribeSummary));

    /// <summary>A decimal without trailing zeros, so 1.5 − 1.5 = 0.0 reads the same as 0 (the scale isn't part of the value).</summary>
    private static string F(decimal value) => value.ToString("0.############################", System.Globalization.CultureInfo.InvariantCulture);

    private static string Describe(Part p) =>
        $"{p.Id}|{p.PartNumber}|{p.Name}|{p.Role}|{p.Stock}|{F(p.Length)}|{F(p.Width)}|{F(p.Thickness)}|"
        + $"{F(p.Min.X)},{F(p.Min.Y)},{F(p.Min.Z)}|{p.Orientation.X},{p.Orientation.Y},{p.Orientation.Z}|"
        + $"{(p.Rotation is { } r ? $"{F(r.Run)}/{F(r.Rise)}" : "")}|"
        + $"{string.Join(";", p.Cuts.OfType<Clip>().Select(c => $"{c.Corner}:{F(c.DU)},{F(c.DV)}"))}|"
        + $"{p.Appearance}|{p.Assemble}|{p.Step}|{p.Group}|"
        + $"{(p.ContainerHints is { } h ? $"{F(h.LipHeight)},{F(h.Rim)},{F(h.BottomInsetX)},{F(h.BottomInsetZ)}" : "")}";

    private static string DescribeStep(AssemblyStep s) =>
        $"{s.Number}|{s.TitleKey}|{s.Title}|{string.Join(",", s.PartNumbers)}|{string.Join(",", s.HardwareCodes)}";

    private static string DescribeSummary(SummaryValue v) => v switch
    {
        TableSummaryValue t => $"{t.Key}|{t.Label}|{string.Join(",", t.Columns)}|"
            + string.Join(";", t.Rows.Select(r => string.Join(",", r.Cast<NumberCell>().Select(c => $"{F(c.Value)} {c.Unit}")))),
        SingleSummaryValue s => $"{s.Key}|{s.Label}|{s.IsHeadline}|{F(s.Value)} {s.Unit}",
        _ => v.ToString()!,
    };

    // ---- overlap (finished shapes) ----------------------------------------------------------------

    private readonly record struct Pt(double X, double Y);

    private static bool Overlap(Part a, Part b)
    {
        if (a.Rotation is null && b.Rotation is null)
            return BoxOverlap(a, b);

        // A turned part lies in the XY plane (thickness along Z): compare Z ranges, then its real outline.
        if (!Positive(Math.Min((double)(a.Min.Z + a.Size.Z), (double)(b.Min.Z + b.Size.Z)) - Math.Max((double)a.Min.Z, (double)b.Min.Z)))
            return false;

        return ConvexOverlap(Outline(a), Outline(b));
    }

    private static bool BoxOverlap(Part a, Part b) =>
        Positive(Math.Min((double)(a.Min.X + a.Size.X), (double)(b.Min.X + b.Size.X)) - Math.Max((double)a.Min.X, (double)b.Min.X))
        && Positive(Math.Min((double)(a.Min.Y + a.Size.Y), (double)(b.Min.Y + b.Size.Y)) - Math.Max((double)a.Min.Y, (double)b.Min.Y))
        && Positive(Math.Min((double)(a.Min.Z + a.Size.Z), (double)(b.Min.Z + b.Size.Z)) - Math.Max((double)a.Min.Z, (double)b.Min.Z));

    private static bool Positive(double overlap) => overlap > Tolerance;

    /// <summary>A part's finished outline in the XY plane: a box, or a turned blank with its clipped corners.</summary>
    private static List<Pt> Outline(Part part)
    {
        if (part.Rotation is not { } rotation)
        {
            var (min, size) = (part.Min, part.Size);
            return
            [
                new((double)min.X, (double)min.Y), new((double)(min.X + size.X), (double)min.Y),
                new((double)(min.X + size.X), (double)(min.Y + size.Y)), new((double)min.X, (double)(min.Y + size.Y)),
            ];
        }

        // The brace's blank face is (X, Y) = (length, width). Its two clips are full-width end cuts, so the
        // finished outline is a parallelogram: (0,0), (L − DU, 0), (L, W), (DU, W) in the blank's own frame,
        // turned about the blank's centre (Min + Size / 2).
        var length = (double)part.Length;
        var width = (double)part.Width;
        var endCut = (double)part.Cuts.OfType<Clip>().First().DU;
        var h = Math.Sqrt((double)(rotation.Run * rotation.Run + rotation.Rise * rotation.Rise));
        var (cos, sin) = ((double)rotation.Run / h, (double)rotation.Rise / h);
        var centre = new Pt((double)part.Min.X + (double)part.Size.X / 2, (double)part.Min.Y + (double)part.Size.Y / 2);

        return new List<(double U, double V)> { (0, 0), (length - endCut, 0), (length, width), (endCut, width) }
            .Select(c =>
            {
                var (du, dv) = (c.U - length / 2, c.V - width / 2);
                return new Pt(centre.X + du * cos - dv * sin, centre.Y + du * sin + dv * cos);
            })
            .ToList();
    }

    /// <summary>Separating-axis test for two convex shapes; touching edges don't count as overlap.</summary>
    private static bool ConvexOverlap(IReadOnlyList<Pt> a, IReadOnlyList<Pt> b)
    {
        foreach (var shape in new[] { a, b })
        {
            for (var i = 0; i < shape.Count; i++)
            {
                var (p, q) = (shape[i], shape[(i + 1) % shape.Count]);
                var axis = new Pt(-(q.Y - p.Y), q.X - p.X);
                var length = Math.Sqrt(axis.X * axis.X + axis.Y * axis.Y);
                var (aMin, aMax) = Project(a, axis, length);
                var (bMin, bMax) = Project(b, axis, length);
                if (Math.Min(aMax, bMax) - Math.Max(aMin, bMin) <= Tolerance)
                    return false;
            }
        }

        return true;
    }

    private static (double Min, double Max) Project(IReadOnlyList<Pt> shape, Pt axis, double length)
    {
        var values = shape.Select(p => (p.X * axis.X + p.Y * axis.Y) / length).ToList();
        return (values.Min(), values.Max());
    }
}

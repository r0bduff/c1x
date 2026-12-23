using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.ColdFrame;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using static Plans.Core.Tests.ColdFrame.ColdFrameTestKit;

namespace Plans.Core.Tests.ColdFrame;

/// <summary>EP-Cold-Frame/ST-01. AC1 is in <c>ColdFrameApiTests</c> and AC14 in <c>ColdFrameStockTests</c>.</summary>
public class ColdFrameTests
{
    public static TheoryData<string> Cases => [.. CaseIds()];

    public static TheoryData<string> BuildableCases =>
        [.. CaseIds().Where(id => Expected(id).GetProperty("outcome").GetString() == "ok")];

    private static PlanResult Result(string id) => Configured(id).Result!;

    private static IReadOnlyList<Part> Parts(string id) => Result(id).Parts;

    private static decimal Number(JsonElement element, string name) => element.GetProperty(name).GetDecimal();

    private static string Text(JsonElement element, string name) => element.GetProperty(name).GetString()!;

    private static void Near(decimal expected, decimal actual, decimal tolerance = 0.001m) =>
        Assert.InRange(actual, expected - tolerance, expected + tolerance);

    // ---- turned parts, seen from the side -------------------------------------------------------

    /// <summary>A point in the side view: height and distance out from the back.</summary>
    private readonly record struct Point(double Y, double Z);

    /// <summary>The slope in radians, from the open angle (FR-D10: −(60 + s) degrees).</summary>
    private static double SlopeRadians(PlanResult result) => (-(double)result.Pivots[0].OpenAngle - 60) * Math.PI / 180;

    private static double Turned(Part part) =>
        part.Rotation is { } r ? Math.Atan2((double)r.Rise, (double)r.Run) : 0;

    /// <summary>Points round the part's side outline, turned front end down by its rotation (every turn here is about X).</summary>
    private static IEnumerable<Point> Outline(Part part)
    {
        double Blank(PartDimension d) => (double)part.DimensionValue(d);
        var (dy, dz) = (Blank(part.Orientation.Y), Blank(part.Orientation.Z));
        var centreY = (double)(part.Min.Y + part.Size.Y / 2);
        var centreZ = (double)(part.Min.Z + part.Size.Z / 2);
        var (sin, cos) = Math.SinCos(Turned(part));

        Point At(double y, double z) => new(centreY + y * cos - z * sin, centreZ + y * sin + z * cos);

        for (var i = 0; i <= 200; i++)
        {
            var f = i / 200.0 - 0.5;
            yield return At(-dy / 2, f * dz);
            yield return At(dy / 2, f * dz);
            yield return At(f * dy, -dz / 2);
            yield return At(f * dy, dz / 2);
        }
    }

    // ---- inputs ---------------------------------------------------------------------------------

    [Fact]
    public void ST01_AC2_TheSchemaIsFrD12sAndPassesItsSelfCheck()
    {
        var schema = new ColdFrameV1().Schema;

        Assert.Empty(schema.Check());
        Assert.Equal(
            [
                "lids|Size|Lids|1|3|1|2|Each lid adds 4 ft of length: 4, 8 or 12 ft.",
                "panel|Size|Roof panels|6=6 ft panels,8=8 ft panels|8|Each panel is cut in half to cover one lid. 8 ft panels make a deeper bed.",
                "rise|Slope|Back height|1|3|1|2|Boards the back stands above the front. More boards make a steeper lid.",
            ],
            schema.Inputs.Select(input => input switch
            {
                NumberInput { Unit: NumberUnit.Count } n =>
                    $"{n.Key}|{n.Group}|{n.Label}|{n.Min:0}|{n.Max:0}|{n.Step:0}|{n.Default:0}|{n.Help}",
                ChoiceInput c =>
                    $"{c.Key}|{c.Group}|{c.Label}|{string.Join(",", c.Options.Select(o => $"{o.Value}={o.Label}"))}|{c.Default}|{c.Help}",
                _ => input.Key,
            }));
    }

    // ---- golden cases ---------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Cases))]
    public void ST01_AC3_OutcomeAndValidationMatchTheGoldenCase(string id)
    {
        var expected = Expected(id);
        var result = Configured(id);

        Assert.Equal(expected.GetProperty("outcome").GetString(), result.Outcome == ConfigureOutcome.Ok ? "ok" : "blocked");
        Assert.Equal(
            expected.GetProperty("validation").EnumerateArray()
                .Select(v => (Text(v, "severity"), Text(v, "code"), Text(v, "inputKey"), Text(v, "message"))),
            result.Validation.Select(v => (v.Severity.ToString().ToLowerInvariant(), v.Code, v.InputKey!, v.Message)));
        Assert.Equal(result.Outcome == ConfigureOutcome.Ok, result.Result is not null);
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC4_TheCutListMatchesTheGoldenCase(string id)
    {
        var expected = Expected(id).GetProperty("cutList").EnumerateArray().ToList();
        var groups = Parts(id).Where(p => p.Role == PartRole.Cut).GroupBy(p => p.PartNumber)
            .OrderBy(g => g.First().Letter, StringComparer.Ordinal).ToList();

        Assert.Equal(expected.Select(row => Text(row, "partNumber")), groups.Select(g => g.Key));
        foreach (var (row, group) in expected.Zip(groups))
        {
            Assert.Equal(row.GetProperty("qty").GetInt32(), group.Count());
            foreach (var part in group)
            {
                Assert.Equal((Text(row, "letter"), Text(row, "name"), Text(row, "stock")), (part.Letter, part.Name, part.Stock));
                Near(Number(row, "length"), part.Length);
                Near(Number(row, "width"), part.Width);
                Near(Number(row, "thickness"), part.Thickness);
            }
        }
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC5_SideBoardOutlinesAndCutNotesMatchTheGoldenCase(string id)
    {
        var parts = Parts(id);
        foreach (var row in Expected(id).GetProperty("cutList").EnumerateArray())
        {
            var note = row.TryGetProperty("cutNote", out var text) ? text.GetString() : null;
            foreach (var part in parts.Where(p => p.PartNumber == Text(row, "partNumber")))
            {
                Assert.Equal(note, CutNotes.For(part));
                if (!row.TryGetProperty("outline", out var outline))
                    continue;

                // The side's face is (u up, v along); the golden outline is (along, up).
                var clip = Assert.IsType<Clip>(Assert.Single(part.Cuts));
                Assert.Equal((ClipCorner.UMaxVMax, part.Width), (clip.Corner, clip.DU));
                var finished = new[] { (0m, 0m), (part.Length, 0m), (part.Length - clip.DV, part.Width), (0m, part.Width) }
                    .Distinct().ToList();

                var expected = outline.EnumerateArray().Select(p => (p[0].GetDecimal(), p[1].GetDecimal())).ToList();
                Assert.Equal(expected.Count, finished.Count);
                foreach (var ((u, v), (along, up)) in expected.Zip(finished))
                {
                    Near(u, along);
                    Near(v, up);
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC6_TheChecksMatchTheGoldenCase(string id)
    {
        var checks = Expected(id).GetProperty("checks");
        var result = Result(id);
        var parts = result.Parts;
        var bedTop = Number(Expected(id).GetProperty("summary"), "bedDepth");

        var back = parts.Where(p => p.Id.StartsWith("back-") && p.Id.EndsWith("-1")).ToList();
        Assert.Equal(checks.GetProperty("backCourses").GetInt32(), back.Count);
        Assert.Equal(checks.GetProperty("frontCourses").GetInt32(),
            parts.Count(p => p.Id.StartsWith("front-") && p.Id.EndsWith("-1")));
        Assert.Equal(checks.GetProperty("bedCourses").GetInt32(), back.Count(p => p.Min.Y + p.Width <= bedTop));

        var rail = parts.Single(p => p.Id == "lid-1-rail-front");
        Near(Number(checks, "slopeRadians"), (decimal)Turned(rail));
        Near(Number(checks, "hingeY"), result.Pivots[0].Origin.Y);
        Near(Number(checks, "lidLength"), parts.First(p => p.PartNumber == "G-01").Length);
        Near(Number(checks, "lidOpenAngle"), result.Pivots[0].OpenAngle);

        var frontWall = (double)Number(Expected(id).GetProperty("summary"), "overallDepth");
        var edge = checks.GetProperty("lidFrontBottomEdge");
        var lowest = Outline(rail).MinBy(p => p.Y);
        Near(Number(checks, "dripAlongSlope"), (decimal)((lowest.Z - frontWall) / Math.Cos(Turned(rail))));
        Near(Number(edge, "z"), (decimal)lowest.Z);
        Near(Number(edge, "y"), (decimal)lowest.Y);

        var centres = parts.Where(p => p.PartNumber == "R-01").Select(p => p.Min.X + p.Size.X / 2).Order().ToList();
        var expectedCentres = checks.GetProperty("jointCentres").EnumerateArray().Select(c => c.GetDecimal()).ToList();
        Assert.Equal(expectedCentres.Count, centres.Count);
        foreach (var (expected, actual) in expectedCentres.Zip(centres))
            Near(expected, actual);

        var shortBoards = parts.Where(p => p.PartNumber == "W-01").ToList();
        if (checks.GetProperty("splice").ValueKind == JsonValueKind.Null)
            Assert.Empty(shortBoards);
        else
        {
            var splice = Number(checks, "splice");
            var post = parts.Single(p => p.PartNumber == "P-03" && Math.Abs(p.Min.X + p.Width / 2 - splice) < 0.001m);
            Assert.All(shortBoards, p => Assert.InRange(p.Min.X, post.Min.X, post.Min.X + post.Width));
        }

        var panels = parts.Where(p => p.Id.StartsWith("lid-1-panel-")).ToList();
        Near(Number(checks, "panelCover"), panels.Max(p => p.Min.X + p.Width) - panels.Min(p => p.Min.X));
    }

    [Fact]
    public void ST01_Req7_TheBoxPartsSitWhereFrD16PutsThem()
    {
        var summary = Expected("FR-GC-04").GetProperty("summary");
        var (w, d) = (Number(summary, "overallLength"), Number(summary, "overallDepth"));
        var lidWidth = Number(summary, "lidWidth");
        var joint = lidWidth + 0.25m;
        (string Id, decimal X, decimal Y, decimal Z)[] table =
        [
            ("back-2-1", 0, 5.5m, 0), ("back-2-2", 96, 5.5m, 0),
            ("front-2-1", 0.75m, 5.5m, d - 0.75m), ("front-2-2", 95.25m, 5.5m, d - 0.75m),
            ("side-left-5", 0, 22, 0.75m), ("side-right-5", w - 0.75m, 22, 0.75m),
            ("post-back-left", 0.75m, 0, 0.75m), ("post-back-right", w - 2.25m, 0, 0.75m),
            ("post-front-left", 0.75m, 0, d - 2.25m), ("post-front-right", w - 2.25m, 0, d - 2.25m),
            ("post-joint-back-1", joint - 1.75m, 0, 0.75m), ("post-joint-front-1", joint - 1.75m, 0, d - 2.25m),
            ("lid-1-prop", lidWidth / 2 - 8, 10, d - 1.5m), ("soil", 0.75m, 0, 0.75m),
            ("lid-1-hinge-1-strap", 3.5m, Number(summary, "backHeight") - 4, -0.08m),
        ];

        var parts = Parts("FR-GC-04");
        foreach (var (id, x, y, z) in table)
        {
            var min = parts.Single(p => p.Id == id).Min;
            Near(x, min.X);
            Near(y, min.Y);
            Near(z, min.Z);
        }
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC7_ClosedLidsLieOnTheSlopeAndOverTheirRafters(string id)
    {
        var result = Result(id);
        var hinge = (double)result.Pivots[0].Origin.Y;
        var tan = Math.Tan(SlopeRadians(result));
        var frame = result.Parts.Where(p => p.PartNumber is "L-01" or "L-02" or "L-03").ToList();

        // A frame member's underside is its lowest side: every point sits on or above the line, and the lowest on it.
        Assert.All(frame, part => Assert.InRange(Outline(part).Min(p => p.Y - (hinge - p.Z * tan)), -0.01, 0.01));

        var rafters = result.Parts.Where(p => p.PartNumber == "R-01").OrderBy(p => p.Min.X).ToList();
        for (var j = 0; j < rafters.Count; j++)
        {
            var left = frame.Where(p => p.MovesWith == $"lid-{j + 1}").Max(p => p.Min.X + p.Size.X);
            var right = frame.Where(p => p.MovesWith == $"lid-{j + 2}").Min(p => p.Min.X);
            Near(1.5m, left - rafters[j].Min.X);
            Near(1.5m, rafters[j].Min.X + rafters[j].Size.X - right);
        }
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC8_OpeningLidsClearTheBoxAndStandAt60Degrees(string id)
    {
        var result = Result(id);
        var lids = (int)Configured(id).Result!.Summary.OfType<SingleSummaryValue>().Single(s => s.Key == "lidCount").Value;
        var hinge = (double)result.Pivots[0].Origin.Y;
        var depth = (double)Number(Expected(id).GetProperty("summary"), "overallDepth");
        var tan = Math.Tan(SlopeRadians(result));

        Assert.Equal(lids, result.Pivots.Count);
        foreach (var pivot in result.Pivots)
        {
            Assert.Equal((Axis.X, 0m), (pivot.Axis, pivot.Origin.Z));
            var moving = result.Parts.Where(p => p.MovesWith == pivot.Id).ToList();
            for (var step = 1; step <= 5; step++)
            {
                var (sin, cos) = Math.SinCos((double)pivot.OpenAngle * step / 5 * Math.PI / 180);
                foreach (var part in moving)
                {
                    foreach (var p in Outline(part))
                    {
                        // Right-handed about +X: Y turns toward Z.
                        var y = hinge + (p.Y - hinge) * cos - p.Z * sin;
                        var z = (p.Y - hinge) * sin + p.Z * cos;
                        if (z >= 0 && z <= depth)
                            Assert.True(y >= hinge - z * tan - 0.01, $"{part.Id} is below the slope at pose {step}: {y}, {z}");
                        if (z < -0.1)
                            Assert.True(y >= hinge - 0.01, $"{part.Id} swings below the hinge line at pose {step}: {y}, {z}");
                    }
                }
            }

            // A stile runs up the lid from the hinge: its direction after opening.
            var stile = moving.First(p => p.PartNumber == "L-02");
            var angle = -(double)pivot.OpenAngle * Math.PI / 180 - Turned(stile);
            Assert.Equal(60, angle * 180 / Math.PI, 0.001);
        }
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC9_TheSummaryMatchesTheGoldenCase(string id)
    {
        var summary = Result(id).Summary.OfType<SingleSummaryValue>().ToDictionary(s => s.Key);
        var expected = Expected(id).GetProperty("summary").EnumerateObject().ToList();

        Assert.Equal(expected.Count, summary.Count);
        foreach (var value in expected)
        {
            var key = value.Name.EndsWith("Feet") && value.Name != "soilCubicFeet" ? value.Name[..^4] : value.Name;
            Near(value.Value.GetDecimal(), summary[key].Value);
        }

        Assert.Equal(8, summary["boardLength"].Value);
        Assert.Equal(["overallLength", "overallDepth"], summary.Values.Where(s => s.IsHeadline).Select(s => s.Key));
    }

    [Fact]
    public void ST01_Req10_TheDefaultBuildsGlanceIsFrD18s() =>
        Assert.Equal(
            [
                new("height", "22 front, 33 back"),
                new("bed", "11 deep"),
                new("holds", "24.1 cu ft of soil"),
                new("lids", "2 x 47 3/4 wide, 13.8 degree slope"),
                new("roof", "26 in corrugated polycarbonate panels"),
                new("skill", "Beginner plus", "New skills: angled cuts on a board and fitting roof panels"),
            ],
            Result("FR-GC-01").Glance);

    [Fact]
    public void CR02_AC1_TheCommonSizesAreTheThreeBedsInOrder() =>
        Assert.Equal(
            [("4 ft bed", "1 lid", "lids=1"), ("8 ft bed", "2 lids", "lids=2"), ("12 ft bed", "3 lids", "lids=3")],
            new ColdFrameV1().CommonSizes.Select(s =>
                (s.Name, s.Label, string.Join(',', s.Inputs.Select(i => $"{i.Key}={i.Value}")))));

    [Fact]
    public void CR02_AC2_EveryCommonSizeConfiguresWithNoErrors() =>
        Assert.All(new ColdFrameV1().CommonSizes, size =>
        {
            var configured = ColdFrameTestKit.Configure(size.Inputs);
            Assert.NotNull(configured.Result);
            Assert.DoesNotContain(configured.Validation, v => v.Severity == ValidationSeverity.Error);
        });

    [Fact]
    public void CR02_AC3_NoSizeFactIsSentAndTheBoxDepthSaysSo()
    {
        var result = Result("FR-GC-01");
        var depth = result.Summary.OfType<SingleSummaryValue>().Single(v => v.Key == "overallDepth");

        Assert.DoesNotContain(result.Glance, f => f.Key == "size");
        Assert.Equal("Box depth", depth.Label);
        Near(Number(Expected("FR-GC-01").GetProperty("summary"), "overallDepth"), depth.Value);
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC10_TheResultPassesTheCheckersAndTwoPanelPiecesComeFromEachPanel(string id)
    {
        var plan = new ColdFrameV1();
        var configured = Configured(id);
        var result = configured.Result!;

        Assert.Empty(PlanResultChecker.Check(result, configured.Reference, plan.Identity, MeantToOverlap));
        Assert.Empty(LetterCheck.Problems(plan, [result]));

        var panelStock = configured.Reference.Stock[$"poly-corrugated-{InputsOf(id)["panel"]}ft"];
        foreach (var lid in result.Pivots.Select(p => p.Id))
        {
            var panels = result.Parts.Where(p => p.MovesWith == lid && p.PartNumber == "G-01").ToList();
            var rails = result.Parts.Where(p => p.MovesWith == lid && p.PartNumber == "L-01").ToList();
            Assert.Equal(2, panels.Count);
            Assert.All(panels, panel =>
            {
                Assert.Equal((panelStock.LengthsAvailable.Single() - 0.125m) / 2, panel.Length);
                Assert.Equal(PartDimension.Length, panel.Orientation.Z);   // ribs run down the slope
                Assert.InRange(panel.Min.X, rails[0].Min.X, rails[0].Min.X + rails[0].Length - panel.Width);
            });
        }

        var sheets = configured.Layout.Sheets.Single(s => s.Stock == panelStock.Id);
        Assert.Equal(result.Pivots.Count, sheets.Sheets.Count);
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void CR01_AC1_TwoFoamStripsPerRafterEachUnderALidAndNoneInTheGap(string id)
    {
        var parts = Parts(id);
        var lids = (int)Number(Expected(id).GetProperty("summary"), "lidCount");
        var strips = parts.Where(p => p.Id.StartsWith("foam-rafter-")).ToList();
        var frames = parts.Where(p => p.PartNumber is "L-01" or "L-02").GroupBy(p => p.MovesWith)
            .Select(g => (From: g.Min(p => p.Min.X), To: g.Max(p => p.Min.X + p.Size.X))).ToList();

        Assert.Equal(2 * (lids - 1), strips.Count);
        Assert.All(strips, strip => Assert.Single(frames, f => strip.Min.X >= f.From && strip.Min.X + strip.Size.X <= f.To));
        foreach (var centre in Expected(id).GetProperty("checks").GetProperty("jointCentres").EnumerateArray().Select(c => c.GetDecimal()))
        {
            // One strip each side, starting at the gap's edge, 1/4" from the joint centre.
            Assert.Single(strips, s => Math.Abs(s.Min.X + s.Size.X - (centre - 0.25m)) < 0.001m);
            Assert.Single(strips, s => Math.Abs(s.Min.X - (centre + 0.25m)) < 0.001m);
        }
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void CR01_AC4_TheRafterStripsChangeNoExtent(string id)
    {
        // The cut list is ST01_AC4's golden check and the sheet count ST01_AC10's.
        var result = Result(id);

        Assert.Equal((result with { Parts = [.. result.Parts.Where(p => !p.Id.StartsWith("foam-rafter-"))] }).Extent, result.Extent);
    }

    [Fact]
    public void ST01_AC11_TheDefaultBuildsExplodedOffsetsAreFrD17s()
    {
        (string Ids, Vec3 Offset)[] table =
        [
            ("^post(-joint)?-back-", new(0, 0, -10)), ("^back-", new(0, 0, -16)),
            ("^post(-joint)?-front-", new(0, 0, 10)), ("^front-", new(0, 0, 16)),
            ("^side-left-", new(-14, 0, 0)), ("^side-right-", new(14, 0, 0)),
            ("^rafter-", new(0, 8, 0)), ("-(rail|stile|purlin)-|-pull$|-tee$", new(0, 14, 0)),
            ("-closure-", new(0, 18, 0)), ("-panel-1$", new(0, 24, 0)), ("-panel-2$", new(0, 27, 0)),
            ("-strap$", new(0, 0, -6)), ("-prop$", new(0, 4, 12)),
            ("^foam-front$", new(0, 4, 16)), ("^foam-left$", new(-14, 4, 0)), ("^foam-right$", new(14, 4, 0)),
            ("^foam-rafter-", new(0, 12, 0)), ("^soil$", new(0, -4, 0)),
        ];

        Assert.All(Parts("FR-GC-01"), part =>
        {
            var row = Assert.Single(table, r => System.Text.RegularExpressions.Regex.IsMatch(part.Id, r.Ids));
            Assert.Equal((part.Id, row.Offset), (part.Id, part.Explode!.Value));
        });
        Assert.Equal(new Vec3(0.75m, 0.55m, 1m), new ColdFrameV1().Identity.DefaultView);
    }

    [Fact]
    public void ST01_AC12_SharedPartsKeepTheirLettersAndOnlyLongBuildsHaveShortBoards()
    {
        static Dictionary<string, string> Letters(string id) => Parts(id).Where(p => p.Role == PartRole.Cut)
            .GroupBy(p => p.PartNumber).ToDictionary(g => g.Key, g => g.First().Letter!);

        var (one, two) = (Letters("FR-GC-02"), Letters("FR-GC-01"));
        Assert.All(one, pair => Assert.Equal(two[pair.Key], pair.Value));
        Assert.DoesNotContain(one.Values, letter => letter is "C" or "D" or "M");

        var long12 = Parts("FR-GC-04");
        Assert.Contains(long12, p => p.Letter == "L");
        Assert.All(long12.Where(p => p.PartNumber is "F-01" or "B-01" or "W-01"), p => Assert.True(p.Length <= 96));
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC13_TheStepTitlesMatchAndEachStepListsWhatItInstalls(string id)
    {
        var result = Result(id);

        Assert.Equal(
            Expected(id).GetProperty("checks").GetProperty("stepTitles").EnumerateArray().Select(t => t.GetString()!),
            result.Steps.Select(s => s.Title));
        Assert.Equal(Enumerable.Range(1, result.Steps.Count), result.Steps.Select(s => s.Number));

        string TitleOf(string partId) => result.Steps[result.Parts.Single(p => p.Id == partId).Step!.Value - 1].Title;
        Assert.Equal("Build the back wall", TitleOf("back-1-1"));
        Assert.Equal("Seal the top edges", TitleOf("foam-front"));
        Assert.Equal("Hang the lids", TitleOf("lid-1-hinge-1-tee"));
        Assert.Equal("Fill the bed and prop the lids", TitleOf("lid-1-prop"));

        // Grouped by step then id, with the always-shown soil last, and the same every time.
        Assert.Equal(
            result.Parts.OrderBy(p => p.Step ?? int.MaxValue).ThenBy(p => p.Id, StringComparer.Ordinal).Select(p => p.Id),
            result.Parts.Select(p => p.Id));
        Assert.Equal(result.Parts.Select(p => (p.Id, p.Min)), Parts(id).Select(p => (p.Id, p.Min)));
    }
}

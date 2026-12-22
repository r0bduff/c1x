using System.Text.Json;
using System.Text.RegularExpressions;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.FileCabinetWorkbench;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using static Plans.Core.Tests.FileCabinetWorkbench.FileCabinetWorkbenchTestKit;

namespace Plans.Core.Tests.FileCabinetWorkbench;

/// <summary>EP-File-Cabinet-Workbench/ST-01. AC1 and the plan detail are in <c>FileCabinetWorkbenchApiTests</c>.</summary>
public class FileCabinetWorkbenchTests
{
    public static TheoryData<string> Cases => [.. CaseIds()];

    public static TheoryData<string> BuildableCases =>
        [.. CaseIds().Where(id => Case(id).GetProperty("expected").GetProperty("outcome").GetString() == "ok")];

    private static IReadOnlyList<Part> Parts(string id) => Configured(id).Result!.Parts;

    private static Part Get(IReadOnlyList<Part> parts, string id) => parts.Single(p => p.Id == id);

    private static Vec3 Max(Part p) => new(p.Min.X + p.Size.X, p.Min.Y + p.Size.Y, p.Min.Z + p.Size.Z);

    private static decimal Single(ConfigureResult result, string key) =>
        result.Result!.Summary.OfType<SingleSummaryValue>().Single(s => s.Key == key).Value;

    // ---- inputs ---------------------------------------------------------------------------------

    [Fact]
    public void ST01_AC2_TheInputsAreRequirement4sAndTheSchemaPassesItsSelfCheck()
    {
        var schema = new FileCabinetWorkbenchV1().Schema;

        Assert.Empty(schema.Check());
        Assert.Equal(
            [
                "cabinetWidth|Your cabinets|Cabinet width|in|15|12|18|0.0625|",
                "cabinetDepth|Your cabinets|Cabinet depth|in|19|18|30|0.0625|",
                "cabinetHeight|Your cabinets|Cabinet height|in|27.5|24|30|0.0625|",
                "cabinetsPerUnit|Your cabinets|Cabinets per unit|count|3|1|7|1|",
                "layout|Layout|Layout|choice|two-units-saw|one-unit=One box,two-units-saw=Two boxes with a miter saw station|",
                "baseHeight|Base|Base height|in|7|3.5|10|0.25|",
                "stationWidth|Miter saw station|Station width|in|30|24|36|0.0625|layout=two-units-saw",
                "sawDrop|Miter saw station|Saw drop|in|3.75|2|6|0.0625|layout=two-units-saw",
            ],
            schema.Inputs.Select(input =>
            {
                var shown = input.VisibleWhen is { } when ? $"{when.Key}={when.Value}" : "";
                var detail = input switch
                {
                    NumberInput n => $"{(n.Unit == NumberUnit.Count ? "count" : "in")}|{InputText(n.Default!.Value)}|{InputText(n.Min)}|{InputText(n.Max)}|{InputText(n.Step)}",
                    ChoiceInput c => $"choice|{c.Default}|{string.Join(",", c.Options.Select(o => $"{o.Value}={o.Label}"))}",
                    _ => "?",
                };
                return $"{input.Key}|{input.Group}|{input.Label}|{detail}|{shown}";
            }));

        static string InputText(decimal value) => value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);
    }

    [Fact]
    public void ST01_AC13_WithoutTheStationItsInputsAreNotKept()
    {
        var result = Configure(new Dictionary<string, string> { ["layout"] = "one-unit", ["stationWidth"] = "30", ["sawDrop"] = "3" });

        Assert.DoesNotContain("stationWidth", result.Inputs.Keys);
        Assert.DoesNotContain("sawDrop", result.Inputs.Keys);
    }

    // ---- golden cases ---------------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Cases))]
    public void ST01_AC3_OutcomeAndSummaryMatchTheGoldenCase(string id)
    {
        var expected = Case(id).GetProperty("expected");
        var result = Configured(id);

        Assert.Equal(expected.GetProperty("outcome").GetString(), result.Outcome.ToString().ToLowerInvariant());
        if (result.Result is null)
            return;

        foreach (var key in new[] { "unitWidth", "overallLength", "overallDepth", "counterHeight", "cabinetCount", "sawShelfSurface" })
        {
            if (expected.TryGetProperty(key, out var value))
                Assert.Equal(value.GetDecimal(), Single(result, key));
            else
                Assert.DoesNotContain(result.Result.Summary, s => s.Key == key);
        }
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC4_TheCutListAndReferencePartsMatchTheGoldenCase(string id)
    {
        var expected = Case(id).GetProperty("expected");
        var parts = Parts(id);

        var cutList = parts.Where(p => p.Role == PartRole.Cut)
            .GroupBy(p => p.PartNumber)
            .Select(g => (
                Letter: Assert.Single(g.Select(p => p.Letter).Distinct())!, Number: g.Key,
                Name: Assert.Single(g.Select(p => p.Name).Distinct()), Stock: g.First().Stock, Qty: g.Count(),
                g.First().Length, g.First().Width, g.First().Thickness))
            .OrderBy(row => row.Letter, StringComparer.Ordinal);
        Assert.Equal(
            expected.GetProperty("cutList").EnumerateArray().Select(row => (
                Letter: Text(row, "letter"), Number: Text(row, "partNumber"), Name: Text(row, "name"), Stock: Text(row, "stock"),
                Qty: row.GetProperty("qty").GetInt32(), Length: Number(row, "length"), Width: Number(row, "width"),
                Thickness: Number(row, "thickness")))
                .OrderBy(row => row.Letter, StringComparer.Ordinal),
            cutList);

        AssertGoldenReference(expected, parts);

        static string Text(JsonElement row, string name) => row.GetProperty(name).GetString()!;
        static decimal Number(JsonElement row, string name) => row.GetProperty(name).GetDecimal();
    }

    private static void AssertGoldenReference(JsonElement expected, IReadOnlyList<Part> parts)
    {
        var reference = parts.Where(p => p.Role == PartRole.Reference)
            .GroupBy(p => p.PartNumber)
            .Select(g => (Number: g.Key, g.First().Name, g.First().Stock, Qty: g.Select(p => p.Group).Distinct().Count()));
        Assert.Equal(
            expected.GetProperty("reference").EnumerateArray().Select(row => (
                Number: Text(row, "partNumber"), Name: Text(row, "name"), Stock: Text(row, "stock"), Qty: row.GetProperty("qty").GetInt32())),
            reference);

        static string Text(JsonElement row, string name) => row.GetProperty(name).GetString()!;
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC5_TheResultPassesTheCheckerAndTheLetterCheck(string id)
    {
        var plan = new FileCabinetWorkbenchV1();
        var result = Configured(id);

        Assert.Empty(PlanResultChecker.Check(result.Result!, result.Reference, plan.Identity));
        Assert.Empty(LetterCheck.Problems(plan, [result.Result!]));
        Assert.All(
            result.Result!.Parts.Where(p => p.Role == PartRole.Cut && result.Reference!.GetStock(p.Stock).Kind == StockKind.Sheet),
            p => Assert.Equal(result.Reference!.GetStock(p.Stock).ActualThickness, p.Thickness));
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC17_EveryCutSizeIsOnTheSixteenthGrid(string id) =>
        Assert.All(Parts(id).Where(p => p.Role == PartRole.Cut), p =>
        {
            Assert.Equal(0m, p.Length * 16 % 1);
            Assert.Equal(0m, p.Width * 16 % 1);
        });

    // ---- fit ------------------------------------------------------------------------------------

    [Fact]
    public void ST01_AC6_TheDefaultBuildFitsTogether()
    {
        var result = Configured("FC-GC-01");
        var parts = result.Result!.Parts;
        var cut = parts.Where(p => p.Role == PartRole.Cut).ToList();
        var reference = parts.Where(p => p.Role == PartRole.Reference).ToList();

        for (var i = 0; i < cut.Count; i++)
        {
            for (var j = i + 1; j < cut.Count; j++)
            {
                if (!Overlaps(cut[i], cut[j]))
                    continue;

                // Only the mitered front corners share a blank: a square as thick as the trim.
                var (a, b) = (cut[i], cut[j]);
                Assert.True(a.Cuts.Count > 0 && b.Cuts.Count > 0, $"{a.Id} overlaps {b.Id}");
                Assert.Equal(a.Thickness, Math.Min(Max(a).X, Max(b).X) - Math.Max(a.Min.X, b.Min.X));
                Assert.Equal(a.Thickness, Math.Min(Max(a).Z, Max(b).Z) - Math.Max(a.Min.Z, b.Min.Z));
            }

            Assert.All(reference, r => Assert.False(Overlaps(cut[i], r), $"{cut[i].Id} overlaps {r.Id}"));
        }

        foreach (var unit in new[] { "u1", "u2" })
        {
            var top = Get(parts, $"{unit}-top");
            var boxFront = Max(top).Z;
            var strips = cut.Where(p => p.Id.StartsWith($"{unit}-strip-front")).OrderBy(p => p.Min.X).ToList();
            var lefts = new[] { Max(Get(parts, $"{unit}-side-left")).X }.Concat(strips.Select(s => Max(s).X)).ToList();
            var rights = strips.Select(s => s.Min.X).Append(Get(parts, $"{unit}-side-right").Min.X).ToList();

            for (var j = 0; j < 3; j++)
            {
                var body = Get(parts, $"{unit}-cabinet-{j + 1}-body");
                Assert.Equal(0.0625m, body.Min.X - lefts[j]);
                Assert.InRange(rights[j] - Max(body).X, 0.0625m, j == 2 ? 0.125m : 0.0625m);
                Assert.InRange(top.Min.Y - Max(body).Y, 0.25m, 0.3125m - 0.0001m);
                Assert.Equal(boxFront, Max(Get(parts, $"{unit}-cabinet-{j + 1}-front-1")).Z);
            }

            Assert.All(cut.Where(p => p.Id.StartsWith($"{unit}-strip")), s => Assert.InRange(top.Min.Y - Max(s).Y, 0m, 0.03125m));
            Assert.All(strips, s => Assert.Equal(boxFront, Max(s).Z));

            var (back, front) = (Get(parts, $"{unit}-rail-back"), Get(parts, $"{unit}-rail-front"));
            Assert.Equal(boxFront - 3, Max(front).Z);
            Assert.All(cut.Where(p => p.Id.StartsWith($"{unit}-foot")), foot =>
            {
                Assert.Equal(0m, foot.Min.Y);
                Assert.Equal(Max(front).Y, Max(foot).Y);
                Assert.True(foot.Min.X >= back.Min.X && Max(foot).X <= Max(back).X);
                Assert.True(foot.Min.Z >= Max(back).Z && Max(foot).Z <= front.Min.Z);
            });

            var mdf = Get(parts, $"{unit}-mdf");
            var trims = cut.Where(p => p.Id.StartsWith($"{unit}-trim")).ToList();
            var laminate = Get(parts, $"{unit}-laminate");
            Assert.All(trims, t => Assert.Equal(Max(mdf).Y, Max(t).Y));
            Assert.Equal(Max(mdf).Y, laminate.Min.Y);
            Assert.Equal(trims.Min(t => t.Min.X), laminate.Min.X);
            Assert.Equal(trims.Max(t => Max(t).X), Max(laminate).X);
            Assert.Equal(mdf.Min.Z, laminate.Min.Z);
            Assert.Equal(trims.Max(t => Max(t).Z), Max(laminate).Z);
        }

        static bool Overlaps(Part a, Part b) =>
            a.Min.X < Max(b).X && b.Min.X < Max(a).X && a.Min.Y < Max(b).Y && b.Min.Y < Max(a).Y
            && a.Min.Z < Max(b).Z && b.Min.Z < Max(a).Z;
    }

    [Fact]
    public void ST01_AC7_ADeeperSawDropLowersTheCleatsAndTheFixedSawTable()
    {
        var inputs = InputsOf("FC-GC-01");
        var before = Configure(inputs);
        inputs["sawDrop"] = "5";
        var after = Configure(inputs);
        var parts = after.Result!.Parts;

        Assert.Equal(1.25m, Get(before.Result!.Parts, "saw-tool").Min.Y - Get(parts, "saw-tool").Min.Y);
        foreach (var cleat in new[] { "station-cleat-left", "station-cleat-right" })
            Assert.Equal(1.25m, Get(before.Result!.Parts, cleat).Min.Y - Get(parts, cleat).Min.Y);

        foreach (var (stopId, counterId) in new[] { ("saw-stop-left", "u1-laminate"), ("saw-stop-right", "u2-laminate") })
        {
            var stop = Get(parts, stopId);
            var counter = Get(parts, counterId);
            Assert.Equal(Max(counter).Y, stop.Min.Y);
            Assert.True(stop.Min.X < Max(counter).X && Max(stop).X > counter.Min.X);
        }
    }

    [Fact]
    public void ST01_AC8_SmallerBuildsKeepTheSameIds()
    {
        var one = Parts("FC-GC-02").Select(p => p.Id).ToList();

        Assert.DoesNotContain(one, id => Regex.IsMatch(id, "^(u2|station|saw|vac)-"));
        Assert.Subset(Parts("FC-GC-01").Select(p => p.Id).ToHashSet(), one.ToHashSet());
        Assert.Subset(one.ToHashSet(), Parts("FC-GC-03").Select(p => p.Id).ToHashSet());
    }

    [Theory]
    [InlineData("FC-GC-03", 4)]
    [InlineData("FC-GC-02", 4)]
    [InlineData("FC-GC-10", 6)]
    [InlineData("FC-GC-09", 0)]
    public void ST01_AC9_FeetFollowTheBoxWidthAndBaseHeight(string id, int feet)
    {
        var parts = Parts(id);

        Assert.Equal(feet, parts.Count(p => p.Id.StartsWith("u1-foot")));
        if (feet == 6)
            Assert.All(parts.Where(p => p.Id.StartsWith("u1-foot-mid")),
                foot => Assert.Equal(Max(Get(parts, "u1-cross-3")).X, foot.Min.X));
        if (feet == 0)
            Assert.All(parts.Where(p => p.Id.StartsWith("u1-rail")), rail => Assert.Equal(0m, rail.Min.Y));
    }

    [Fact]
    public void ST01_AC10_ABoxWiderThanASheetIsCutTheLongWay()
    {
        var result = Configured("FC-GC-04");
        var top = Get(result.Result!.Parts, "u1-top");

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.Empty(result.Validation);
        Assert.Equal(top.Size.X, top.Length);
        Assert.True(top.Length > 48 && top.Length <= 96 && top.Width <= 48);
        Assert.Empty(PlanResultChecker.Check(result.Result!, result.Reference));
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC11_ExplodeOffsetsFollowTheTables(string id) =>
        Assert.All(Parts(id), part => Assert.Equal(ExpectedExplode(part.Id), part.Explode));

    private static Vec3 ExpectedExplode(string id)
    {
        var rules = new (string Pattern, int X, int Y, int Z)[]
        {
            ("-side-left$", -10, 2, 0), ("-side-right$", 10, 2, 0), ("-bottom$", 0, 2, 0), ("-top$", 0, 10, 0),
            ("-strip-front-", 0, 0, 10), ("-strip-back-", 0, 0, -10), ("^station-shelf$", 0, 8, 0),
            ("^u.-laminate$", 0, 18, 0), ("^u.-laminate-1$", -4, 18, 0), ("^u.-laminate-2$", 4, 18, 0),
            ("^station-laminate$", 0, 12, 0), ("-rail-back$", 0, -3, -8), ("-rail-front$", 0, -3, 8), ("-cross-", 0, -3, 0),
            ("^station-cleat-left$", -4, 0, 0), ("^station-cleat-right$", 4, 0, 0), ("-foot-", 0, -6, 0),
            ("-trim-front$", 0, 13, 8), ("-trim-front-1$", -4, 13, 8), ("-trim-front-2$", 4, 13, 8), ("^station-band$", 0, 10, 8),
            ("-mdf$", 0, 15, 0), ("-trim-left$", -8, 13, 0), ("-trim-right$", 8, 13, 0),
            ("-cabinet-", 0, 0, 0), ("^saw-", 0, 10, 0), ("^vac-", 0, 0, 14),
        };
        var rule = Assert.Single(rules, r => Regex.IsMatch(id, r.Pattern));
        return new(rule.X, rule.Y, rule.Z);
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST01_AC12_OnlyOneDrawerSlides(string id)
    {
        var result = Configured(id).Result!;
        var depth = decimal.Parse(Configured(id).Inputs["cabinetDepth"], System.Globalization.CultureInfo.InvariantCulture);
        var cabinets = result.Parts.Where(p => p.Stock == "file-cabinet").GroupBy(p => p.Group!).ToList();

        Assert.All(cabinets, c => Assert.Single(c, p => p.Id.EndsWith("-drawer")));
        Assert.Equal("Q-01", Assert.Single(cabinets.SelectMany(c => c).Select(p => p.PartNumber).Distinct()));
        Assert.Equal(
            ["u1-cabinet-1-front-3", "u1-cabinet-1-pull-3", "u1-cabinet-1-drawer",
                .. Enumerable.Range(1, (int)Math.Floor((depth - 4m) / 1.6m)).Select(k => $"u1-cabinet-1-file-{k}")],
            result.Parts.Where(p => p.MovesWith is not null).Select(p => p.Id));
        Assert.Equal(new Slide("drawer", Axis.Z, 0.62m * depth), Assert.Single(result.Slides));
        Assert.Empty(result.Pivots);
        Assert.All(result.Parts.Where(p => p.MovesWith is not null), p => Assert.Equal("drawer", p.MovesWith));
        Assert.All(cabinets, c => Assert.Equal(
            0.5m, Max(c.Single(p => p.Id.EndsWith("-body"))).Y - Max(c.Single(p => p.Id.EndsWith("-lock"))).Y));
        Assert.All(result.Parts.Where(p => p.Role == PartRole.Reference), p => Assert.True(p.Min.Z >= 0, p.Id));
    }

    [Theory]
    [InlineData("FC-GC-01")]
    [InlineData("FC-GC-10")]
    public void CR03_AC1_TheWorkbenchUsesTheApprovedLooks(string id)
    {
        var configured = Configured(id);
        var parts = configured.Result!.Parts;
        var width = decimal.Parse(configured.Inputs["cabinetWidth"], System.Globalization.CultureInfo.InvariantCulture);
        var depth = decimal.Parse(configured.Inputs["cabinetDepth"], System.Globalization.CultureInfo.InvariantCulture);
        var cabinets = parts.Where(p => p.Stock == "file-cabinet").GroupBy(p => p.Group);
        foreach (var cabinet in cabinets)
        {
            var group = cabinet.Key!;
            var body = Get(parts, $"{group}-body");
            var front = Get(parts, $"{group}-front-3");
            Assert.All(cabinet.Where(p => p.Id.EndsWith("-body") || p.Id.Contains("-front-") || p.Id.EndsWith("-drawer")),
                p => Assert.Equal(Appearance.Metal, p.Appearance));
            Assert.All(cabinet.Where(p => p.Id.Contains("-pull-") || p.Id.EndsWith("-lock")),
                p => Assert.Equal(Appearance.BrightMetal, p.Appearance));

            var files = cabinet.Where(p => p.Id.StartsWith($"{group}-file-")).ToArray();
            Assert.Equal((int)Math.Floor((depth - 4m) / 1.6m), files.Length);
            for (var k = 0; k < files.Length; k++)
            {
                var file = files[k];
                Assert.Equal($"{group}-file-{k + 1}", file.Id);
                Assert.Equal(k % 4 == 0 ? Appearance.ReferenceAccent : Appearance.Sheet, file.Appearance);
                Assert.Equal(new Vec3(width - 2.6m, 1.2m, 0.25m), file.Size);
                Assert.Equal(new Vec3(body.Min.X + 1.3m, Max(front).Y - 1.6m, body.Min.Z + 2.5m + 1.6m * k), file.Min);
            }
        }

        Assert.Equal(Appearance.Mdf, Get(parts, "u1-mdf").Appearance);
        if (id == "FC-GC-01")
        {
            Assert.Equal(Appearance.Mdf, Get(parts, "u2-mdf").Appearance);
            Assert.Equal(Appearance.Mdf, Get(parts, "station-shelf").Appearance);
        }
        Assert.All(parts.Where(p => p.Stock == "laminate"), p => Assert.Equal(Appearance.Laminate, p.Appearance));
    }

    [Fact]
    public void CR03_AC2_TheStationUsesTheTwoCatalogToolsAndTwoBackStops()
    {
        var configured = Configured("FC-GC-01");
        var result = configured.Result!;
        var parts = result.Parts;
        var shelf = Get(parts, "station-laminate");
        var center = shelf.Min.X + shelf.Size.X / 2;
        var depth = Max(shelf).Z;
        var counter = Max(Get(parts, "u1-laminate")).Y;
        var sawExplode = new Vec3(0, 10, 0);

        Assert.Equal(["saw-stop-left", "saw-stop-right", "saw-tool"],
            parts.Where(p => p.Id.StartsWith("saw-")).Select(p => p.Id).Order(StringComparer.Ordinal));
        Assert.Equal("vac-tool", Assert.Single(parts, p => p.Id.StartsWith("vac-")).Id);

        AssertTool("saw", "M-01", "Miter saw", "miter-saw-12-slider", Max(shelf).Y, 0.2m, AssembleStyle.Drop, sawExplode);
        AssertTool("vac", "V-01", "Shop vac", "shop-vac-16gal", 0, 0.25m, AssembleStyle.SlideIn, new(0, 0, 14));
        AssertStop("saw-stop-left", shelf.Min.X - 6m, center - 9m);
        AssertStop("saw-stop-right", center + 9m, Max(shelf).X + 6m);
        Assert.Empty(PlanResultChecker.Check(result, configured.Reference));

        void AssertTool(string group, string number, string name, string tool, decimal y, decimal inset,
            AssembleStyle assemble, Vec3 explode)
        {
            var part = Get(parts, $"{group}-tool");
            var size = configured.Reference!.Tools[tool].SizeFor(ToolFacing.PositiveZ);
            Assert.Equal((group, number, name, tool, ToolFacing.PositiveZ, PartShape.Tool, assemble, explode),
                (part.Group!, part.PartNumber, part.Name, part.Tool!, part.Facing!.Value, part.Shape, part.Assemble, part.Explode!.Value));
            AssertPosition(size, part.Size);
            AssertPosition(new(center - size.X / 2, y, depth - inset - size.Z), part.Min);
        }

        void AssertStop(string id, decimal minX, decimal maxX)
        {
            var stop = Get(parts, id);
            Assert.Equal(("saw", "M-01", PartRole.Reference, PartShape.Box, Appearance.BrightMetal),
                (stop.Group!, stop.PartNumber, stop.Role, stop.Shape, stop.Appearance));
            AssertPosition(new(minX, counter, depth - 15.6m), stop.Min);
            AssertPosition(new(maxX - minX, 3.25m, 0.6m), stop.Size);
        }

        static void AssertPosition(Vec3 expected, Vec3 actual)
        {
            Assert.InRange(Math.Abs(expected.X - actual.X), 0m, 0.001m);
            Assert.InRange(Math.Abs(expected.Y - actual.Y), 0m, 0.001m);
            Assert.InRange(Math.Abs(expected.Z - actual.Z), 0m, 0.001m);
        }
    }

    [Fact]
    public void CR03_AC3_TheCatalogTableTopMeetsTheCounterAtDefaultDrop()
    {
        var configured = Configured("FC-GC-01");
        var parts = configured.Result!.Parts;
        var saw = Get(parts, "saw-tool");
        var tableTop = configured.Reference!.Tools[saw.Tool!].Points["tableTop"].Y;
        Assert.Equal(3.75m, tableTop);
        Assert.InRange(Math.Abs(saw.Min.Y + tableTop - Max(Get(parts, "u1-laminate")).Y), 0m, 1m / 32);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void CR03_AC4_TheGoldenReferencesStayWithinTheBuild(string id)
    {
        var configured = Configured(id);
        var expected = Case(id).GetProperty("expected");
        if (expected.GetProperty("outcome").GetString() == "invalid")
        {
            Assert.Null(configured.Result);
            return;
        }

        var result = Assert.IsType<PlanResult>(configured.Result);
        var depth = Single(configured, "overallDepth");
        Assert.All(result.Parts.Where(p => p.Role == PartRole.Reference),
            p => Assert.InRange(p.Min.Z, 0m, depth - p.Size.Z));
        AssertGoldenReference(expected, result.Parts);
        Assert.Empty(PlanResultChecker.Check(result, configured.Reference));
    }

    [Fact]
    public void CR03_AC5_OnlyTheFirstFileDrawerAndItsContentsSlide()
    {
        var result = Configured("FC-GC-01").Result!;
        var cabinets = result.Parts.Where(p => p.Stock == "file-cabinet").GroupBy(p => p.Group).ToList();
        var first = cabinets[0];
        Assert.Equal("u1-cabinet-1", first.Key);
        var drawerParts = first.Where(p => p.Id.EndsWith("-front-3") || p.Id.EndsWith("-pull-3") ||
            p.Id.EndsWith("-drawer") || p.Id.Contains("-file-")).ToList();
        Assert.Equal(drawerParts, result.Parts.Where(p => p.MovesWith is not null));
        Assert.All(drawerParts, p => Assert.Equal("drawer", p.MovesWith));

        var suffixes = first.Select(p => p.Id[(first.Key!.Length + 1)..]);
        Assert.All(cabinets, cabinet => Assert.Equal(suffixes, cabinet.Select(p => p.Id[(cabinet.Key!.Length + 1)..])));
    }

    [Fact]
    public void CR03_AC6_TheLowestShelfStillHasAVacAndAParkingStep()
    {
        var inputs = InputsOf("FC-GC-01");
        inputs["baseHeight"] = "3.5";
        inputs["cabinetHeight"] = "24";
        inputs["sawDrop"] = "6";
        var configured = Configure(inputs);
        var result = Assert.IsType<PlanResult>(configured.Result);
        var vac = Get(result.Parts, "vac-tool");
        var park = Assert.Single(result.Steps, s => s.Title == "Park the shop vac");

        Assert.Equal(park.Number, vac.Step);
        Assert.Contains(vac.PartNumber, park.PartNumbers);
        Assert.Contains(vac.Id, park.WorksOn);
        Assert.Empty(PlanResultChecker.Check(result, configured.Reference));
    }

    // ---- validation -----------------------------------------------------------------------------

    [Fact]
    public void ST01_AC14_TooManyCabinetsForOneBoxIsRefusedByPartLetterAndName()
    {
        var expected = Case("FC-GC-11").GetProperty("expected");
        var result = Configured("FC-GC-11");

        Assert.Equal(ConfigureOutcome.Invalid, result.Outcome);
        Assert.Null(result.Result);
        Assert.Equal(
            expected.GetProperty("validation").EnumerateArray().Select(m =>
                $"{m.GetProperty("severity").GetString()}|{m.GetProperty("code").GetString()}|{m.GetProperty("inputKey").GetString()}|"
                + string.Join(",", m.GetProperty("parts").EnumerateArray().Select(p => p.GetString()))),
            result.Validation.Select(m =>
                $"{m.Severity.ToString().ToLowerInvariant()}|{m.Code}|{m.InputKey}|"
                + string.Join(",", Regex.Matches(m.Message, @"\(([A-Z]+)\)").Select(x => x.Groups[1].Value))));
        Assert.StartsWith("Box bottom (B), Box top (C), MDF top (Q): ", result.Validation[0].Message);
        Assert.StartsWith("Base rail (H): ", result.Validation[1].Message);
    }

    [Theory]
    [InlineData("FC-GC-05")]
    [InlineData("FC-GC-06")]
    [InlineData("FC-GC-10")]
    public void ST01_AC14_TheSmallestAndLargestBuildsAreClean(string id)
    {
        var result = Configured(id);

        Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        Assert.Empty(result.Validation);
    }

    [Fact]
    public void ST01_AC14_ACleatBelowTheSideIsRefused()
    {
        var message = FileCabinetWorkbenchV1.SawShelfTooLow(cleatBottom: 6.9375m, sideBottom: 7m)!;

        Assert.Equal(("SAW_SHELF_TOO_LOW", "sawDrop", ValidationSeverity.Error), (message.Code, message.InputKey, message.Severity));
        Assert.Null(FileCabinetWorkbenchV1.SawShelfTooLow(7m, 7m));
    }

    /// <summary>Req 5: real stock never reaches most of these answers, so small stock proves each one.</summary>
    [Fact]
    public void ST01_Req5_AnOversizePartBlamesTheInputThatMadeIt()
    {
        Assert.Equal(
            ["SHEET_PART_TOO_BIG|cabinetDepth|A,B,C"],
            Refusals(ReferenceData(plywood: Sheet("birch-plywood-3-4", 0.71875m, 20m, 96m))));
        Assert.Equal(
            ["SHEET_PART_TOO_BIG|cabinetHeight|A,D", "SHEET_PART_TOO_BIG|cabinetsPerUnit|B,C"],
            Refusals(ReferenceData(plywood: Sheet("birch-plywood-3-4", 0.71875m, 24m, 27m))));
        Assert.Contains(
            "SHEET_PART_TOO_BIG|stationWidth|E,G",
            Refusals(ReferenceData(mdf: Sheet("mdf-3-4", 0.75m, 25m, 29m), laminate: Sheet("laminate", 0.0625m, 25m, 29m))));
        Assert.Equal(
            ["BOARD_TOO_LONG|cabinetsPerUnit|M", "BOARD_TOO_LONG|stationWidth|N", "BOARD_TOO_LONG|cabinetDepth|T"],
            Refusals(ReferenceData(trim: Board("1x2", 0.75m, 1.5m, 24m))));

        static List<string> Refusals(InMemoryReferenceDataProvider data)
        {
            var result = Configure(InputsOf("FC-GC-01"), data);
            Assert.Null(result.Result);
            return [.. result.Validation.Select(m =>
                $"{m.Code}|{m.InputKey}|" + string.Join(",", Regex.Matches(m.Message, @"\(([A-Z]+)\)").Select(x => x.Groups[1].Value)))];
        }
    }

    [Fact]
    public void ST01_AC15_FeetTrimAndBandFollowTheirStockRows()
    {
        var data = ReferenceData(
            foot: Board("4x4", 3.25m, 3.25m, 96m), trim: Board("1x2", 0.5m, 2m, 48m));
        var parts = Configure(InputsOf("FC-GC-01"), data).Result!.Parts;

        Assert.All(parts.Where(p => p.Stock == "4x4"), p => Assert.Equal((3.25m, 3.25m), (p.Width, p.Thickness)));
        Assert.All(parts.Where(p => p.Stock == "1x2"), p => Assert.Equal((2m, 0.5m), (p.Width, p.Thickness)));
        // 49 1/4" of top is longer than the 4 ft trim now sold, so it splits.
        Assert.Contains(parts, p => p.Id == "u1-trim-front-2");

        var tooShort = Configure(InputsOf("FC-GC-01"), ReferenceData(trim: Board("1x2", 0.75m, 1.5m, 24m)));
        Assert.Contains(tooShort.Validation, m => m.Code == "BOARD_TOO_LONG" && m.InputKey == "stationWidth");
    }

    // ---- notices, presets (the steps are in FileCabinetWorkbenchStepsTests) ----------------------------------------------------------------

    [Fact]
    public void ST01_AC18_OutOfRangeSizesAreClampedWithNotices()
    {
        var result = Configured("FC-GC-07");

        Assert.Equal(
            Case("FC-GC-07").GetProperty("expected").GetProperty("notices").EnumerateArray().Select(n =>
                (n.GetProperty("inputKey").GetString()!, n.GetProperty("kind").GetString()!, n.GetProperty("usedValue").GetDecimal())),
            result.Notices.Select(n =>
                (n.InputKey, n.Kind.ToString().ToLowerInvariant(), decimal.Parse(n.UsedValue!, System.Globalization.CultureInfo.InvariantCulture))));

        // The same build as asking for the limits outright.
        var atLimits = InputsOf("FC-GC-01");
        (atLimits["cabinetWidth"], atLimits["sawDrop"]) = ("18", "2");
        Assert.Equal(
            Configure(atLimits).Result!.Parts.Select(p => (p.Id, p.PartNumber, p.Length, p.Width, p.Min)),
            result.Result!.Parts.Select(p => (p.Id, p.PartNumber, p.Length, p.Width, p.Min)));
    }

    [Fact]
    public void ST01_AC19_CommonSizesAndShowcaseBuildsAreRequirement15s()
    {
        IPlanGenerator plan = new FileCabinetWorkbenchV1();

        Assert.Equal(
            [
                "2 cabinets: cabinetsPerUnit=2,layout=one-unit", "3 cabinets: cabinetsPerUnit=3,layout=one-unit",
                "6 cabinets: cabinetsPerUnit=6,layout=one-unit", "6 cabinets and a saw: cabinetsPerUnit=3,layout=two-units-saw",
            ],
            plan.CommonSizes.Select(s => $"{s.Name}: {Flat(s.Inputs)}"));
        Assert.Equal(
            [
                $"3 cabinets: {Flat(InputsOf("FC-GC-02"))}", $"6 cabinets: {Flat(InputsOf("FC-GC-10"))}",
                $"Miter saw station: {Flat(InputsOf("FC-GC-01"))}",
            ],
            plan.Showcase.Select(s => $"{s.Name}: {Flat(s.Inputs)}"));
        Assert.All(plan.CommonSizes, s => Assert.Empty(Configure(s.Inputs).Validation));
        Assert.Empty(ShowcaseCheck.Problems([plan], ReferenceData()));

        static string Flat(IReadOnlyDictionary<string, string> inputs) =>
            string.Join(",", inputs.OrderBy(i => i.Key, StringComparer.Ordinal).Select(i => $"{i.Key}={i.Value}"));
    }

    [Fact]
    public void ST01_AC19_APastEightFootTopComesInTwoHalves()
    {
        var parts = Parts("FC-GC-10");
        var mdf = Get(parts, "u1-mdf");

        foreach (var piece in new[] { "u1-laminate", "u1-trim-front" })
        {
            var (left, right) = (Get(parts, $"{piece}-1"), Get(parts, $"{piece}-2"));
            Assert.Equal(Max(left).X, right.Min.X);
            // Over the middle strip.
            var strip = Get(parts, "u1-strip-front-3");
            Assert.InRange(right.Min.X, strip.Min.X, Max(strip).X);
            Assert.DoesNotContain(parts, p => p.Id == piece);
        }

        var trims = parts.Where(p => p.Id.StartsWith("u1-trim")).ToList();
        Assert.Equal(trims.Min(t => t.Min.X), Get(parts, "u1-laminate-1").Min.X);
        Assert.Equal(trims.Max(t => Max(t).X), Max(Get(parts, "u1-laminate-2")).X);
        Assert.Equal(mdf.Min.Z, Get(parts, "u1-laminate-1").Min.Z);
        Assert.Equal(trims.Max(t => Max(t).Z), Max(Get(parts, "u1-laminate-2")).Z);
        Assert.Equal(2, Get(parts, "u1-trim-front-1").Cuts.Count + Get(parts, "u1-trim-front-2").Cuts.Count);

        Assert.Single(Parts("FC-GC-02"), p => p.Id == "u1-laminate");
        Assert.Single(Parts("FC-GC-02"), p => p.Id == "u1-trim-front");
    }

    // ---- choices the story leaves to the build ----------------------------------------------------

    [Fact]
    public void TheMiteredTrimEndsAreBevels()
    {
        var parts = Parts("FC-GC-01");

        Assert.Equal("Bevel both ends at 45°", CutNotes.For(Get(parts, "u1-trim-front")));
        Assert.Equal("Bevel one end at 45°", CutNotes.For(Get(parts, "u1-trim-left")));
        Assert.Null(CutNotes.For(Get(parts, "station-band")));

        // Long points on the outer face (Req 7), and square where halves meet.
        Assert.Equal(["UMin Front", "UMax Front"], Miters(Get(parts, "u1-trim-front")));
        Assert.Equal(["VMax Back"], Miters(Get(parts, "u1-trim-left")));
        Assert.Equal(["VMax Front"], Miters(Get(parts, "u1-trim-right")));
        Assert.Equal(["UMin Front"], Miters(Get(Parts("FC-GC-10"), "u1-trim-front-1")));
        Assert.Equal(["UMax Front"], Miters(Get(Parts("FC-GC-10"), "u1-trim-front-2")));

        static IEnumerable<string> Miters(Part part) => part.Cuts.Cast<Bevel>().Select(b => $"{b.Edge} {b.LongFace}");
    }

    [Fact]
    public void KindsThatComeOutTheSameSizeShareTheEarlierNumberAndLetter()
    {
        // Two 12 9/16" cabinets make a box top exactly as wide as a 26 9/16" cabinet's side is tall (27 9/16").
        var result = Configure(new Dictionary<string, string>
        {
            ["cabinetWidth"] = "12.5625", ["cabinetHeight"] = "26.5625", ["cabinetsPerUnit"] = "2", ["layout"] = "one-unit",
        });
        var (side, top) = (Get(result.Result!.Parts, "u1-side-left"), Get(result.Result.Parts, "u1-top"));

        Assert.Equal(side.Length, top.Length);
        Assert.Equal(("S-01", "A"), (top.PartNumber, top.Letter));
        Assert.Empty(PlanResultChecker.Check(result.Result, result.Reference));
    }

    [Fact]
    public void EveryCornerOfTheInputsBuildsOrIsRefused()
    {
        var problems = new List<string>();
        foreach (var width in new[] { "12", "15", "18" })
        foreach (var depth in new[] { "18", "30" })
        foreach (var height in new[] { "24", "30" })
        foreach (var cabinets in Enumerable.Range(1, 7))
        foreach (var layout in new[] { "one-unit", "two-units-saw" })
        foreach (var (baseHeight, station, drop) in new[] { ("3.5", "24", "2"), ("10", "36", "6") })
        {
            var result = Configure(new Dictionary<string, string>
            {
                ["cabinetWidth"] = width, ["cabinetDepth"] = depth, ["cabinetHeight"] = height,
                ["cabinetsPerUnit"] = $"{cabinets}", ["layout"] = layout, ["baseHeight"] = baseHeight,
                ["stationWidth"] = station, ["sawDrop"] = drop,
            });

            // Refused only when the box is wider than an 8 ft sheet.
            var tooWide = (width == "15" && cabinets == 7) || (width == "18" && cabinets >= 6);
            Assert.Equal(tooWide ? ConfigureOutcome.Invalid : ConfigureOutcome.Ok, result.Outcome);
            if (result.Result is { } built)
                problems.AddRange(PlanResultChecker.Check(built, result.Reference).Select(p => p.Message));
        }

        Assert.Empty(problems.Distinct());
    }

    [Fact]
    public void EveryCabinetWidthBuildsOrIsRefused()
    {
        // Covers split tops whose halves come out equal, like seven 12 5/8" cabinets: one part, turned end for end.
        var plan = new FileCabinetWorkbenchV1();
        var problems = new List<string>();
        var equalHalves = 0;
        for (var width = 12m; width <= 18m; width += 0.0625m)
        foreach (var cabinets in Enumerable.Range(1, 7))
        {
            var result = Configure(new Dictionary<string, string>
            {
                ["cabinetWidth"] = width.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["cabinetsPerUnit"] = $"{cabinets}", ["layout"] = "two-units-saw",
            });
            if (result.Result is not { } built)
                continue;

            problems.AddRange(PlanResultChecker.Check(built, result.Reference, plan.Identity).Select(p => p.Message));
            problems.AddRange(LetterCheck.Problems(plan, [built]).Select(p => $"{p}"));
            if (built.Parts.Count(p => p.Id.StartsWith("u1-trim-front-") && p.PartNumber == "N-01") == 2)
                equalHalves++;
        }

        Assert.Empty(problems.Distinct());
        Assert.True(equalHalves > 0);
    }
}

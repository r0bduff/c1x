using System.Text.Json;
using System.Text.RegularExpressions;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.PowerWall;
using Plans.Core.Results;
using Plans.Core.Units;

namespace Plans.Core.Tests.PowerWall;

/// <summary>EP-Power-Wall/ST-02: the build steps and the plan's words.</summary>
public class PowerWallStepsTests
{
    private static readonly JsonElement Golden = GoldenCases.Load("EP-Power-Wall");

    private static IEnumerable<JsonElement> AllCases => Golden.GetProperty("cases").EnumerateArray();

    public static TheoryData<string> OkCases =>
        [.. AllCases.Where(c => c.GetProperty("expected").GetProperty("outcome").GetString() == "ok")
            .Select(c => c.GetProperty("id").GetString()!)];

    private static JsonElement Case(string id) => AllCases.Single(c => c.GetProperty("id").GetString() == id);

    private static JsonElement Expected(string id) => Case(id).GetProperty("expected");

    private static ConfigureResult Configure(Dictionary<string, string> raw) =>
        new PlanEngine(new PlanCatalog([new PowerWallV1()], released: [PowerWallV1.Id]), PowerWallTests.ReferenceData())
            .Configure(PowerWallV1.Id, version: null, new RawInputs { Values = raw }, owned: true);

    private static ConfigureResult Configured(string id) => Configure(
        Case(id).GetProperty("inputs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!));

    private static PlanResult Build(string id) => Configured(id).Result!;

    private static IReadOnlyList<ResultProblem> Problems(ConfigureResult configured) =>
        PlanResultChecker.Check(configured.Result!, configured.Reference, new PowerWallV1().Identity);

    private static readonly (string Phase, string Title)[] Titles =
    [
        ("Prepare", "Check your tools"), ("Prepare", "Find the studs"),
        ("Cut", "Cut the sheet into strips"), ("Cut", "Cut the strips into parts"), ("Cut", "Rip the cleats, cut the lip"),
        ("Shape", "Drill the slot holes"), ("Shape", "Cut the slots open"), ("Shape", "Mark the sides"),
        ("Box", "Fix the bottom"), ("Box", "Set the charger shelf"), ("Box", "Add the lip"), ("Box", "Set the top shelf"),
        ("Box", "Glue in the backer"),
        ("Cleats", "Fix the rack cleat"), ("Cleats", "Add the bottom spacer"), ("Cleats", "Anchor the wall cleat"),
        ("Hang", "Hang the rack"), ("Hang", "Load the rack"),
    ];

    private static IEnumerable<string> Words(AssemblyStep s) => new[] { s.Caption, s.Check, s.Caution }.OfType<string>();

    [Fact]
    public void ST02_AC1_TheDefaultHasTheEighteenStepsInPhasesAndPassesTheStepCheck()
    {
        var configured = Configured("PW-GC-01");
        var result = configured.Result!;

        Assert.Equal(Titles, result.Steps.Select(s => (s.Phase!, s.Title)));
        Assert.Equal(Enumerable.Range(1, 18), result.Steps.Select(s => s.Number));
        Assert.Empty(Problems(configured));
    }

    [Fact]
    public void ST02_AC2_StepsAddTheirParts()
    {
        var parts = Build("PW-GC-01").Parts;
        string[] Added(int step) => [.. parts.Where(p => p.Step == step).Select(p => p.Id).Order(StringComparer.Ordinal)];

        Assert.Equal(["bottom", "side-left", "side-right"], Added(9));
        Assert.Equal(["wall-cleat", "wall-screw-0-1", "wall-screw-0-2", "wall-screw-1-1", "wall-screw-1-2"], Added(16));
        Assert.Empty(Added(17));
        Assert.Equal(parts.Where(p => p.Role == PartRole.Reference).Select(p => p.Id).Order(StringComparer.Ordinal), Added(18));
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST02_AC3_OnlyStep16AnchorsWithACheckAndACaution(string id)
    {
        var steps = Build(id).Steps;

        var anchor = Assert.Single(steps, s => s.Anchor);
        Assert.Equal(16, anchor.Number);
        Assert.NotNull(anchor.Check);
        Assert.NotNull(anchor.Caution);
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST02_AC4_FastenersMatchTheGoldenCase(string id)
    {
        var expected = Expected(id);
        var result = Build(id);
        var studs = expected.GetProperty("studsUsed").GetArrayLength();

        Assert.Contains($"two 1/4 x 3 1/2\" flat-head structural screws into each of the {studs} studs", result.Steps[15].Caption);
        Assert.Equal(
            expected.GetProperty("hardware").EnumerateArray().Select(h => (h.GetProperty("code").GetString()!, h.GetProperty("qty").GetInt32())),
            result.Hardware.Select(h => (h.Code, h.Quantity)));
        Assert.Equal(2 * studs, result.Hardware.Single(h => h.Code == "wall-screw").Quantity);

        foreach (var perStep in expected.GetProperty("screwsPerStep").EnumerateObject())
        {
            var step = result.Steps[int.Parse(perStep.Name, System.Globalization.CultureInfo.InvariantCulture) - 1];
            var count = perStep.Value.GetInt32();
            Assert.Equal(count, step.HardwareCounts.Values.Sum());
            // The count the builder reads: a total, a count per side, or two per stud.
            var stated = step.Number switch
            {
                9 or 10 or 12 => $"({count} in all)",
                11 => $"with {count} screws",
                13 => $"({count} screws in all)",
                14 or 15 => $"Drive {count} of the",
                _ => $"into each of the {count / 2} studs",
            };
            Assert.Contains(stated, step.Caption, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void ST02_AC5_TheSideMarksAndWallCleatHeightAreTheDefaults()
    {
        var steps = Build("PW-GC-01").Steps;

        Assert.Contains("9 1/8\" at the back edge and 6 5/8\" at the front edge", steps[7].Caption);
        Assert.Contains("16 3/16\" up", steps[7].Caption);
        Assert.Contains("centred 11 7/16\" up", steps[7].Caption);
        Assert.Contains("63 1/8\" up from the floor", steps[15].Caption);
        Assert.Contains("each of the 2 studs", steps[15].Caption);
    }

    [Fact]
    public void ST02_AC6_EightToolsUseThreeStudsAndTheSameSteps()
    {
        var steps = Build("PW-GC-03").Steps;

        Assert.Contains("each of the 3 studs", steps[15].Caption);
        Assert.Equal(Titles, steps.Select(s => (s.Phase!, s.Title)));
    }

    [Fact]
    public void ST02_AC7_StepViewsAndPeople()
    {
        var steps = Build("PW-GC-01").Steps;
        Vec3 View(int number) => steps[number - 1].View!.Value;

        Assert.Equal(new(0.55m, 0.32m, 1m), new PowerWallV1().Identity.DefaultView);
        foreach (var number in new[] { 14, 15, 16 })
            Assert.Equal(new(0.8m, 0.45m, -0.75m), View(number));
        Assert.Equal(new(0.12m, 1m, 0.75m), View(6));
        Assert.Equal(new(0.12m, 1m, 0.75m), View(7));
        Assert.Equal(new(-0.95m, 0.4m, 0.75m), View(8));
        Assert.Equal(new(0.05m, 1m, 0.55m), View(3));
        Assert.Equal(new(0.05m, 1m, 0.55m), View(4));
        Assert.Equal(new(-0.75m, 0.55m, 0.6m), View(5));
        Assert.All(steps.Where(s => s.Number is 1 or 2 or (>= 9 and <= 13) or 17 or 18), s => Assert.Null(s.View));
        Assert.All(steps, s => Assert.Equal(s.Number == 17 ? 2 : 1, s.People));
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void ST02_AC8_WordsAreWithinTheirLimits(string id)
    {
        foreach (var step in Build(id).Steps)
        {
            Assert.InRange(step.Caption!.Length, 1, 300);
            Assert.DoesNotContain("[TBD", step.Caption);
            Assert.InRange(step.Check?.Length ?? 0, 0, 200);
            Assert.InRange(step.Caution?.Length ?? 0, 0, 200);
        }
    }

    [Fact]
    public void ST02_AC9_NothingStatesAWeight()
    {
        var result = Build("PW-GC-01");
        var text = result.Steps.SelectMany(Words)
            .Concat(result.Summary.OfType<SingleSummaryValue>().Select(s => s.Label));

        Assert.DoesNotContain(text, t => Regex.IsMatch(t, @"\d[\s-]*(lbs?|pounds?|kg)\b", RegexOptions.IgnoreCase));
    }

    [Fact]
    public void ST02_AC10_Step3NamesTheStripsOfTheLayout()
    {
        var across = Build("PW-GC-01").Steps[2].Caption!;
        Assert.Contains("into 6 strips: 19 7/8\", 9 1/4\", 9 1/4\", 9\", 6 1/2\" and 3 1/2\"", across);
        Assert.DoesNotContain("half sheet", across);

        // PW-D51: the sentence only where the strips fit 4 ft, as on the 4-tool rack.
        Assert.EndsWith("It all fits on a half sheet.", Build("PW-GC-02").Steps[2].Caption);

        var along = Build("PW-GC-06").Steps[2].Caption!;
        Assert.Contains("Cut along the 8 ft length", along);
        var widths = Expected("PW-GC-06").GetProperty("sheets").GetProperty("layout").EnumerateArray()
            .SelectMany(sheet => sheet.EnumerateArray())
            .Select(strip => InchFormatter.Format(strip.GetProperty("width").GetDecimal()))
            .ToList();
        Assert.Contains($"{string.Join(", ", widths.SkipLast(1))} and {widths[^1]}.", along);
    }

    [Fact]
    public void ST02_Req2_Step3SaysSheetsWhenTheStripsNeedTwo()
    {
        // 40" wide, so crosscut first, but too tall and deep for one sheet.
        var result = Configure(new()
        {
            ["slots"] = "10", ["slotPitch"] = "4", ["depth"] = "14", ["toolHeight"] = "9", ["chargerGap"] = "9",
        }).Result!;

        Assert.Contains("cut the sheets across their 4 ft width into 8 strips, one sheet at a time: ", result.Steps[2].Caption);
    }

    [Fact]
    public void ST02_Req2_Step4NamesTheWidthOfAPartNarrowerThanItsStrip()
    {
        // 12 tools rip first, and the 10" sides share the backer's 19 7/8" strip.
        var step = Configure(new() { ["slots"] = "12" }).Result!.Steps[3];

        Assert.Contains("19 7/8\" strip: C 54\", D E 19 7/8\" ripped to 10\";", step.Caption);
        Assert.Equal("Every part matches its length and width on the cut list.", step.Check);
    }

    [Fact]
    public void ST02_Req2_EveryValidRackHasEighteenStepsThatPassTheStepCheck()
    {
        // Every rack size against each input that changes a caption's numbers; the engine runs the step check.
        var failures = new List<string>();
        var built = 0;
        foreach (var slots in Enumerable.Range(2, 11))
        foreach (var pitch in Steps(4m, 8m))
        foreach (var depth in Steps(9.5m, 14m))
        foreach (var (toolHeight, chargerGap) in new[] { ("5", "5"), ("6", "6.5"), ("7.75", "9.25"), ("9", "12") })
        {
            var raw = new Dictionary<string, string>
            {
                ["slots"] = slots.ToString(System.Globalization.CultureInfo.InvariantCulture), ["slotPitch"] = pitch,
                ["depth"] = depth, ["toolHeight"] = toolHeight, ["chargerGap"] = chargerGap,
            };
            try
            {
                var configured = Configure(raw);
                if (configured.Result is not { } result)
                    continue;
                built++;
                Assert.Equal(18, result.Steps.Count);
                Assert.Empty(Problems(configured));
                Assert.All(result.Steps.Where(s => s.Layout is not null), s => AssertFlatAndApart(s.Layout!));
            }
            catch (Exception e)
            {
                failures.Add($"{slots} x {pitch}, {depth} deep, {toolHeight}/{chargerGap}: {e.Message}");
            }
        }

        Assert.True(built > 1000);
        Assert.Empty(failures.Take(10));

        static IEnumerable<string> Steps(decimal min, decimal max)
        {
            for (var v = min; v <= max; v += 0.25m)
                yield return v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    [Fact]
    public void ST02_Req9_ThePlanSuppliesItsContentWithEveryLetterOnce()
    {
        IPlanGenerator plan = new PowerWallV1();
        var result = Build("PW-GC-01");

        Assert.Equal("tool wall", plan.ShortName);
        Assert.NotEmpty(plan.Tools);
        Assert.NotEmpty(plan.Finishing);
        Assert.InRange(plan.Questions.Count, 1, PlanQuestion.MaxPerPlan);
        Assert.Contains(result.Glance, g => g.Key == "people");
        Assert.Equal(
            result.Parts.Where(p => p.Role == PartRole.Cut).Select(p => p.Letter!).Distinct().Order(StringComparer.Ordinal),
            result.Assembly.SelectMany(a => a.Letters).Order(StringComparer.Ordinal));
    }

    // ---- CR-01: steps 3 to 5 lay the pieces flat ----

    private static IReadOnlyList<Part> Layout(PlanResult result, int step) => result.Steps[step - 1].Layout!;

    private static void AssertFlatAndApart(IReadOnlyList<Part> layout)
    {
        Assert.All(layout, p => Assert.True(p.Min.Y == 0 && p.Min.Z >= 40 && p.Rotation is null, p.Id));
        foreach (var (a, i) in layout.Select((p, i) => (p, i)))
            Assert.All(layout.Skip(i + 1), b => Assert.False(
                a.Min.X < b.Min.X + b.Size.X && b.Min.X < a.Min.X + a.Size.X
                && a.Min.Z < b.Min.Z + b.Size.Z && b.Min.Z < a.Min.Z + a.Size.Z, $"{a.Id} overlaps {b.Id}"));
    }

    [Fact]
    public void CR01_AC1_Step3LaysTheDefaultsStripsSideBySideWithOneOffcut()
    {
        var layout = Layout(Build("PW-GC-01"), 3);
        var strips = layout.Where(p => p.Name == "Strip").ToList();

        Assert.Equal([19.875m, 9.25m, 9.25m, 9m, 6.5m, 3.5m], strips.Select(p => p.Size.X));
        Assert.All(strips, p => Assert.Equal(48m, p.Size.Z));
        Assert.Equal(Appearance.Wall, Assert.Single(layout.Except(strips)).Appearance);
        AssertFlatAndApart(layout);
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void CR01_AC2_Step4sLetteredPiecesAreTheSheetLayouts(string id)
    {
        var layout = Layout(Build(id), 4);
        var sheets = Expected(id).GetProperty("sheets");
        var along = sheets.GetProperty("cutFirst").GetString() == "along";

        Assert.Equal(
            sheets.GetProperty("layout").EnumerateArray().SelectMany(sheet => sheet.EnumerateArray())
                .SelectMany(strip => strip.GetProperty("parts").EnumerateArray())
                .Select(p => (p.GetProperty("letter").GetString(), p.GetProperty("length").GetDecimal(),
                    p.GetProperty("width").GetDecimal())),
            layout.Where(p => p.Name != "Offcut")
                .Select(p => (p.Letter, along ? p.Size.X : p.Size.Z, along ? p.Size.Z : p.Size.X)));
        AssertFlatAndApart(layout);
    }

    [Fact]
    public void CR01_AC3_TheWidestRackLaysItsStripsAlongX()
    {
        var result = Build("PW-GC-06");

        Assert.All(Layout(result, 3).Where(p => p.Name == "Strip"), p => Assert.Equal((0m, 96m), (p.Min.X, p.Size.X)));
        Assert.All(Layout(result, 4), p => Assert.Equal(PartDimension.Length, p.Orientation.X));
    }

    [Fact]
    public void CR01_AC4_Step5IsTheTwoCleatsAndTheLipAndOnlySteps3To5HaveALayout()
    {
        var result = Build("PW-GC-01");

        Assert.Equal([3, 4, 5], result.Steps.Where(s => s.Layout is not null).Select(s => s.Number));
        var layout = Layout(result, 5);
        Assert.Equal(["unit-cleat", "wall-cleat", "lip"], layout.Select(p => p.Id));
        Assert.Equal(["G", "G", "J"], layout.Select(p => p.Letter!));
        Assert.All(layout.Take(2), p =>
        {
            var built = result.Parts.Single(b => b.Id == p.Id);
            Assert.Equal((built.Length, built.Width, built.Thickness), (p.Length, p.Width, p.Thickness));
            var bevel = Assert.IsType<Bevel>(Assert.Single(p.Cuts));
            Assert.Equal(((Bevel)built.Cuts[0]).Slope, bevel.Slope);
        });
        // One saw cut makes both slopes, so they run parallel: the long faces are opposite.
        Assert.Equal([(SlotEdge.VMax, LongFace.Front), (SlotEdge.VMin, LongFace.Back)],
            layout.Take(2).Select(p => (Bevel)p.Cuts[0]).Select(b => (b.Edge, b.LongFace)));
        Assert.Equal(0.8m, layout[1].Min.Z - (layout[0].Min.Z + layout[0].Size.Z));
        Assert.Equal(3m, layout[2].Min.Z - (layout[1].Min.Z + layout[1].Size.Z));
        AssertFlatAndApart(layout);
    }

    [Theory]
    [MemberData(nameof(OkCases))]
    public void CR01_AC5_PartsCutListHardwareAndExtentAreUnchanged(string id)
    {
        var result = Build(id);
        var expected = Expected(id);

        Assert.DoesNotContain(result.Parts, p => p.Id.StartsWith("lay-", StringComparison.Ordinal));
        Assert.Equal(
            expected.GetProperty("cutList").EnumerateArray()
                .Select(r => (r.GetProperty("partNumber").GetString()!, r.GetProperty("qty").GetInt32(),
                    r.GetProperty("length").GetDecimal(), r.GetProperty("width").GetDecimal())).Order(),
            result.Parts.Where(p => p.Role == PartRole.Cut).GroupBy(p => (p.PartNumber, p.Length, p.Width))
                .Select(g => (g.Key.PartNumber, g.Count(), g.Key.Length, g.Key.Width)).Order());
        Assert.Equal(
            expected.GetProperty("hardware").EnumerateArray()
                .Select(h => (h.GetProperty("code").GetString()!, h.GetProperty("qty").GetInt32())),
            result.Hardware.Select(h => (h.Code, h.Quantity)));
        Assert.Equal((result with { Steps = [] }).Extent, result.Extent);
    }
}

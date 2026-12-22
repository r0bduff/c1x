using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Plans.FileCabinetWorkbench;
using Plans.Core.Results;
using static Plans.Core.Tests.FileCabinetWorkbench.FileCabinetWorkbenchTestKit;

namespace Plans.Core.Tests.FileCabinetWorkbench;

/// <summary>EP-File-Cabinet-Workbench/ST-02. AC12's plan detail is in <c>FileCabinetWorkbenchApiTests</c>.</summary>
public class FileCabinetWorkbenchStepsTests
{
    public static TheoryData<string> BuildableCases =>
        [.. CaseIds().Where(id => Case(id).GetProperty("expected").GetProperty("outcome").GetString() == "ok")];

    private static PlanResult Built(string id) => Configured(id).Result!;

    private static AssemblyStep Step(PlanResult result, string title) => result.Steps.Single(s => s.Title == title);

    private static List<string> Added(PlanResult result, string title) =>
        [.. result.Parts.Where(p => p.Step == Step(result, title).Number).Select(p => p.Id).Order(StringComparer.Ordinal)];

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST02_AC1_TheStepsAreTheGoldenCasesAndPassTheSharedCheck(string id)
    {
        var result = Configured(id);
        var steps = result.Result!.Steps;

        Assert.Equal(
            Case(id).GetProperty("expected").GetProperty("steps").EnumerateArray().Select(s => s.GetString()),
            steps.Select(s => s.Title));
        Assert.Equal(Enumerable.Range(1, steps.Count), steps.Select(s => s.Number));
        Assert.Empty(PlanResultChecker.Check(result.Result, result.Reference, new FileCabinetWorkbenchV1().Identity));
    }

    [Fact]
    public void ST02_AC2_TheStepsAddTheirOwnParts()
    {
        var result = Built("FC-GC-01");

        Assert.Equal(
            ["u1-cross-1", "u1-cross-2", "u1-cross-left", "u1-cross-right", "u1-rail-back", "u1-rail-front"],
            Added(result, "Build the base frame"));
        Assert.Equal(
            ["u1-strip-back-1", "u1-strip-back-2", "u1-strip-front-1", "u1-strip-front-2"],
            Added(result, "Set in the strips"));
        Assert.Equal(
            ["u1-cabinet-1", "u1-cabinet-2", "u1-cabinet-3"],
            result.Parts.Where(p => p.Step == Step(result, "Slide in the cabinets").Number).Select(p => p.Group).Distinct());
        Assert.Equal(
            result.Parts.Where(p => p.Id.StartsWith("u2-")).Select(p => p.Id).Order(StringComparer.Ordinal),
            Added(result, "Build the second unit"));
    }

    [Fact]
    public void ST02_AC3_EveryStepsWordsPeopleAndHardwareAreTheGoldenCases()
    {
        var details = Case("FC-GC-01").GetProperty("expected").GetProperty("stepDetails").EnumerateArray().ToList();
        var steps = Built("FC-GC-01").Steps;

        Assert.Equal(details.Count, steps.Count);
        for (var i = 0; i < steps.Count; i++)
        {
            var (expected, step) = (details[i], steps[i]);
            string? Text(string name) => expected.TryGetProperty(name, out var value) ? value.GetString() : null;

            Assert.Equal(
                (Text("phase"), Text("caption"), Text("check"), Text("caution")),
                (step.Phase, step.Caption, step.Check, step.Caution));
            Assert.Equal(expected.TryGetProperty("people", out var people) ? people.GetInt32() : 1, step.People);
            Assert.Equal(Counts(expected, "hardware"), step.HardwareCounts.OrderBy(h => h.Key, StringComparer.Ordinal)
                .Select(h => (h.Key, h.Value)));
        }
    }

    [Fact]
    public void ST02_AC4_OneUnitHasNoSawSecondUnitOrStation()
    {
        var steps = Built("FC-GC-02").Steps;

        Assert.Equal(Enumerable.Range(1, 21), steps.Select(s => s.Number));
        Assert.DoesNotContain(steps, s => s.Title is "Measure your saw" or "Build the second unit" || s.Phase == "Miter saw station");
    }

    [Fact]
    public void ST02_AC5_ASplitTopNamesItsHalves()
    {
        var result = Built("FC-GC-10");

        Assert.Equal(21, result.Steps.Count);
        Assert.DoesNotContain(result.Steps, s => s.Title == "Build the second unit");
        Assert.Equal(
            "Cut the laminate half (F) 48 15/16\" by 25 3/16\" and the laminate half (U) 48 7/8\" by 25 3/16\", square and clean on the end where they meet. Each is 1/2\" bigger than its top both ways at its outside edges, so you can trim it flush later.",
            Step(result, "Cut the laminate").Caption);
        Assert.Equal(
            "From 1x2, cut the front trim half (M) at 48 11/16\" and the front trim half (V) at 48 5/8\", square where they meet in the middle, and 2 end trims (T) at 24 11/16\", mitered 45 degrees where they meet at the front corners, lengths to the long point.",
            Step(result, "Cut the trim").Caption);
        Assert.Equal(
            "Glue and nail the front trim halves (M and V) across the front, butted tight at the middle, and an end trim (T) on each end, miters closed and tops flush with the MDF (Q), with 22 brad nails 1 1/4\" long. Leave the back bare.",
            Step(result, "Nail on the trim").Caption);
        Assert.StartsWith(
            "Brush contact cement on the MDF and trim and on the back of both laminate halves (F and U), and let it dry. Over dowels,",
            Step(result, "Glue down the laminate").Caption);
        Assert.Equal(["u1-trim-front-1", "u1-trim-front-2", "u1-trim-left", "u1-trim-right"], Added(result, "Nail on the trim"));
        Assert.Equal(["u1-laminate-1", "u1-laminate-2"], Added(result, "Glue down the laminate"));
        Assert.Equal(22, result.Hardware.Single(h => h.Code == "brad-1-1-4in").Quantity);
    }

    [Fact]
    public void ST02_AC6_OneCabinetHasNoStripSteps()
    {
        var result = Built("FC-GC-08");

        Assert.Equal(19, result.Steps.Count);
        Assert.DoesNotContain(result.Steps, s => s.Title is "Mark the strip lines" or "Set in the strips");
        var frame = result.Steps[8];
        Assert.Equal("Build the base frame", frame.Title);
        Assert.Contains("at each end, so the frame is", frame.Caption);
        Assert.Contains("touching the sides or the trim", Step(result, "Slide in the cabinets").Check);
        Assert.DoesNotContain("strip", Step(result, "Screw on the top").Caption);
    }

    [Fact]
    public void ST02_AC7_FeetStandInTheCornersAndAWideBoxGetsAMiddlePair()
    {
        var narrow = Built("FC-GC-02");
        Assert.Equal(
            ["u1-foot-left-back", "u1-foot-left-front", "u1-foot-right-back", "u1-foot-right-front"],
            Added(narrow, "Screw in the feet"));

        var wide = Built("FC-GC-10");
        Assert.Equal(6, Added(wide, "Screw in the feet").Count);
        Assert.Contains("the right side of the fourth cross piece (J)", Step(wide, "Screw in the feet").Caption);
        Assert.Equal(24, Step(wide, "Screw in the feet").HardwareCounts["wall-screw"]);

        var low = Built("FC-GC-09");
        Assert.DoesNotContain(low.Steps, s => s.Title is "Cut the feet" or "Screw in the feet");
        // Only the frame's own screws are left.
        Assert.Equal(Step(low, "Build the base frame").HardwareCounts["wall-screw"], low.Hardware.Single(h => h.Code == "wall-screw").Quantity);
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST02_AC8_EveryStepNamesItsFastenersAndTheTotalsAreTheirSum(string id)
    {
        var codes = new Dictionary<string, string[]>
        {
            ["Build the base frame"] = ["wall-screw"],
            ["Screw in the feet"] = ["wall-screw"],
            ["Join the sides to the bottom"] = ["pocket-screw-1-1-4in", "wood-glue"],
            ["Set in the strips"] = ["pocket-screw-1-1-4in"],
            ["Screw on the top"] = ["pocket-screw-1-1-4in"],
            ["Fix the box to the base"] = ["wood-screw-2in"],
            ["Glue down the MDF top"] = ["wood-screw-1-1-4in"],
            ["Nail on the trim"] = ["brad-1-1-4in"],
            ["Glue down the laminate"] = ["contact-cement"],
            ["Build the second unit"] = ["wall-screw", "pocket-screw-1-1-4in", "wood-screw-2in", "wood-screw-1-1-4in", "brad-1-1-4in"],
            ["Screw on the shelf cleats"] = ["wood-screw-2in"],
            ["Nail on the shelf band"] = ["brad-1-1-4in"],
            ["Fit the saw shelf"] = ["wood-screw-1-5-8in"],
            ["Bolt down the saw"] = ["saw-bolt"],
        };
        var result = Built(id);

        Assert.All(result.Steps, s =>
        {
            Assert.Equal(
                codes.GetValueOrDefault(s.Title, []).Order(StringComparer.Ordinal),
                s.HardwareCodes.Order(StringComparer.Ordinal));
            Assert.Equal(s.HardwareCodes.Order(StringComparer.Ordinal), s.HardwareCounts.Keys.Order(StringComparer.Ordinal));
        });
        var totals = result.Hardware.OrderBy(h => h.Code, StringComparer.Ordinal).Select(h => (h.Code, h.Quantity)).ToList();
        Assert.Equal(Counts(Case(id).GetProperty("expected"), "hardware"), totals);
        Assert.Equal(
            result.Steps.SelectMany(s => s.HardwareCounts).GroupBy(h => h.Key).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => (g.Key, g.Sum(h => h.Value))),
            totals);
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST02_AC9_EveryStepAndThePlanCarryTheOneView(string id)
    {
        var view = new Vec3(0.7m, 0.45m, 1m);

        Assert.Equal(view, new FileCabinetWorkbenchV1().Identity.DefaultView);
        Assert.All(Built(id).Steps, s => Assert.Equal(view, s.View));
    }

    /// <summary>Sizes, positions, letters and explode offsets stay under ST-01's tests.</summary>
    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST02_AC10_EachPartsStepIsTheStepThatAddsIt(string id)
    {
        var rules = new (string Pattern, string Title)[]
        {
            ("^u1-(rail|cross)-", "Build the base frame"), ("^u1-foot-", "Screw in the feet"),
            ("^u1-(side-|bottom$)", "Join the sides to the bottom"), ("^u1-strip-", "Set in the strips"),
            ("^u1-top$", "Screw on the top"), ("^u1-mdf$", "Glue down the MDF top"), ("^u1-trim-", "Nail on the trim"),
            ("^u1-laminate", "Glue down the laminate"), ("^u1-cabinet-", "Slide in the cabinets"),
            ("^u2-", "Build the second unit"), ("^station-cleat-", "Screw on the shelf cleats"),
            ("^station-(shelf|band)$", "Nail on the shelf band"), ("^station-laminate$", "Laminate the saw shelf"),
            ("^saw-", "Bolt down the saw"), ("^vac-", "Park the shop vac"),
        };
        var result = Built(id);

        Assert.All(result.Parts, p =>
        {
            var rule = Assert.Single(rules, r => System.Text.RegularExpressions.Regex.IsMatch(p.Id, r.Pattern));
            Assert.Equal(Step(result, rule.Title).Number, p.Step);
        });
    }

    [Fact]
    public void ST02_AC11_ScrewOnTheTopHasNoMeasurement()
    {
        var step = Built("FC-GC-01").Steps[15];

        Assert.Equal("Screw on the top", step.Title);
        Assert.DoesNotContain(step.Caption!, char.IsDigit);
    }

    [Theory]
    [MemberData(nameof(BuildableCases))]
    public void ST02_AC12_AssemblyNamesEveryLetterOnce(string id)
    {
        var result = Built(id);

        Assert.Equal(
            result.Parts.Where(p => p.Role == PartRole.Cut).Select(p => p.Letter!).Distinct().Order(StringComparer.Ordinal),
            result.Assembly.SelectMany(n => n.Letters).Order(StringComparer.Ordinal));
        Assert.All(result.Assembly, n => Assert.NotEmpty(n.Letters));
        if (id == "FC-GC-02")
            Assert.DoesNotContain(result.Assembly.SelectMany(n => n.Letters), l => l is "E" or "G" or "K" or "N");
    }

    [Fact]
    public void ST02_AC12_TheGlanceIsRequirement10s()
    {
        Assert.Equal(
            [
                new("people", "2 for lifting", "One person for most steps; a helper to stand the box and slide cabinets in"),
                new("time", "One to two weekends"),
                new("skill", "Beginner plus", "New skill: ripping plywood against a straight guide"),
            ],
            Built("FC-GC-01").Glance);
    }

    [Fact]
    public void ST02_AC13_PocketScrewsJoinTheBox()
    {
        var result = Built("FC-GC-01");
        var holes = result.Steps[11];

        Assert.Equal("Drill the pocket holes", holes.Title);
        Assert.Empty(Added(result, holes.Title));
        Assert.Empty(holes.HardwareCodes);
        foreach (var title in new[] { "Join the sides to the bottom", "Set in the strips", "Screw on the top" })
        {
            Assert.Contains("pocket-screw-1-1-4in", Step(result, title).HardwareCodes);
            Assert.DoesNotContain("wood-screw-1-5-8in", Step(result, title).HardwareCodes);
        }

        Assert.Equal(
            "Fit the saw shelf",
            Assert.Single(result.Steps, s => s.HardwareCodes.Contains("wood-screw-1-5-8in")).Title);
    }

    private static List<(string, int)> Counts(JsonElement of, string name) =>
        of.TryGetProperty(name, out var counts)
            ? [.. counts.EnumerateObject().Select(p => (p.Name, p.Value.GetInt32())).OrderBy(h => h.Name, StringComparer.Ordinal)]
            : [];
}

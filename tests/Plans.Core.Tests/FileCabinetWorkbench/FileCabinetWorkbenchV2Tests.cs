using Plans.Core.Engine;
using Plans.Core.Plans.FileCabinetWorkbench;
using Plans.Core.Results;

namespace Plans.Core.Tests.FileCabinetWorkbench;

/// <summary>FC-D58 to FC-D61: version 2's box, its counter height, its screws and sheets, and its steps at every size.</summary>
public class FileCabinetWorkbenchV2Tests
{
    private static ConfigureResult Size(int cabinets = 3, bool saw = true, decimal width = 15, decimal depth = 19, decimal height = 27.5m,
        decimal counter = 37, bool owned = true, params (string Key, string Value)[] more) =>
        FileCabinetWorkbenchTestKit.Configure(new Dictionary<string, string>
        {
            ["cabinetsPerUnit"] = $"{cabinets}", ["layout"] = saw ? "two-units-saw" : "one-unit", ["cabinetWidth"] = $"{width}",
            ["cabinetDepth"] = $"{depth}", ["cabinetHeight"] = $"{height}", ["counterHeight"] = $"{counter}",
        }.Concat(more.Select(m => KeyValuePair.Create(m.Key, m.Value))).ToDictionary(), owned: owned);

    private static AssemblyStep Step(ConfigureResult build, string key) => build.Result!.Steps.Single(s => s.TitleKey == key);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void EveryStepReadsAndDrawsRightAtEverySize(int cabinets)
    {
        var built = 0;
        foreach (var saw in new[] { false, true })
        foreach (var (width, depth, height) in new[] { (12m, 18m, 24m), (12.375m, 30m, 29.625m), (15m, 19m, 27.5m), (15m, 24m, 28.125m), (18m, 25.5m, 30m) })
            foreach (var counter in new[] { 33.5m, 36, 37, 38.5m, 42 })
            {
                var build = Size(cabinets, saw, width, depth, height, counter, more: saw ? [("stationWidth", "24"), ("sawDrop", "4.125")] : []);
                if (build.Result is not { } result)
                    continue;   // too long for a sheet, or a counter these cabinets can't reach
                built++;
                Assert.Empty(PlanResultChecker.Check(result, build.Reference, build.Plan));

                // The finished bench at the end, and nothing measured is finer than an eighth.
                Assert.Empty(result.Steps[^1].Picture!.Moves);
                Assert.Empty(result.Steps[^1].Picture!.Hides);
                Assert.All(result.Parts.Where(p => p.Role == PartRole.Cut), p => Assert.Equal((0, 0), (p.Length % 0.125m, p.Width % 0.125m)));
                Assert.Equal(counter, result.Summary.OfType<SingleSummaryValue>().Single(s => s.Key == "counterHeight").Value);
                Assert.All(result.Steps.Where(s => s.TitleKey != "bolt-saw"), s => Assert.DoesNotContain("/16", $"{s.Caption} {string.Join(' ', s.Lines)}", StringComparison.Ordinal));
            }

        if (cabinets <= 4)
            Assert.InRange(built, 10, 50);
    }

    [Fact]
    public void TheDefaultIsTheBenchRobertApproved()
    {
        var build = Size();
        var result = build.Result!;

        Assert.Equal(42, result.Steps.Count);
        var cut = result.Parts.Where(p => p.Role == PartRole.Cut).ToList();
        Assert.Equal((128.25m, 37m, 24.75m), (cut.Max(p => p.Min.X + p.Size.X), cut.Max(p => p.Min.Y + p.Size.Y), cut.Max(p => p.Min.Z + p.Size.Z)));
        Assert.Equal(2, build.Layout!.BuyList.Single(l => l.Stock == FileCabinetWorkbenchV2.CabinetPlywood).Count);
        // Three kinds of screw, no more.
        Assert.Equal(["exterior-screw-3-1-2in", "pocket-screw-1-1-4in", "wood-screw-2in"],
            result.Hardware.Select(h => h.Code).Where(code => code.Contains("screw", StringComparison.Ordinal)));

        // The sides stand on the bottom and carry the top, and the top is the same piece as the bottom.
        var (side, bottom, top) = (result.Parts.Single(p => p.Id == "u1-side-left"), result.Parts.Single(p => p.Id == "u1-bottom"), result.Parts.Single(p => p.Id == "u1-top"));
        Assert.Equal((bottom.Min.Y + bottom.Size.Y, top.Min.Y), (side.Min.Y, side.Min.Y + side.Size.Y));
        Assert.Equal(("B", "B"), (bottom.Letter, top.Letter));
    }

    [Fact]
    public void TheSecondBoxIsBuiltLikeTheFirst()
    {
        var steps = Size().Result!.Steps;
        var second = steps.Where(s => s.Phase == "Build the second box").ToList();
        var first = steps.Where(s => second.Any(x => x.TitleKey == $"second-{s.TitleKey}")).ToList();

        Assert.Equal(12, second.Count);
        Assert.Equal(first.Select(s => (s.Title, s.Caption, s.Check)), second.Select(s => (s.Title, s.Caption, s.Check)));
        Assert.Contains($"repeat steps {Step(Size(), "cement").Number} to {Step(Size(), "flush-trim").Number}", Step(Size(), "shelf-laminate").Caption, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(30, 35.5, "With cabinets 30\" tall, the counter can be 36\" to 42\" high.")]
    [InlineData(24, 40, "With cabinets 24\" tall, the counter can be 30\" to 38 1/2\" high.")]
    public void ACounterTheFeetCantReachSaysWhatTheyCan(double height, double counter, string message)
    {
        var problem = Assert.Single(Size(height: (decimal)height, counter: (decimal)counter).Validation);
        Assert.Equal((FileCabinetWorkbenchCodes.CounterHeight, "counterHeight", message), (problem.Code, problem.InputKey, problem.Message));
    }

    [Fact]
    public void AFrameOnTheFloorHasNoFeet()
    {
        var result = Size(counter: 33.5m).Result!;
        Assert.DoesNotContain(result.Parts, p => p.Name == "Foot");
        Assert.DoesNotContain(result.Steps, s => s.TitleKey is "cut-feet" or "feet");
    }

    /// <summary>PA-D4: before it is purchased, every step that puts a part on has its picture, with nothing measured on it.</summary>
    [Fact]
    public void BeforeItIsPurchasedOnlyTheAssemblyShows()
    {
        var bought = Size().Result!;
        var assembly = bought.Steps.Where(s => bought.Parts.Any(p => p.Step == s.Number)).Select(s => s.TitleKey).ToList();
        var locked = Size(owned: false).Result!.Steps;
        var shown = locked.Where(s => s.Picture is not null).ToList();

        Assert.Equal(assembly, shown.Select(s => s.TitleKey));
        Assert.Contains("feet", assembly);
        Assert.DoesNotContain("stop-block", assembly);
        Assert.All(shown, s => Assert.Empty(s.Picture!.Marks));
        Assert.All(shown.SelectMany(s => s.Picture!.Moves), m => Assert.Equal(0, m.Shift.Y % 0.5m));
        Assert.All(locked, s => Assert.Null(s.Caption));
    }
}

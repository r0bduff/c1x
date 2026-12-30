using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.PowerWall;
using Plans.Core.Results;

namespace Plans.Core.Tests.PowerWall;

/// <summary>PW-D53 to PW-D57: the power tool shelf's sizes, its tools and its steps at every size.</summary>
public class PowerWallV2Tests
{
    private static ConfigureResult Size(int slots = 6, int chargers = 2, decimal pitch = 4.5m, decimal depth = 10, bool owned = true, params (string Key, string Value)[] more) =>
        new PlanEngine(new PlanCatalog([new PowerWallV2()], released: [PowerWallV2.Id]), PowerWallTestKit.ReferenceData())
            .Configure(PowerWallV2.Id, version: null, new RawInputs
            {
                Values = new Dictionary<string, string>
                {
                    ["slots"] = $"{slots}", ["chargers"] = $"{chargers}", ["slotPitch"] = $"{pitch}", ["depth"] = $"{depth}",
                }.Concat(more.Select(m => KeyValuePair.Create(m.Key, m.Value))).ToDictionary(),
            }, owned);

    private static AssemblyStep Step(ConfigureResult build, string key) => build.Result!.Steps.Single(s => s.TitleKey == key);

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(12)]
    public void EveryStepReadsAndDrawsRightAtEverySize(int slots)
    {
        var built = 0;
        foreach (var (pitch, depth, head, gap) in new[] { (4m, 9.5m, 5m, 5m), (4.5m, 10m, 6m, 6.5m), (4.25m, 9.75m, 5.25m, 7.75m), (5.75m, 12.25m, 7.5m, 9m), (7.25m, 13.75m, 8.75m, 11.75m), (8m, 14m, 9m, 12m) })
            foreach (var (chargers, studs, first) in new[] { (1, 16, 2m), (3, 24, 0m), (2, 24, 13.125m), (2, 16, 0.75m), (3, 16, 24m) })
            {
                var build = Size(slots, chargers, pitch, depth, more: [("toolHeight", $"{head}"), ("chargerGap", $"{gap}"), ("studSpacing", $"{studs}"), ("firstStud", $"{first}")]);
                if (build.Result is not { } result)
                    continue;   // too long for a sheet, or no stud behind it
                built++;
                Assert.Equal([], PlanResultChecker.Check(result, build.Reference, build.Plan).Select(p => p.Message));

                // The finished rack at the end, and nothing measured is finer than an eighth.
                Assert.Empty(result.Steps[^1].Picture!.Hides);
                Assert.All(result.Parts.Where(p => p.Role == PartRole.Cut), p => Assert.Equal((0, 0), (p.Length % 0.125m, p.Width % 0.125m)));
                Assert.All(result.Steps, s => Assert.DoesNotContain("/16", $"{s.Caption} {string.Join(' ', s.Lines)}", StringComparison.Ordinal));
                Assert.True(result.Steps.All(s => s.Tip is null or { Length: <= 200 }));
                Assert.Equal(slots, result.Parts.Count(p => p.Id.StartsWith("tool-", StringComparison.Ordinal) && p.Id != "tool-blade"));
                // Every wall screw goes through the cleat into a stud.
                var cleat = result.Parts.Single(p => p.Id == "wall-cleat");
                Assert.All(Step(build, "wall-cleat").Picture!.Props.Where(p => p.Name == "Stud").Select(p => p.Min.X + p.Size.X / 2), x => Assert.InRange(x, cleat.Min.X + 0.75m, cleat.Min.X + cleat.Size.X - 0.75m));
                // Nothing it holds reaches past its ends, above its sides or into the wall.
                var extent = result.Extent!.Value;
                Assert.Equal<(decimal, decimal, decimal, decimal?)>((0, 0, result.Summary.OfType<SingleSummaryValue>().Single(s => s.Key == "overallWidth").Value, result.Top), (extent.Min.X, extent.Min.Z, extent.Size.X, extent.Max.Y));
            }

        Assert.InRange(built, 4, 30);
    }

    [Fact]
    public void TheDefaultIsTheShelfRobertApproved()
    {
        var build = Size();
        var result = build.Result!;
        var parts = result.Parts.ToDictionary(p => p.Id);

        Assert.Equal(23, result.Steps.Count);
        // Lying on its face, the rack shows nothing that goes on later.
        foreach (var step in new[] { "screw-backer", "rack-cleat", "add-spacer" }.Select(key => Step(build, key)))
            Assert.All(step.Picture!.Moves.SelectMany(m => m.PartIds), id => Assert.True(parts[id].Step <= step.Number, $"{step.TitleKey}: {id}"));
        Assert.Equal((28.5m, 70m, 50m), (result.Extent!.Value.Size.X, result.Top, result.Foot));
        Assert.Equal((27m, 20m), (parts["backer"].Length, parts["backer"].Width));
        Assert.Equal((9.25m, 8.875m, 8.875m), (parts["bottom"].Width, parts["charger-shelf"].Width, parts["charger-shelf"].Width));
        Assert.Equal((27m, 63.25m), (parts["wall-cleat"].Length, parts["wall-cleat"].Min.Y));
        // One 4x4, cut across once and then into its parts (CR-04).
        Assert.Equal((48m, 1), build.Layout!.BuyList.Where(l => l.Stock == PowerWallV2.CabinetPlywood).Select(l => (l.Length, l.Count)).Single());
        Assert.Equal(["27\"", "20\""], Step(build, "cut-sheet").Lines);
        Assert.Equal(["2 1/4\"", "6 3/4\"", "11 1/4\"", "15 3/4\"", "20 1/4\"", "24 3/4\""], Step(build, "mark-slots").Lines);
        Assert.Equal([1.5m, 1.5m, 1.5m, 1.5m, 1.5m, 2.5m], parts["bottom"].Cuts.Cast<Slot>().Select(s => s.Width));
        Assert.Equal(["Drill", "Drill", "Impact driver", "Multi-tool", "Angle grinder", "Jigsaw"],
            result.Parts.Where(p => p.PartNumber.StartsWith("TL", StringComparison.Ordinal) && p.Id != "tool-blade").OrderBy(p => p.Min.X + p.Size.X / 2).Select(p => p.Name));
    }

    /// <summary>PW-D55, in Robert's words.</summary>
    [Fact]
    public void OneStudIsAWarningAndNoneIsAnError()
    {
        var one = Size(slots: 2, chargers: 1);
        var warning = one.Validation.Single(v => v.Severity == ValidationSeverity.Warning);
        Assert.Equal("Only one stud lands behind a rack this wide. Ensure you have a strong mounting point for your French cleat with a shelf this small.", warning.Message);
        Assert.Contains("5 1/4\" in from the rack's left end", Step(one, "find-studs").Caption, StringComparison.Ordinal);
        Assert.Contains("into the stud,", Step(one, "wall-cleat").Caption, StringComparison.Ordinal);

        Assert.Null(Size(slots: 2, chargers: 1, more: [("firstStud", "0"), ("studSpacing", "24")]).Result);
    }

    /// <summary>PA-D4: before it is purchased the whole rack goes together and fills up, with nothing measured and no words.</summary>
    [Fact]
    public void BeforeItIsPurchasedNothingIsMeasured()
    {
        var locked = Size(owned: false).Result!.Steps;
        var shown = locked.Where(s => s.Picture is not null).ToList();

        var bought = Size().Result!;
        Assert.Equal(bought.Steps.Where(s => bought.Parts.Any(p => p.Step == s.Number)).Select(s => s.TitleKey), shown.Select(s => s.TitleKey));
        Assert.Contains("rack-cleat", shown.Select(s => s.TitleKey));
        Assert.All(shown, s => Assert.True(s.Picture is { Marks.Count: 0, Props.Count: 0, Key: null }));
        Assert.All(locked, s => Assert.Equal((null, null, null), (s.Caption, s.Check, s.Tip)));
    }
}

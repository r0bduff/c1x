using Plans.Core.Layout;
using Plans.Core.Reference;
using Plans.Core.Results;
using Plans.Core.Tests.Engine;
using Plans.Core.Tests.Results;

namespace Plans.Core.Tests.Layout;

/// <summary>PE-D41: sheets packed so what is left beside a part gets used.</summary>
public class FewestSheetsTests
{
    private const string Plywood = "plywood-3-4";

    /// <summary>What half a sheet gives up to the saw.</summary>
    private const decimal Hair = 0.0625m;

    private static IReadOnlyList<StockSheets> Layout((decimal Width, decimal Length)[] sizes, bool fewest, bool crosscut = false, params decimal[] sold) => BoardLayouter.Build(
        [.. sizes.Select((size, i) => SampleResults.Lumber($"{Plywood}{i}", $"S-{i:00}", size.Length, SampleResults.AlongX_FlatOnFloor, new Vec3(0, 0, 0), 1)
            with { Stock = Plywood, Width = size.Width })],
        new ReferenceValues([], [KeyValuePair.Create(Plywood, SheetGoodsTests.Plywood with { Id = Plywood, ActualWidth = 48, LengthsAvailable = sold is [] ? [96m] : sold })]), crosscut, fewest).Sheets;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoPartOverlapsAnotherOrHangsOffAndItNeverTakesMoreSheets(bool crosscut)
    {
        var random = new Random(41);   // the same "random" sizes on every run
        for (var run = 0; run < 150; run++)
        {
            var sizes = Enumerable.Range(0, random.Next(1, 18))
                .Select(_ => ((decimal)random.Next(8, 380) / 8, (decimal)random.Next(8, 760) / 8)).ToArray();
            var sheets = Layout(sizes, fewest: true, crosscut, 48, 96)
                .SelectMany(s => s.Sheets.Select(sheet => (s.Length, sheet.Strips.Single().Parts))).ToList();

            Assert.InRange(sheets.Count, 1, Assert.Single(Layout(sizes, fewest: false)).Sheets.Count);
            Assert.InRange(sheets.Count(s => s.Length == 48), 0, 1);
            Assert.Equal(sizes.Length, sheets.Sum(s => s.Parts.Count));
            foreach (var (length, parts) in sheets)
            {
                var under = length == 48 ? 0.25m : 0;
                Assert.All(parts, p => Assert.True(p.At!.Along + p.Length <= length - under + Hair && p.At.Across + p.Width <= 48 - under + Hair));
                for (var i = 0; i < parts.Count; i++)
                    for (var j = i + 1; j < parts.Count; j++)
                        Assert.True(Apart(parts[i], parts[j]), $"run {run}: {parts[i]} and {parts[j]}");
            }
        }

        // A saw cut between them, one way or the other.
        static bool Apart(SheetPart a, SheetPart b)
        {
            const decimal kerf = BoardLayouter.Kerf - Hair;
            return a.At!.Along + a.Length + kerf <= b.At!.Along || b.At.Along + b.Length + kerf <= a.At.Along
                || a.At.Across + a.Width + kerf <= b.At.Across || b.At.Across + b.Width + kerf <= a.At.Across;
        }
    }

    [Fact]
    public void TwoHalvesOfASheetShareTheSawCut()
    {
        var parts = Assert.Single(Assert.Single(Layout([(24, 90), (24, 90)], fewest: true)).Sheets).Strips.Single().Parts;
        Assert.Equal([(0m, 24m), (24.0625m, 24m)], parts.Select(p => (p.At!.Across, p.Width)));
    }

    /// <summary>CR-04: only the last sheet can be a 4x4, and a 4x4 sold a quarter inch small must still hold the parts.</summary>
    [Fact]
    public void CR04_WhatIsLeftForTheLastSheetComesFromA4x4WhenItFits()
    {
        Assert.Equal([48m], Layout([(47.75m, 47.75m)], true, false, 48, 96).Select(s => s.Length));
        Assert.Equal([96m], Layout([(47.75m, 47.875m)], true, false, 48, 96).Select(s => s.Length));
        Assert.Equal([(96m, 1), (48m, 1)], Layout([(47.75m, 90), (47.75m, 40)], true, false, 48, 96).Select(s => (s.Length, s.Sheets.Count)));
    }
}

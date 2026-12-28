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

    private static StockSheets Layout((decimal Width, decimal Length)[] sizes, bool fewest) => BoardLayouter.Build(
        [.. sizes.Select((size, i) => SampleResults.Lumber($"{Plywood}{i}", $"S-{i:00}", size.Length, SampleResults.AlongX_FlatOnFloor, new Vec3(0, 0, 0), 1)
            with { Stock = Plywood, Width = size.Width })],
        new ReferenceValues([], [KeyValuePair.Create(Plywood, SheetGoodsTests.Plywood with { Id = Plywood, ActualWidth = 48 })]), fewestSheets: fewest).Sheets.Single();

    [Fact]
    public void NoPartOverlapsAnotherOrHangsOffAndItNeverTakesMoreSheets()
    {
        var random = new Random(41);   // the same "random" sizes on every run
        for (var run = 0; run < 150; run++)
        {
            var sizes = Enumerable.Range(0, random.Next(1, 18))
                .Select(_ => ((decimal)random.Next(8, 380) / 8, (decimal)random.Next(8, 760) / 8)).ToArray();
            var layout = Layout(sizes, fewest: true);

            Assert.InRange(layout.Sheets.Count, 1, Layout(sizes, fewest: false).Sheets.Count);
            Assert.Equal(sizes.Length, layout.Sheets.Sum(s => s.Strips.Single().Parts.Count));
            foreach (var parts in layout.Sheets.Select(s => s.Strips.Single().Parts))
            {
                Assert.All(parts, p => Assert.True(p.At!.Along + p.Length <= 96 && p.At.Across + p.Width <= 48 + Hair));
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
        var parts = Assert.Single(Layout([(24, 90), (24, 90)], fewest: true).Sheets).Strips.Single().Parts;
        Assert.Equal([(0m, 24m), (24.0625m, 24m)], parts.Select(p => (p.At!.Across, p.Width)));
    }
}

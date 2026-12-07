using System.Reflection;
using Plans.Core.Results;

namespace Plans.Core.Tests.Results;

/// <summary>Summary values, table cells and immutability (ST-03.AC6, CR-C, Req 1).</summary>
public class ResultModelTests
{
    [Fact]
    public void ST03_AC6_SummaryValueIsSingleOrTableNeverBoth()
    {
        // Only two kinds exist, both sealed, and no other assembly can add a third.
        var kinds = typeof(SummaryValue).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(SummaryValue)))
            .OrderBy(t => t.Name)
            .ToList();
        Assert.Equal([typeof(SingleSummaryValue), typeof(TableSummaryValue)], kinds);
        Assert.True(typeof(SummaryValue).IsAbstract);
        Assert.All(kinds, t => Assert.True(t.IsSealed));
        AssertOnlyPlansCoreCanDerive(typeof(SummaryValue));

        // A single has no table; a table has no single value.
        Assert.Null(typeof(SingleSummaryValue).GetProperty("Rows"));
        Assert.Null(typeof(SingleSummaryValue).GetProperty("Columns"));
        Assert.Null(typeof(TableSummaryValue).GetProperty("Value"));
        Assert.Null(typeof(TableSummaryValue).GetProperty("Unit"));

        SummaryValue width = new SingleSummaryValue("overallWidth", "Wide", true, 114m, SummaryUnit.Inches);
        SummaryValue rails = new TableSummaryValue("railHeights", "Rail heights", false, ["Row", "Rail top"],
            [[new NumberCell(1m, SummaryUnit.Count), new NumberCell(15.875m, SummaryUnit.Inches)]]);

        Assert.Equal("114 in", Describe(width));
        Assert.Equal("table 1×2", Describe(rails));
    }

    /// <summary>
    /// A non-sealed record always has a protected copy constructor, so a constructor check isn't
    /// enough. An abstract member only Plans.Core can see means no other assembly can make a
    /// concrete subclass.
    /// </summary>
    internal static void AssertOnlyPlansCoreCanDerive(Type baseType)
    {
        Assert.Contains(
            baseType.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic),
            m => m.IsAbstract && (m.IsAssembly || m.IsFamilyAndAssembly));
    }

    [Fact]
    public void ST03_CutAndCellKindsAreClosed()
    {
        AssertOnlyPlansCoreCanDerive(typeof(Cut));
        AssertOnlyPlansCoreCanDerive(typeof(SummaryCell));
    }

    // Pattern matching over the two kinds is exhaustive: what the configurator will do.
    private static string Describe(SummaryValue value) => value switch
    {
        SingleSummaryValue s => $"{s.Value} {(s.Unit == SummaryUnit.Inches ? "in" : s.Unit.ToString())}",
        TableSummaryValue t => $"table {t.Rows.Count}×{t.Columns.Count}",
        _ => throw new InvalidOperationException(),
    };

    [Fact]
    public void CRC_TableCellsAreTextOrNumberWithUnit()
    {
        // Organizer "Shelf tops": text in the first column, inches in the second.
        var shelfTops = new TableSummaryValue("shelfTops", "Shelf tops", false, ["Shelf", "Top"],
        [
            [new TextCell("Slotted bottom"), new NumberCell(0.75m, SummaryUnit.Inches)],
            [new TextCell("Shelf 2"), new NumberCell(10.5m, SummaryUnit.Inches)],
        ]);

        Assert.Equal(new TextCell("Shelf 2"), shelfTops.Rows[1][0]);
        Assert.Equal(new NumberCell(10.5m, SummaryUnit.Inches), shelfTops.Rows[1][1]);
        Assert.Equal(
            [typeof(NumberCell), typeof(TextCell)],
            typeof(SummaryCell).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(SummaryCell))).OrderBy(t => t.Name));
    }

    [Fact]
    public void ST03_TableRowMustHaveOneCellPerColumn()
    {
        Assert.Throws<ArgumentException>(() => new TableSummaryValue("t", "T", false, ["A", "B"],
            [[new TextCell("only one")]]));
    }

    [Fact]
    public void ST03_CollectionsAreCopiedSoResultsCannotChange()
    {
        var parts = new List<Part> { SampleResults.Tote() };
        var codes = new List<string> { "screw-3in" };
        var values = new Dictionary<string, decimal> { ["topRail"] = 74.375m };

        var result = new PlanResult { Parts = parts };
        var step = SampleResults.Step(1, [], []) with { HardwareCodes = codes };
        var message = new ValidationMessage
        {
            Severity = ValidationSeverity.Warning,
            Code = "REACH_HIGH",
            InputKey = "rows",
            Message = "The top rail is above comfortable reach.",
            Values = values,
        };

        parts.Clear();
        codes.Add("lag-bolt");
        values["topRail"] = 0m;

        Assert.Single(result.Parts);
        Assert.Single(step.HardwareCodes);
        Assert.Equal(74.375m, message.Values["topRail"]);
        Assert.Throws<NotSupportedException>(() => ((IList<Part>)result.Parts).Add(SampleResults.Tote()));
    }

    [Fact]
    public void ST03_ValidationValuesKeepTheCallersKeyComparer()
    {
        var values = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { ["topRail"] = 74.375m };
        var message = new ValidationMessage
        {
            Severity = ValidationSeverity.Warning,
            Code = "REACH_HIGH",
            Message = "High.",
            Values = values,
        };

        Assert.Equal(74.375m, message.Values["TopRail"]);
    }

    [Fact]
    public void ST03_HardwareItemNoteIsOptional()
    {
        var item = new HardwareItem("screw-3in", "3 in construction screws", 48, HardwareUnit.Each);

        Assert.Null(item.Note);
        Assert.Equal(48, item.Quantity);
    }
}

using Plans.Core.Engine;
using Plans.Core.Plans.ToteWall;
using Plans.Core.Results;

namespace Plans.Core.Tests.ToteWall;

/// <summary>EP-Tote-Wall/ST-06: the tote wall declares its front elevation, pointing at its rail heights.</summary>
public class ToteWallViewTests
{
    [Fact]
    public void ST06_AC1_TheToteWallDeclaresExactlyTheFrontElevation()
    {
        var catalog = new PlanCatalog([new ToteWallV1()]);

        var view = Assert.Single(catalog.Get(ToteWallV1.Id)!.Views);

        Assert.Equal("front", view.Id);
        Assert.Equal("Front elevation", view.Title);
        Assert.Equal(ViewDirection.Front, view.Direction);
        Assert.True(view.ShowReference);
        Assert.Equal(new ViewHeightMarks("railHeights", "Rail top"), view.HeightMarks);
    }

    // TW-GC-13 is wall-mounted: the same view applies and the same heights are there.
    [Theory]
    [InlineData("TW-GC-01")]
    [InlineData("TW-GC-13")]
    public void ST06_AC2_AC3_TheMarksPointAtTheRailTopsOfTheGoldenCase(string caseId)
    {
        var golden = ToteWallTestKit.Case(caseId);
        var marks = new ToteWallV1().Views.Single().HeightMarks!;
        var result = ToteWallTestKit.Configure(ToteWallTestKit.InputsOf(golden)).Result!;

        var table = Assert.IsType<TableSummaryValue>(result.Summary.Single(s => s.Key == marks.Table));
        var column = table.Columns.ToList().IndexOf(marks.Column);

        Assert.True(column >= 0);
        Assert.Equal(
            golden.GetProperty("expected").GetProperty("railTops").EnumerateArray().Select(v => v.GetDecimal()),
            table.Rows.Select(row => Assert.IsType<NumberCell>(row[column]).Value));
    }
}

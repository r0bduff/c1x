using Plans.Core.Plans.ColdFrame;
using Plans.Core.Reference;

namespace Plans.Data.Tests;

/// <summary>
/// EP-Cold-Frame/ST-01: the seeded rows the plan reads. That CR-37's rows left existing stock alone is
/// <c>ZeroSixStockTests</c>'; this story adds no row.
/// </summary>
public class ColdFrameStockTests
{
    [Fact]
    public void ST01_AC14_ThePlansStockRowsAreSeededWithTheirKindAndRealSizes()
    {
        var data = TestRows.Seeded();

        Assert.Equal(
            [
                "cedar-1x6|Board|0.75|5.5|96", "cedar-2x2|Board|1.5|1.5|96", "cedar-2x4|Board|1.5|3.5|96",
                "cedar-1x2|Board|0.75|1.5|96", "poly-corrugated-6ft|Sheet|0.5|26|72", "poly-corrugated-8ft|Sheet|0.5|26|96",
            ],
            new ColdFrameV1().StockIds.Select(id => data.StockById(id)!).Select(s => FormattableString.Invariant(
                $"{s.Id}|{s.Kind}|{s.ActualThickness:0.##}|{s.ActualWidth:0.##}|{string.Join(",", s.LengthsAvailable.Select(l => l.ToString("0")))}")));
        Assert.True(data.StockById(ColdFrameV1.Panel6Stock)!.Glazing && data.StockById(ColdFrameV1.Panel8Stock)!.Glazing);
    }
}

using Plans.Core.Units;

namespace Plans.Core.Tests.Units;

/// <summary>EP-Plan-Engine/ST-02: behaviour the golden cases don't pin down.</summary>
public class UnitsRulesTests
{
    [Theory]
    [InlineData(-0.03, "0\"")]          // tiny negatives round to zero without a "-0"
    [InlineData(-1.96875, "-2\"")]      // negative midpoint rounds away from zero and carries
    [InlineData(-13.375, "-13 3/8\"")]
    public void ST02_Req2_FormatsNegativesSymmetrically(double value, string expected)
    {
        // InlineData can't hold decimals; every value here is exact in binary.
        Assert.Equal(expected, InchFormatter.Format((decimal)value));
    }

    // The golden-case midpoints (31.5, 49.5, 1.5 steps) all round to an even number, so
    // they pass under .NET's default banker's rounding too. These midpoints round to an
    // odd/even pair where the two modes disagree, which pins PE-D4/PE-D5's "away from zero".
    [Theory]
    [InlineData(0.15625, "3/16\"")]     // 2.5 sixteenths → 3 (banker's gives 2 = 1/8")
    [InlineData(-0.15625, "-3/16\"")]
    [InlineData(2.03125, "2 1/16\"")]   // 32.5 sixteenths → 33 (banker's gives 32 = 2")
    public void ST02_Req2_MidpointRoundsAwayFromZero(double value, string expected)
    {
        Assert.Equal(expected, InchFormatter.Format((decimal)value));
    }

    [Fact]
    public void ST02_Req3_SnapMidpointRoundsAwayFromZero()
    {
        // (0.125 − 0) / 0.25 = 0.5 steps → 1 step (banker's gives 0)
        var result = StepSnapper.Snap(0.125m, new StepRange(0m, 6m, 0.25m));

        Assert.Equal(new SnapResult(0.25m, SnapNotice.Snapped), result);
    }

    [Fact]
    public void ST02_Req3_ValueAlreadyOnGridIsUnchanged()
    {
        var result = StepSnapper.Snap(21m, new StepRange(20.5m, 24m, 0.25m));

        Assert.Equal(new SnapResult(21m, SnapNotice.None), result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.25)]
    public void ST02_Req3_NonPositiveStepIsAProgrammingError(double step)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StepRange(0m, 6m, (decimal)step));
    }

    [Fact]
    public void ST02_Req3_MinAboveMaxIsAProgrammingError()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StepRange(8m, 1m, 1m));
    }
}

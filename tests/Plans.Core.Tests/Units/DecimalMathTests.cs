using Plans.Core.Units;

namespace Plans.Core.Tests.Units;

/// <summary>Shared decimal square root (CR-A, paper test M14).</summary>
public class DecimalMathTests
{
    [Theory]
    [InlineData("0", "0")]
    [InlineData("1", "1")]
    [InlineData("25", "5")]
    [InlineData("0.0625", "0.25")]
    [InlineData("15500.25", "124.5")]           // paper test §5.5 brace length
    [InlineData("240637656.25", "15512.5")]     // paper test §5.5 slope hypotenuse
    [InlineData("0.0001", "0.01")]
    public void CRA_SqrtOfPerfectSquaresIsExact(string value, string expected)
    {
        Assert.Equal(decimal.Parse(expected), DecimalMath.Sqrt(decimal.Parse(value)));
    }

    [Theory]
    [InlineData("2", "1.4142135623730950488016887242")]
    [InlineData("3", "1.7320508075688772935274463415")]
    [InlineData("0.5", "0.7071067811865475244008443621")]
    public void CRA_SqrtIsAccurateToFullDecimalPrecision(string value, string expected)
    {
        var root = DecimalMath.Sqrt(decimal.Parse(value));

        Assert.InRange(root - decimal.Parse(expected), -1e-27m, 1e-27m);
    }

    [Fact]
    public void CRA_SqrtHandlesTheExtremesOfDecimal()
    {
        var big = DecimalMath.Sqrt(decimal.MaxValue);
        Assert.InRange(big, 281474976710655.99m, 281474976710656.01m); // √(2^96 − 1) ≈ 2^48

        var tiny = DecimalMath.Sqrt(1e-28m);
        Assert.Equal(1e-14m, tiny);
    }

    [Fact]
    public void CRA_SqrtIsDeterministic()
    {
        var first = DecimalMath.Sqrt(15512.123456789m);

        for (var i = 0; i < 10; i++)
        {
            Assert.Equal(first, DecimalMath.Sqrt(15512.123456789m));
        }
    }

    [Fact]
    public void CRA_SqrtOfANegativeNumberThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DecimalMath.Sqrt(-1m));
    }
}

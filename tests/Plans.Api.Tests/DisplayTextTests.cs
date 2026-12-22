using Plans.Api.Contracts;
using Plans.Core.Results;

namespace Plans.Api.Tests;

/// <summary>ST-08 Req 3: numeric summary values carry <c>text</c> (count and sq ft formats from the paper test's CR-E).</summary>
public class DisplayTextTests
{
    [Theory]
    [InlineData("30.5", SummaryUnit.Inches, "30 1/2\"")]
    [InlineData("114", SummaryUnit.Inches, "114\"")]
    [InlineData("25", SummaryUnit.Count, "25")]
    [InlineData("25.000", SummaryUnit.Count, "25")]
    [InlineData("15.795", SummaryUnit.SquareFeet, "15.8 sq ft")]
    [InlineData("15.65", SummaryUnit.SquareFeet, "15.7 sq ft")]    // midpoint away from zero (to even would give 15.6)
    [InlineData("16", SummaryUnit.SquareFeet, "16.0 sq ft")]
    [InlineData("13.8", SummaryUnit.Degrees, "13.8°")]
    [InlineData("21.0", SummaryUnit.Degrees, "21°")]
    [InlineData("18", SummaryUnit.CubicFeet, "18.0 cu ft")]
    public void ST08_Req3_SummaryTextByUnit(string value, SummaryUnit unit, string expected) =>
        Assert.Equal(expected, DisplayText.For(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), unit));

    [Fact]
    public void CR11_AC1_ExtentTextFromATurnedPartRoundsToTheSummarysText()
    {
        // A turned brace's outline lands a hair off the exact size (sin/cos are not exact decimals).
        // The extent's texts must still read like the summary's inch values for the same sizes.
        var hair = 0.0000000000000000001m;
        var extent = new PlanExtent(new Vec3(0m, 0m, 0m), new Vec3(91.5m - hair, 84.5m + hair, 31.5m - hair));

        var dto = ExtentDto.From(extent);

        Assert.Equal("91 1/2\"", dto.WidthText);
        Assert.Equal("84 1/2\"", dto.HeightText);
        Assert.Equal("31 1/2\"", dto.DepthText);
        Assert.Equal(DisplayText.For(91.5m, SummaryUnit.Inches), dto.WidthText);
        Assert.Equal(DisplayText.For(84.5m, SummaryUnit.Inches), dto.HeightText);
        Assert.Equal(DisplayText.For(31.5m, SummaryUnit.Inches), dto.DepthText);
    }
}

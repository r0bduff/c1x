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
    public void ST08_Req3_SummaryTextByUnit(string value, SummaryUnit unit, string expected) =>
        Assert.Equal(expected, DisplayText.For(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), unit));
}

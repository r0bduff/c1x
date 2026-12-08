using System.Globalization;
using System.Text.Json;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Core.Results;

namespace Plans.Api.Tests;

/// <summary>
/// CR-09: feet as a summary unit. No shipped plan returns feet yet, so these go through the same
/// mapping and JSON settings configure uses, without a running API.
/// </summary>
public class FeetSummaryUnitTests
{
    private static readonly JsonSerializerOptions Json = ApiOptions();

    [Fact]
    public void CR09_AC1_SingleValueInFeetSerializesWithUnitFtAndText()
    {
        var dto = SummaryValueDto.From(new SingleSummaryValue("boards", "Boards", false, 8m, SummaryUnit.Feet));

        var json = JsonSerializer.SerializeToElement(dto, Json);

        Assert.Equal(8m, json.GetProperty("value").GetDecimal());
        Assert.Equal("ft", json.GetProperty("unit").GetString());
        Assert.Equal("8 ft", json.GetProperty("text").GetString());
    }

    [Theory]
    [InlineData("10.5", "10.5 ft")]
    [InlineData("10.25", "10.3 ft")]    // midpoint away from zero (to even would give 10.2)
    [InlineData("12", "12 ft")]
    [InlineData("8.0", "8 ft")]         // no trailing .0, even when the decimal carries one
    public void CR09_AC2_FeetTextHasAtMostOneDecimalPlace(string value, string expected) =>
        Assert.Equal(expected, DisplayText.For(decimal.Parse(value, CultureInfo.InvariantCulture), SummaryUnit.Feet));

    [Fact]
    public void CR09_AC3_TableNumberCellInFeetGetsTheSameText()
    {
        var table = new TableSummaryValue(
            "stock", "Stock", false, ["Board"], [[new NumberCell(10.25m, SummaryUnit.Feet)]]);

        var json = JsonSerializer.SerializeToElement(SummaryValueDto.From(table), Json);

        var cell = json.GetProperty("rows")[0][0];
        Assert.Equal("ft", cell.GetProperty("unit").GetString());
        Assert.Equal("10.3 ft", cell.GetProperty("text").GetString());
    }

    private static JsonSerializerOptions ApiOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        ApiJson.Configure(options);
        return options;
    }
}

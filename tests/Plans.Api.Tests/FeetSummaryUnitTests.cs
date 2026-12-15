using System.Globalization;
using System.Text.Json;
using Plans.Api.Configuration;
using Plans.Api.Contracts;
using Plans.Core.Results;
using Plans.Core.Tests;

namespace Plans.Api.Tests;

/// <summary>
/// CR-09: feet as a summary unit, written in feet and inches since CR-13 (PE-D25). These go
/// through the same mapping and JSON settings configure uses, without a running API.
/// </summary>
public class FeetSummaryUnitTests
{
    private static readonly JsonSerializerOptions Json = ApiOptions();
    private static readonly JsonElement Cases = GoldenCases.Load("EP-Plan-Engine");

    public static TheoryData<string> FeetTextCaseIds()
    {
        var data = new TheoryData<string>();
        foreach (var c in Cases.GetProperty("feetText").EnumerateArray())
            data.Add(c.GetProperty("id").GetString()!);
        return data;
    }

    [Fact]
    public void CR09_AC1_SingleValueInFeetSerializesWithUnitFtAndText()
    {
        var dto = SummaryValueDto.From(new SingleSummaryValue("boards", "Boards", false, 8m, SummaryUnit.Feet));

        var json = JsonSerializer.SerializeToElement(dto, Json);

        Assert.Equal(8m, json.GetProperty("value").GetDecimal());
        Assert.Equal("ft", json.GetProperty("unit").GetString());
        Assert.Equal("8'", json.GetProperty("text").GetString());
    }

    [Theory]
    [InlineData("10.5", "10' 6\"")]
    [InlineData("10.25", "10' 3\"")]
    [InlineData("12", "12'")]
    [InlineData("8.0", "8'")]           // no trailing .0, even when the decimal carries one
    public void CR09_AC2_FeetTextIsFeetAndInches(string value, string expected) =>
        Assert.Equal(expected, DisplayText.For(decimal.Parse(value, CultureInfo.InvariantCulture), SummaryUnit.Feet));

    [Theory]
    [MemberData(nameof(FeetTextCaseIds))]
    public void CR13_AC3_FeetSummaryValueGetsGoldenCaseText(string id)
    {
        var c = Cases.GetProperty("feetText").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);
        var value = c.GetProperty("value").GetDecimal();

        var json = JsonSerializer.SerializeToElement(
            SummaryValueDto.From(new SingleSummaryValue("boards", "Boards", false, value, SummaryUnit.Feet)), Json);

        Assert.Equal(value, json.GetProperty("value").GetDecimal());   // the value stays in feet
        Assert.Equal(c.GetProperty("expected").GetString(), json.GetProperty("text").GetString());
    }

    [Fact]
    public void CR09_AC3_TableNumberCellInFeetGetsTheSameText()
    {
        var table = new TableSummaryValue(
            "stock", "Stock", false, ["Board"], [[new NumberCell(10.25m, SummaryUnit.Feet)]]);

        var json = JsonSerializer.SerializeToElement(SummaryValueDto.From(table), Json);

        var cell = json.GetProperty("rows")[0][0];
        Assert.Equal("ft", cell.GetProperty("unit").GetString());
        Assert.Equal("10' 3\"", cell.GetProperty("text").GetString());
    }

    private static JsonSerializerOptions ApiOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        ApiJson.Configure(options);
        return options;
    }
}

using System.Text.Json;
using Plans.Core.Inputs;
using Plans.Core.Tests.ToteWall;
using static Plans.Core.Tests.Inputs.SampleSchema;

namespace Plans.Core.Tests.Inputs;

/// <summary>EP-Plan-Engine/CR-18: a number input reads typed fractions (<c>1 1/2</c>, <c>3/4</c>).</summary>
public class TypedFractionTests
{
    [Theory]
    [InlineData("1 1/2", "1.5")]
    [InlineData("3/4", "0.75")]
    [InlineData("0 3/4", "0.75")]
    [InlineData("5/4", "1.25")]
    [InlineData("-1/2", "-0.5")]
    [InlineData("-1 1/2", "-1.5")]
    [InlineData(" 1 1/2 ", "1.5")]
    public void CR18_AC1_FractionsReadAsTheirDecimal(string raw, string expected)
    {
        var schema = new InputSchema([new NumberInput
        {
            Key = "n", Label = "N", Group = "G", Order = 1,
            Unit = NumberUnit.Inches, Min = -5, Max = 5, Step = 0.25m, Default = 0,
        }]);

        var (inputs, notices) = InputNormalizer.Normalize(schema, Raw(("n", raw)), Catalogs);

        Assert.Empty(notices);
        Assert.Equal(decimal.Parse(expected), inputs.GetNumber("n"));
    }

    [Theory]
    [InlineData("3/0")]
    [InlineData("1/2/3")]
    [InlineData("1 1/2/3")]
    [InlineData("1.5/2")]
    [InlineData("1/2 1")]
    [InlineData("a/b")]
    [InlineData("1  1/2")]
    [InlineData("1-1/2")]
    [InlineData("- 1/2")]
    [InlineData("79228162514264337593543950335 1/1")] // past decimal's range: refused, not an overflow crash
    public void CR18_AC2_NotAClearNumberIsRefusedAsBefore(string raw)
    {
        var (inputs, notices) = Normalize(("bays", raw));

        Assert.Equal(5, inputs.GetCount("bays"));
        var notice = Assert.Single(notices);
        Assert.Equal(("bays", InputNoticeKind.Invalid, raw), (notice.InputKey, notice.Kind, notice.RawValue));
    }

    [Fact]
    public void CR18_AC2_EmptyStringIsStillMissing()
    {
        var (inputs, notices) = Normalize(("gap", ""));

        Assert.Empty(notices);
        Assert.Equal(0.75m, inputs.GetNumber("gap"));
    }

    [Fact]
    public void CR18_AC3_ToteWallWithTypedGapMatchesTW_GC_01()
    {
        var golden = ToteWallTestKit.InputsOf(ToteWallTestKit.Case("TW-GC-01"));
        var typed = new Dictionary<string, string>(golden) { ["gap"] = "1 1/2" };

        var expected = ToteWallTestKit.Configure(golden);
        var actual = ToteWallTestKit.Configure(typed);

        Assert.Equal(expected.Inputs, actual.Inputs);
        Assert.Equal(expected.Notices, actual.Notices);
        Assert.Equal(JsonSerializer.Serialize(expected.Result), JsonSerializer.Serialize(actual.Result));
    }

    [Fact]
    public void CR18_AC4_FractionOffTheStepGridSnapsWithANoticeLikeItsDecimal()
    {
        var typed = Assert.Single(Normalize(("gap", "1 3/8")).Notices);
        var decimalForm = Assert.Single(Normalize(("gap", "1.375")).Notices);

        Assert.Equal(InputNoticeKind.Snapped, typed.Kind);
        Assert.Equal(decimalForm.UsedValue, typed.UsedValue);
        Assert.Equal("1 3/8", typed.RawValue);
    }
}

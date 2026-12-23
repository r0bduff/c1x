using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.PowerWall;
using Plans.Core.Rules;

namespace Plans.Core.Tests.PowerWall;

/// <summary>EP-Power-Wall/CR-02. AC4 is in <c>ReleasedPlansTests</c>, beside the recordings it reads.</summary>
public class PowerWallCommonSizesTests
{
    private static IReadOnlyList<CommonSize> Sizes => new PowerWallV1().CommonSizes;

    [Fact]
    public void CR02_AC1_TheCommonSizesAreFourSixAndEightToolsInOrder() => Assert.Equal(
        ["4 tools|1 charger|chargers=1,slots=4", "6 tools|2 chargers|chargers=2,slots=6", "8 tools|3 chargers|chargers=3,slots=8"],
        Sizes.Select(s => $"{s.Name}|{s.Label}|{string.Join(",", s.Inputs.Select(i => $"{i.Key}={i.Value}").Order(StringComparer.Ordinal))}"));

    [Fact]
    public void CR02_AC2_EveryCommonSizeConfiguresWithTheDefaultsForEverythingElse()
    {
        var engine = new PlanEngine(
            new PlanCatalog([new PowerWallV1()], released: [PowerWallV1.Id]), PowerWallTests.ReferenceData());

        Assert.All(Sizes, size =>
        {
            var result = engine.Configure(PowerWallV1.Id, version: null, new RawInputs { Values = size.Inputs }, owned: true);
            Assert.Equal(ConfigureOutcome.Ok, result.Outcome);
        });
    }

    [Theory]
    [InlineData(0, "This doesn't land on any studs. Make it wider or move it so it crosses at least two.")]
    [InlineData(1, "This lands on 1 stud. Make it wider or move it so it crosses at least two.")]
    [InlineData(2, "This lands on 2 studs.")]
    public void CR02_AC3_TheStudCheckHasASentenceForNoneForOneAndForMore(int count, string message)
    {
        var check = SharedRules.CheckStudsHit(count);

        Assert.Equal(message, check.Message);
        Assert.Equal(count, check.Values!["studsHit"]);
    }
}

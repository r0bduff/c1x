using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.PowerWall;
using Plans.Core.Shopping;
using Plans.Core.Tests;
using Plans.Data.Reference;

namespace Plans.Data.Tests;

/// <summary>EP-Power-Wall/ST-01.AC16 against the rows the database is seeded with.</summary>
public class PowerWallShoppingTests
{
    [Fact]
    public void ST01_AC16_TheDefaultShoppingListIsThePlywoodTheLipAndTheHardwarePricedWithBothStores()
    {
        var golden = GoldenCases.Load("EP-Power-Wall").GetProperty("cases").EnumerateArray()
            .Single(c => c.GetProperty("id").GetString() == "PW-GC-01");
        var raw = golden.GetProperty("inputs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);

        var result = new PlanEngine(new PlanCatalog([new PowerWallV1()], released: [PowerWallV1.Id]), TestRows.Seeded())
            .Configure(PowerWallV1.Id, version: null, new RawInputs { Values = raw }, owned: true);

        var group = Assert.Single(result.Shopping!.Groups);
        Assert.Equal(ShoppingList.MaterialsKey, group.Key);
        var hardware = golden.GetProperty("expected").GetProperty("hardware").EnumerateArray().ToList();
        Assert.Equal(
            ["1x2@96", "plywood-3-4@96", .. hardware.Select(h => h.GetProperty("code").GetString()!)],
            group.Lines.Select(l => l.Id));
        Assert.Equal(
            hardware.Select(h => (h.GetProperty("code").GetString()!, h.GetProperty("qty").GetInt32())),
            result.Result!.Hardware.Select(h => (h.Code, h.Quantity)));
        Assert.All(group.Lines, line =>
        {
            Assert.True(line.PriceEach > 0, $"{line.Id} has no price");
            Assert.Equal(["home-depot", "lowes"], line.Links.Select(l => l.Store));
        });
    }
}

using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.PowerWall;
using Plans.Core.Shopping;
using Plans.Core.Tests;

namespace Plans.Data.Tests;

/// <summary>EP-Power-Wall/ST-01.AC16 against the rows the database is seeded with.</summary>
public class PowerWallShoppingTests
{
    [Fact]
    public void ST01_AC16_TheDefaultShoppingListIsThePlywoodTheLipAndTheHardwarePricedWithBothStores()
    {
        var result = new PlanEngine(new PlanCatalog([new PowerWallV2()], released: [PowerWallV2.Id]), TestRows.Seeded())
            .Configure(PowerWallV2.Id, version: null, RawInputs.Empty, owned: true);

        var group = Assert.Single(result.Shopping!.Groups);
        Assert.Equal(ShoppingList.MaterialsKey, group.Key);
        var hardware = result.Result!.Hardware;
        Assert.NotEmpty(hardware);
        Assert.Equal(["1x2@96", "cabinet-plywood-3-4@48", .. hardware.Select(h => h.Code)], group.Lines.Select(l => l.Id));
        Assert.All(group.Lines, line =>
        {
            Assert.True(line.PriceEach > 0, $"{line.Id} has no price");
            Assert.Equal(["home-depot", "lowes"], line.Links.Select(l => l.Store));
        });
    }
}

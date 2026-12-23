using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Results;
using static Plans.Core.Results.PartDimension;

namespace Plans.Core.Tests.Engine;

/// <summary>EP-Paid-Plans/ST-01: what the locked preview does to the shapes the test shelf doesn't have.</summary>
public class LockedPreviewTests
{
    private static readonly Part Side = new()
    {
        Id = "side", PartNumber = "S-01", Name = "Side", Role = PartRole.Cut, Stock = "ply", Length = 47.3125m, Width = 11.1875m, Thickness = 0.71875m,
        Min = new Vec3(1.3125m, 0.71875m, 2.0625m), Orientation = new(Length, Width, Thickness),
        Cuts =
        [
            new Hole(2.1875m, 3.3125m, 0.3125m),
            new Slot(SlotEdge.VMax, 5.6875m, 1.1875m, 2.3125m),
            new Clip(ClipCorner.UMaxVMax, 3.1875m, 4.3125m),
            new Bevel(SlotEdge.VMin, Slope.FromRiseRun(5.1875m, 23.3125m), LongFace.Front),
        ],
        Rotation = new(23.3125m, -5.1875m), Explode = new Vec3(0, 6.3125m, 0),
        Appearance = Appearance.Sheet, Assemble = AssembleStyle.Grow, Step = 1,
    };

    private static PlanResult Configure(bool owned)
    {
        var plan = new StubPlan("paid-stub", 1)
        {
            Identity = new StubPlan("paid-stub", 1).Identity with { Status = PlanStatus.Live, Access = PlanAccess.Paid, PriceCents = 1000 },
            Result = new()
            {
                Parts = [Side],
                Pivots = [new("lid", Axis.X, new Vec3(0, 11.1875m, 0.71875m), 70)],
                Slides = [new("drawer", Axis.Z, 17.3125m)],
            },
        };
        return new PlanEngine(new PlanCatalog([plan], released: ["paid-stub"]), InMemoryReferenceDataProvider.Default())
            .Configure("paid-stub", null, RawInputs.Empty, owned).Result!;
    }

    [Fact]
    public void ST01_AC1_EveryKindOfCutTurnAndMovementIsRounded()
    {
        var result = Configure(owned: false);
        var part = Assert.Single(result.Parts);

        Assert.Equal<Cut>(
            [
                new Hole(2m, 3.5m, 0.5m), new Slot(SlotEdge.VMax, 5.5m, 1m, 2.5m), new Clip(ClipCorner.UMaxVMax, 3m, 4.5m),
                new Bevel(SlotEdge.VMin, Slope.FromRiseRun(0.223m, 1m), LongFace.Front),
            ],
            part.Cuts);
        // An angle stays, but not the sizes it was worked out from.
        Assert.Equal(new InPlaneRotation(1m, -0.223m), part.Rotation);
        Assert.Equal(new Vec3(0, 6.5m, 0), part.Explode);
        Assert.Equal(new Vec3(0, 11m, 0.5m), Assert.Single(result.Pivots).Origin);
        Assert.Equal(17.5m, Assert.Single(result.Slides).OpenDistance);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ST01_AC1_SheetCutsAreWithheldButTheSheetsToBuyStay(bool owned)
    {
        var plan = new StubPlan("paid-sheet", 1)
        {
            Identity = new StubPlan("paid-sheet", 1).Identity with { Status = PlanStatus.Live, Access = PlanAccess.Paid, PriceCents = 1000 },
            StockIds = [TestSheetPlan.Stock],
            Result = new() { Parts = [Side with { Stock = TestSheetPlan.Stock }] },
        };
        var layout = new PlanEngine(new PlanCatalog([plan], released: ["paid-sheet"]), new InMemoryReferenceDataProvider([], [SheetGoodsTests.Plywood]))
            .Configure("paid-sheet", null, RawInputs.Empty, owned).Layout!;

        Assert.Equal(owned ? 1 : 0, layout.Sheets.Count);
        Assert.Equal(1, Assert.Single(layout.BuyList).Count);
    }

    [Fact]
    public void ST01_AC2_AnOwnedPlanKeepsEveryNumber()
    {
        var result = Configure(owned: true);

        Assert.Same(Side, Assert.Single(result.Parts));
        Assert.Equal(11.1875m, Assert.Single(result.Pivots).Origin.Y);
        Assert.Equal(17.3125m, Assert.Single(result.Slides).OpenDistance);
    }
}

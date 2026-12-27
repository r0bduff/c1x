using Plans.Core.Plans.PowerWall;
using Plans.Core.Reference;
using Plans.Core.Tests.Engine;
using static Plans.Core.Tests.FileCabinetWorkbench.FileCabinetWorkbenchTestKit;

namespace Plans.Core.Tests.PowerWall;

public static class PowerWallTestKit
{
    /// <summary>The plan's stock, hardware and tools as they are seeded; the API tests use it too.</summary>
    public static InMemoryReferenceDataProvider ReferenceData() => new(
        [InMemoryReferenceDataProvider.Greenmade27],
        [Sheet(PowerWallV2.CabinetPlywood, 0.71875m), Board(PowerWallV2.LipStock, 0.75m, 1.5m, 96m)],
        hardware: [.. new[] { "wood-glue", "wood-screw-1-5-8in", "wood-screw-1-1-4in", "exterior-screw-3-1-2in" }
            .Select(code => new HardwareSpec(code, null, InMemoryReferenceDataProvider.PricedOffer(100)))],
        tools: [.. new PowerWallV2().ToolIds.Select(ReadTool)]);
}

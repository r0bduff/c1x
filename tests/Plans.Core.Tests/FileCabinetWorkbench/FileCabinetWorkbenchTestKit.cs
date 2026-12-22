using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.FileCabinetWorkbench;
using Plans.Core.Reference;
using Plans.Core.Tests.Engine;

namespace Plans.Core.Tests.FileCabinetWorkbench;

/// <summary>The workbench tests' reference data (the stock rows as CR-37 seeds them), configure and golden cases.</summary>
public static class FileCabinetWorkbenchTestKit
{
    public static StockSpec Board(string id, decimal thickness, decimal width, params decimal[] lengths) => new()
    {
        Id = id, DisplayName = id, ActualThickness = thickness, ActualWidth = width, Treated = false,
        LengthsAvailable = lengths, Offers = InMemoryReferenceDataProvider.PricedAt(lengths),
    };

    public static StockSpec Sheet(string id, decimal thickness, decimal width = 48m, decimal length = 96m) =>
        Board(id, thickness, width, length) with { Kind = StockKind.Sheet };

    public static InMemoryReferenceDataProvider ReferenceData(
        StockSpec? foot = null, StockSpec? trim = null, StockSpec? plywood = null, StockSpec? mdf = null, StockSpec? laminate = null) =>
        new([InMemoryReferenceDataProvider.Greenmade27],
        [
            plywood ?? Sheet(FileCabinetWorkbenchV1.PlywoodStock, 0.71875m),
            mdf ?? Sheet(FileCabinetWorkbenchV1.MdfStock, 0.75m),
            laminate ?? Sheet(FileCabinetWorkbenchV1.LaminateStock, 0.0625m),
            InMemoryReferenceDataProvider.TwoByFour,
            foot ?? Board(FileCabinetWorkbenchV1.FootStock, 3.5m, 3.5m, 96m),
            trim ?? Board(FileCabinetWorkbenchV1.TrimStock, 0.75m, 1.5m, 96m),
        ], hardware: Hardware);

    private static readonly HardwareSpec[] Hardware =
    [
        .. new[]
        {
            "wall-screw", "pocket-screw-1-1-4in", "wood-screw-1-1-4in", "wood-screw-1-5-8in", "wood-screw-2in",
            "brad-1-1-4in", "contact-cement", "wood-glue", "saw-bolt",
        }.Select(code => new HardwareSpec(code, null, InMemoryReferenceDataProvider.PricedOffer(100))),
    ];

    public static ConfigureResult Configure(
        IReadOnlyDictionary<string, string> raw, IReferenceDataProvider? data = null, bool owned = true) =>
        new PlanEngine(new PlanCatalog([new FileCabinetWorkbenchV1()]), data ?? ReferenceData())
            .Configure(FileCabinetWorkbenchV1.Id, version: null, new RawInputs { Values = raw }, owned);

    private static readonly JsonElement Golden = GoldenCases.Load("EP-File-Cabinet-Workbench");

    public static IEnumerable<string> CaseIds() =>
        Golden.GetProperty("cases").EnumerateArray().Select(c => c.GetProperty("id").GetString()!);

    public static JsonElement Case(string id) =>
        Golden.GetProperty("cases").EnumerateArray().Single(c => c.GetProperty("id").GetString() == id);

    public static Dictionary<string, string> InputsOf(string id) =>
        Case(id).GetProperty("inputs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!);

    public static ConfigureResult Configured(string id) => Configure(InputsOf(id));
}

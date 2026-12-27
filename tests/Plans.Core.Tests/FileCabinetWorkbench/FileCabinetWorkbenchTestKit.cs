using System.Text.Json;
using Plans.Core.Engine;
using Plans.Core.Inputs;
using Plans.Core.Plans.FileCabinetWorkbench;
using Plans.Core.Reference;
using Plans.Core.Results;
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
            Sheet(FileCabinetWorkbenchV2.CabinetPlywood, 0.71875m),
            mdf ?? Sheet(FileCabinetWorkbenchV1.MdfStock, 0.75m),
            laminate ?? Sheet(FileCabinetWorkbenchV1.LaminateStock, 0.0625m),
            InMemoryReferenceDataProvider.TwoByFour,
            foot ?? Board(FileCabinetWorkbenchV1.FootStock, 3.5m, 3.5m, 96m),
            trim ?? Board(FileCabinetWorkbenchV1.TrimStock, 0.75m, 1.5m, 96m),
        ], hardware: Hardware, tools: Tools);

    private static readonly ToolSpec[] Tools = [.. new FileCabinetWorkbenchV1().ToolIds.Concat(new FileCabinetWorkbenchV2().ToolIds).Select(ReadTool)];

    private static ToolSpec ReadTool(string id)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "ToolCatalog", $"{id}.json")));
        var model = json.RootElement;
        var footprint = model.GetProperty("footprint");
        var points = new Dictionary<string, Vec3>();
        if (model.TryGetProperty("points", out var namedPoints))
            foreach (var point in namedPoints.EnumerateObject())
                points.Add(point.Name, new(point.Value[0].GetDecimal(), point.Value[1].GetDecimal(), point.Value[2].GetDecimal()));

        return new(id, model.GetProperty("version").GetInt32(), model.GetProperty("name").GetString()!,
            new(footprint.GetProperty("width").GetDecimal(), footprint.GetProperty("height").GetDecimal(),
                footprint.GetProperty("depth").GetDecimal()), points);
    }

    private static readonly HardwareSpec[] Hardware =
    [
        .. new[]
        {
            "wall-screw", "pocket-screw-1-1-4in", "wood-screw-1-1-4in", "wood-screw-1-5-8in", "wood-screw-2in",
            "brad-1-1-4in", "contact-cement", "wood-glue", "saw-bolt", "exterior-screw-3-1-2in",
        }.Select(code => new HardwareSpec(code, null, InMemoryReferenceDataProvider.PricedOffer(100))),
    ];

    public static ConfigureResult Configure(
        IReadOnlyDictionary<string, string> raw, IReferenceDataProvider? data = null, bool owned = true) =>
        new PlanEngine(new PlanCatalog([new FileCabinetWorkbenchV1()], released: [FileCabinetWorkbenchV1.Id]), data ?? ReferenceData())
            .Configure(FileCabinetWorkbenchV1.Id, version: null, new RawInputs { Values = raw }, owned);

    /// <summary>The same inputs in version 2.</summary>
    public static ConfigureResult ConfigureV2(IReadOnlyDictionary<string, string> raw, bool owned = true) =>
        new PlanEngine(new PlanCatalog([new FileCabinetWorkbenchV2()], released: [FileCabinetWorkbenchV1.Id]), ReferenceData())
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
